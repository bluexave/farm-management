using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Sylva.Business.Enrollment;
using System.Collections.Concurrent;

namespace Sylva.Tests.Api;

public sealed class ApiFixture : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEnrollmentEmailSender>();
            services.AddSingleton<FakeEnrollmentEmailSender>();
            services.AddSingleton<IEnrollmentEmailSender>(provider => provider.GetRequiredService<FakeEnrollmentEmailSender>());
            services.RemoveAll<ISmtpSecretsHandler>();
            services.AddSingleton<ISmtpSecretsHandler, FakeSmtpSecretsHandler>();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // This factory copies host configuration into command-line arguments, which are applied after JSON.
        // ConfigureAppConfiguration runs before appsettings and cannot override those files.
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Data:Provider"] = "InMemory",
                ["Cors:Enabled"] = "false",
                ["Spa:ServeStaticFiles"] = "false",
                ["ForwardedHeaders:Enabled"] = "false"
            });
        });
        return base.CreateHost(builder);
    }
}

public sealed class FakeSmtpSecretsHandler : ISmtpSecretsHandler
{
    public SmtpCredentials Load() => new("test", "test");
}

public sealed class FakeEnrollmentEmailSender : IEnrollmentEmailSender
{
    public ConcurrentQueue<(string Sender, string Recipient, string Code, DateTimeOffset ExpiresAt)> Messages { get; } = new();
    public bool Fail { get; set; }

    public Task SendAsync(string sender, string recipient, string code, DateTimeOffset expiresAt, CancellationToken ct)
    {
        if (Fail)
            throw new EnrollmentEmailException("Test email failure.");
        Messages.Enqueue((sender, recipient, code, expiresAt));
        return Task.CompletedTask;
    }
}
