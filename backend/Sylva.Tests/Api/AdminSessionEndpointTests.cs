using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sylva.Api.Auth;
using Sylva.Business.Sessions;
using Sylva.Data.InMemory;

namespace Sylva.Tests.Api;

public sealed class AdminSessionEndpointTests
{
    [Fact]
    public async Task LogoutRevokesOnlyThePresentedSessionAndIsIdempotent()
    {
        using var factory = new ApiFixture();
        using var client = factory.CreateClient();
        var first = await LoginAsync(client);
        var second = await LoginAsync(client);

        using var missing = await client.PostAsync("/api/auth/admin/logout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        using var invalid = await SendAsync(client, HttpMethod.Post, "/api/auth/admin/logout", "invalid");
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        using var logout = await SendAsync(client, HttpMethod.Post, "/api/auth/admin/logout", first.ToString());
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var again = await SendAsync(client, HttpMethod.Post, "/api/auth/admin/logout", first.ToString());
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        using var revoked = await SendAsync(client, HttpMethod.Get, "/api/employees", first.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var other = await SendAsync(client, HttpMethod.Get, "/api/employees", second.ToString());
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedRequestsRefreshIdleDeadlineButNotTheOneHourLimit()
    {
        var clock = new TestTimeProvider();
        using var root = new ApiFixture();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        using var client = factory.CreateClient();
        var id = await LoginAsync(client);
        var store = factory.Services.GetRequiredService<InMemoryStore>();
        var session = Assert.Single(store.Sessions, s => s.Id == id);
        var created = clock.GetUtcNow();

        clock.Advance(TimeSpan.FromMinutes(4));
        using var first = await SendAsync(client, HttpMethod.Get, "/api/employees", id.ToString());
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(created.AddMinutes(9), session.ExpiresAt);

        clock.Advance(TimeSpan.FromMinutes(4));
        using var notFound = await SendAsync(client, HttpMethod.Get, "/api/employees/999999", id.ToString());
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Equal(created.AddMinutes(13), session.ExpiresAt);

        for (var minute = 12; minute <= 56; minute += 4)
        {
            clock.Advance(TimeSpan.FromMinutes(4));
            using var response = await SendAsync(client, HttpMethod.Get, "/api/auth/worker/blocked", id.ToString());
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(created.AddHours(1), session.ExpiresAt);
        clock.Advance(TimeSpan.FromMinutes(3));
        using var lastMinute = await SendAsync(client, HttpMethod.Get, "/api/employees", id.ToString());
        Assert.Equal(HttpStatusCode.OK, lastMinute.StatusCode);
        Assert.Equal(created.AddHours(1), session.ExpiresAt);
        clock.Advance(TimeSpan.FromMinutes(1));
        using var expired = await SendAsync(client, HttpMethod.Get, "/api/employees", id.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        Assert.Equal(created.AddHours(1), session.ExpiresAt);
    }

    [Fact]
    public async Task IdleExpiredSessionCannotBeRefreshed()
    {
        var clock = new TestTimeProvider();
        using var root = new ApiFixture();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        using var client = factory.CreateClient();
        var id = await LoginAsync(client);
        var session = Assert.Single(factory.Services.GetRequiredService<InMemoryStore>().Sessions, s => s.Id == id);
        var deadline = session.ExpiresAt;

        clock.Advance(TimeSpan.FromMinutes(5));
        using var response = await SendAsync(client, HttpMethod.Get, "/api/employees", id.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(deadline, session.ExpiresAt);
    }

    [Fact]
    public async Task NonAdminSessionDoesNotRefreshOnAdminRequests()
    {
        var clock = new TestTimeProvider();
        using var root = new ApiFixture();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
        }));
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var session = await scope.ServiceProvider.GetRequiredService<SessionService>()
            .CreateAsync(4, null, CancellationToken.None);
        var deadline = session.ExpiresAt;

        clock.Advance(TimeSpan.FromMinutes(4));
        using var response = await SendAsync(client, HttpMethod.Get, "/api/employees", session.Id.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(deadline, session.ExpiresAt);
    }

    private static async Task<Guid> LoginAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest("admin", "admin"));
        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<AdminLoginResponse>();
        return Assert.IsType<AdminLoginResponse>(session).SessionId;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string sessionId)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-Session-Id", sessionId);
        return await client.SendAsync(request);
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan duration) => _now = _now.Add(duration);
    }
}
