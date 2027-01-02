using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sylva.Business;
using Sylva.Business.Enrollment;
using Sylva.Tests.Api;

namespace Sylva.Tests.Email;

public sealed class SmtpEnrollmentEmailSenderTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("invalid")]
    public async Task InvalidPortReportsFailure(string port)
    {
        var sender = new SmtpEnrollmentEmailSender(Configuration(port), new FakeSmtpSecretsHandler());

        var error = await Assert.ThrowsAsync<EnrollmentEmailException>(() =>
            sender.SendAsync("admin@yahoo.com", "worker@example.com", "1234", DateTimeOffset.UtcNow, CancellationToken.None));

        Assert.Contains("port", error.Message);
    }

    [Fact]
    public async Task CredentialsFailureReportsEmailFailure()
    {
        var sender = new SmtpEnrollmentEmailSender(Configuration(), new MissingSecretsHandler());

        var error = await Assert.ThrowsAsync<EnrollmentEmailException>(() =>
            sender.SendAsync("admin@yahoo.com", "worker@example.com", "1234", DateTimeOffset.UtcNow, CancellationToken.None));

        Assert.Contains("credentials", error.Message);
    }

    [Fact]
    public async Task ServerWithoutStartTlsIsRejectedBeforeAuthentication()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = Task.Run(async () =>
        {
            using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = connection.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true) { AutoFlush = true, NewLine = "\r\n" };
            await writer.WriteLineAsync("220 localhost SMTP");
            var ehlo = await reader.ReadLineAsync(timeout.Token);
            await writer.WriteLineAsync("250 localhost");
            var nextCommand = await reader.ReadLineAsync(timeout.Token);
            return (ehlo, nextCommand);
        }, timeout.Token);

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "127.0.0.1",
            ["Smtp:Port"] = port.ToString()
        }).Build();
        var sender = new SmtpEnrollmentEmailSender(config, new FakeSmtpSecretsHandler());

        await Assert.ThrowsAsync<EnrollmentEmailException>(() =>
            sender.SendAsync("admin@example.com", "worker@example.com", "1234", DateTimeOffset.UtcNow, timeout.Token));
        var (ehlo, nextCommand) = await server;
        Assert.StartsWith("EHLO ", ehlo);
        Assert.Null(nextCommand);
    }

    [Fact]
    public async Task CancellationIsNotReportedAsDeliveryFailure()
    {
        var sender = new SmtpEnrollmentEmailSender(Configuration(), new FakeSmtpSecretsHandler());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sender.SendAsync("admin@example.com", "worker@example.com", "1234", DateTimeOffset.UtcNow, cancellation.Token));
    }

    [Fact]
    public void BusinessRegistrationProvidesSmtpSender()
    {
        var configuration = Configuration();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSylvaBusiness(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<SmtpEnrollmentEmailSender>(scope.ServiceProvider.GetRequiredService<IEnrollmentEmailSender>());
    }

    private static IConfiguration Configuration(string port = "587") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.mail.yahoo.com",
            ["Smtp:Port"] = port
        }).Build();

    private sealed class MissingSecretsHandler : ISmtpSecretsHandler
    {
        public SmtpCredentials Load() => throw new InvalidOperationException("SMTP credentials missing.");
    }
}

public sealed class SmtpSecretsHandlerTests
{
    [Fact]
    public void MissingFileDoesNotUseLegacyConfiguration()
    {
        var configuration = Configuration(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "smtp.dpapi.bin"));
        var error = Assert.Throws<InvalidOperationException>(() => new SmtpSecretsHandler(configuration).Load());
        Assert.Equal("SMTP credentials missing.", error.Message);
    }

    [Fact]
    public void EncryptedCredentialsAreReadForCurrentUser()
    {
        if (!OperatingSystem.IsWindows())
            return;

        WithEncryptedFile("""{"Username":"mail@example.com","Password":"app-password"}""", path =>
        {
            var credentials = new SmtpSecretsHandler(Configuration(path)).Load();
            Assert.Equal("mail@example.com", credentials.Username);
            Assert.Equal("app-password", credentials.Password);
        });
    }

    [Fact]
    public void RelativePathIsResolvedFromApplicationDirectory()
    {
        if (!OperatingSystem.IsWindows())
            return;

        WithEncryptedFile("""{"Username":"user","Password":"password"}""", path =>
        {
            var relativePath = Path.GetRelativePath(AppContext.BaseDirectory, path);
            var credentials = new SmtpSecretsHandler(Configuration(relativePath)).Load();
            Assert.Equal("user", credentials.Username);
        });
    }

    [Theory]
    [InlineData("""{"Username":"mail@example.com","Password":""}""")]
    [InlineData("not json")]
    public void InvalidPayloadIsRejected(string payload)
    {
        if (!OperatingSystem.IsWindows())
            return;

        WithEncryptedFile(payload, path =>
        {
            var error = Assert.Throws<InvalidOperationException>(() => new SmtpSecretsHandler(Configuration(path)).Load());
            Assert.Equal("SMTP credentials file contains invalid credentials.", error.Message);
        });
    }

    [Fact]
    public void CorruptFileIsRejected()
    {
        if (!OperatingSystem.IsWindows())
            return;

        using var file = new TempSmtpCredentialsFile([1, 2, 3]);
        var path = file.Path;
        var error = Assert.Throws<InvalidOperationException>(() => new SmtpSecretsHandler(Configuration(path)).Load());
        Assert.Contains("could not be decrypted", error.Message);
    }

    [Fact]
    public void InheritedAccessIsRejected()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, ProtectedData.Protect(Encoding.UTF8.GetBytes("""{"Username":"user","Password":"password"}"""), null, DataProtectionScope.CurrentUser));
            var error = Assert.Throws<InvalidOperationException>(() => new SmtpSecretsHandler(Configuration(path)).Load());
            Assert.Contains("restricted to the service account", error.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AccessGrantedToAnotherPrincipalIsRejected()
    {
        if (!OperatingSystem.IsWindows())
            return;

        using var file = new TempSmtpCredentialsFile(
            ProtectedData.Protect(Encoding.UTF8.GetBytes("""{"Username":"user","Password":"password"}"""), null, DataProtectionScope.CurrentUser));
        var access = new FileInfo(file.Path).GetAccessControl(AccessControlSections.Access);
        access.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.Read, AccessControlType.Allow));
        new FileInfo(file.Path).SetAccessControl(access);

        var path = file.Path;
        var error = Assert.Throws<InvalidOperationException>(() => new SmtpSecretsHandler(Configuration(path)).Load());
        Assert.Contains("restricted to the service account", error.Message);
    }

    private static IConfiguration Configuration(string path) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:CredentialsFile"] = path,
            ["Smtp:Username"] = "legacy",
            ["Smtp:Password"] = "legacy"
        }).Build();

    private static void WithEncryptedFile(string payload, Action<string> test)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException();

        using var file = new TempSmtpCredentialsFile(ProtectedData.Protect(Encoding.UTF8.GetBytes(payload), null, DataProtectionScope.CurrentUser));
        test(file.Path);
    }
}
