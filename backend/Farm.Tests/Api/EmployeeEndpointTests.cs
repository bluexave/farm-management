using System.Net;
using System.Net.Http.Json;
using Farm.Api.Auth;
using Farm.Api.Employee;

namespace Farm.Tests.Api;

public sealed class EmployeeEndpointTests(ApiFixture factory) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("Labor")]
    [InlineData("Admin")]
    public async Task CreateAcceptsStringRoleAndReturnsIt(string role)
    {
        await AuthenticateAsync();

        var response = await _client.PostAsJsonAsync("/api/employees", new
        {
            name = $"New {role}",
            email = "employee@farm.test",
            role
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        Assert.Equal(role, employee.Role);
        Assert.True(employee.Id > 0);
        Assert.Equal($"/api/employees/{employee.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task CreatedEmployeesHaveDistinctIdsAndCanBeEditedIndependently()
    {
        await AuthenticateAsync();
        var firstResponse = await _client.PostAsJsonAsync("/api/employees", new { name = "First", role = "Labor" });
        var secondResponse = await _client.PostAsJsonAsync("/api/employees", new { name = "Second", role = "Labor" });
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<EmployeeResponse>();
        var second = await secondResponse.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotEqual(first.Id, second.Id);

        var update = await _client.PutAsJsonAsync($"/api/employees/{second.Id}", new { name = "Edited" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Edited", updated.Name);
        var original = await _client.GetFromJsonAsync<EmployeeResponse>($"/api/employees/{first.Id}");
        Assert.NotNull(original);
        Assert.Equal("First", original.Name);
    }

    [Fact]
    public async Task CreateRejectsUnknownStringRole()
    {
        await AuthenticateAsync();
        var response = await _client.PostAsJsonAsync("/api/employees", new { name = "Invalid", role = "Unknown" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateStillAcceptsNumericRole()
    {
        await AuthenticateAsync();
        var response = await _client.PostAsJsonAsync("/api/employees", new { name = "Numeric role", role = 2 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        Assert.Equal("Labor", employee.Role);
    }

    private async Task AuthenticateAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest("admin", "admin-password"));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<AdminLoginResponse>();
        Assert.NotNull(login);
        _client.DefaultRequestHeaders.Add("X-Session-Id", login.SessionId.ToString());
    }
}
