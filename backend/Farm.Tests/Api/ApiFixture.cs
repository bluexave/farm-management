using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Farm.Business.Enrollment;
using System.Collections.Concurrent;

namespace Farm.Tests.Api;

public sealed class ApiFixture : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("Data:Provider", "InMemory");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEnrollmentEmailSender>();
            services.AddSingleton<FakeEnrollmentEmailSender>();
            services.AddSingleton<IEnrollmentEmailSender>(provider => provider.GetRequiredService<FakeEnrollmentEmailSender>());
        });
    }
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
