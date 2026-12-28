using System.Net;
using Sylva.Api.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Sylva.Tests.Api;

public sealed class HostingConfigurationTests(ApiFixture factory) : IClassFixture<ApiFixture>
{
    [Fact]
    public void WhenRunningOutsideAWindowsServiceThenTheHostDoesNotUseWindowsServiceLifetime()
    {
        using var client = factory.CreateClient();

        Assert.IsType<ConsoleLifetime>(factory.Services.GetRequiredService<IHostLifetime>());
    }

    [Fact]
    public void WhenTheTestHostStartsThenTheDataProviderIsInMemory()
    {
        using var client = factory.CreateClient();
        var settings = factory.Services.GetRequiredService<IOptions<DataSettings>>().Value;

        Assert.Equal("InMemory", settings.Provider, ignoreCase: true);
    }

    [Fact]
    public async Task WhenTheTestHostStartsThenCorsMiddlewareIsNotApplied()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Origin", "http://localhost:3001");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Equal("Hello World!", await response.Content.ReadAsStringAsync());
    }
}

public sealed class ProductionHostingTests
{
   /*  [Fact] - Phase 2, Production = Sqlite dal loaded
    public void WhenProductionStartsThenSqliteProviderFailsImmediately()
    {
        using var factory = new ProductionHostFactory();

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Sqlite", Flatten(exception), StringComparison.OrdinalIgnoreCase);
    } */

    private static string Flatten(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
            messages.Add(current.Message);
        return string.Join(Environment.NewLine, messages);
    }

    private sealed class ProductionHostFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Production);
        }
    }
}
