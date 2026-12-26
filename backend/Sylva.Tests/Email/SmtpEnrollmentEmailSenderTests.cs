using Sylva.Business;
using Sylva.Business.Enrollment;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Sylva.Tests.Email;

public sealed class SmtpEnrollmentEmailSenderTests
{
    [Theory]
    [InlineData(null, "app-password", "username")]
    [InlineData("  ", "app-password", "username")]
    [InlineData("user@yahoo.com", null, "password")]
    [InlineData("user@yahoo.com", "  ", "password")]
    public async Task MissingCredentialsReportFailure(string? username, string? password, string missingField)
    {
        var sender = new SmtpEnrollmentEmailSender(Configuration(username, password));

        var error = await Assert.ThrowsAsync<EnrollmentEmailException>(() =>
            sender.SendAsync("admin@yahoo.com", "worker@example.com", "1234", DateTimeOffset.UtcNow, CancellationToken.None));

        Assert.Contains(missingField, error.Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("invalid")]
    public async Task InvalidPortReportsFailure(string port)
    {
        var sender = new SmtpEnrollmentEmailSender(Configuration("user@yahoo.com", "app-password", port));

        var error = await Assert.ThrowsAsync<EnrollmentEmailException>(() =>
            sender.SendAsync("admin@yahoo.com", "worker@example.com", "1234", DateTimeOffset.UtcNow, CancellationToken.None));

        Assert.Contains("port", error.Message);
    }

    [Fact]
    public void BusinessRegistrationProvidesSmtpSender()
    {
        var configuration = Configuration("user@yahoo.com", "app-password");
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSylvaBusiness(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<SmtpEnrollmentEmailSender>(scope.ServiceProvider.GetRequiredService<IEnrollmentEmailSender>());
    }

    private static IConfiguration Configuration(string? username, string? password, string port = "587") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.mail.yahoo.com",
            ["Smtp:Port"] = port,
            ["Smtp:Username"] = username,
            ["Smtp:Password"] = password
        }).Build();
}
