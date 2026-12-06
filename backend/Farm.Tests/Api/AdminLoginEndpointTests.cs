using System.Net;
using System.Net.Http.Json;
using Farm.Api.Auth;

namespace Farm.Tests.Api;

public sealed class AdminLoginEndpointTests(ApiFixture factory) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task WhenActiveAdminLogsInWithValidCredentialsThenReturnsOk()
    {
        var response = await PostLoginAsync("admin", "admin-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task WhenActiveAdminLogsInThenResponseContainsSessionId()
    {
        var body = await (await PostLoginAsync("admin", "admin-password")).Content.ReadFromJsonAsync<AdminLoginResponse>();

        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.SessionId);
    }

    [Fact]
    public async Task WhenActiveAdminLogsInThenAbsoluteExpiryIsAfterIdleExpiry()
    {
        var body = await (await PostLoginAsync("admin", "admin-password")).Content.ReadFromJsonAsync<AdminLoginResponse>();

        Assert.NotNull(body);
        Assert.True(body.AbsoluteExpiresAt > body.ExpiresAt);
    }

    [Fact]
    public async Task WhenPasswordIsWrongThenReturnsUnauthorized()
    {
        var response = await PostLoginAsync("admin", "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WhenUsernameIsUnknownThenReturnsUnauthorized()
    {
        var response = await PostLoginAsync("nobody", "admin-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WhenAccountIsLockedThenReturnsUnauthorized()
    {
        var response = await PostLoginAsync("locked", "locked-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WhenEmployeeIsInactiveThenReturnsUnauthorized()
    {
        var response = await PostLoginAsync("inactive", "inactive-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WhenUsernameIsEmptyThenReturnsBadRequest()
    {
        var response = await PostLoginAsync("", "admin-password");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WhenUsernameDiffersInCaseThenReturnsOk()
    {
        var response = await PostLoginAsync("ADMIN", "admin-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostLoginAsync(string username, string password) =>
        _client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest(username, password));
}
