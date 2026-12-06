using Microsoft.AspNetCore.Mvc.Testing;

namespace Farm.Tests.Api;

public sealed class ApiFixture : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("Data:Provider", "InMemory");
    }
}
