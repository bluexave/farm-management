using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Sylva.Api.Auth;
using Sylva.Api.Employee;
using Sylva.Business.Enrollment;
using Sylva.Business.Auth;
using Sylva.Data.InMemory;
using Sylva.Data.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace Sylva.Tests.Api;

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
            role,
            username = role == "Admin" ? $"admin-{Guid.NewGuid():N}" : null,
            password = role == "Admin" ? "example-password" : null
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        Assert.Equal(role, employee.Role);
        Assert.Equal(role == "Admin" ? "Ready" : "Initialized", employee.Status);
        Assert.True(employee.Id > 0);
        Assert.Equal($"/api/employees/{employee.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task CreatedEmployeesHaveDistinctIdsAndCanBeEditedIndependently()
    {
        await AuthenticateAsync();
        var firstResponse = await _client.PostAsJsonAsync("/api/employees", new { name = "First", email = NewEmail(), role = "Labor" });
        var secondResponse = await _client.PostAsJsonAsync("/api/employees", new { name = "Second", email = NewEmail(), role = "Labor" });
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
        var response = await _client.PostAsJsonAsync("/api/employees", new { name = "Numeric role", email = NewEmail(), role = 2 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        Assert.Equal("Labor", employee.Role);
    }

    [Fact]
    public async Task LaborCreationEmailsCodeWithoutExposingItInResponses()
    {
        await AuthenticateAsync();
        var email = NewEmail();
        var response = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("enrollmentCode", json);
        Assert.DoesNotContain("accountStatus", json);
        var employee = System.Text.Json.JsonSerializer.Deserialize<EmployeeResponse>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(employee);
        Assert.Equal("Initialized", employee.Status);
        Assert.Equal("Sent", employee.EnrollmentEmailStatus);
        var message = MessageFor(email);
        Assert.Equal("xavier_baldovino@yahoo.com", message.Sender);
        Assert.Matches("^[0-9]{4}$", message.Code);
        Assert.InRange(message.ExpiresAt, DateTimeOffset.UtcNow.AddDays(7).AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(7));

        var store = factory.Services.GetRequiredService<InMemoryStore>();
        var storedCode = Assert.Single(store.EnrollmentCodes, c => c.EmployeeId == employee.Id);
        Assert.NotEqual(message.Code, storedCode.CodeHash);
        Assert.Equal(message.ExpiresAt, storedCode.ExpiresAt);
        var read = await _client.GetStringAsync($"/api/employees/{employee.Id}");
        Assert.DoesNotContain("enrollmentCode", read);
    }

    [Fact]
    public async Task AdminCreationRequiresUniqueCredentialsAndAllowsLogin()
    {
        await AuthenticateAsync();
        var username = $"new-admin-{Guid.NewGuid():N}";
        var missing = await _client.PostAsJsonAsync("/api/employees", new { name = "Admin", email = NewEmail(), role = "Admin" });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        var create = await _client.PostAsJsonAsync("/api/employees", new
        {
            name = "Admin", email = NewEmail(), role = "Admin", username, password = "new-password"
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var employee = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(employee);
        Assert.Equal("Ready", employee.Status);
        Assert.Null(employee.EnrollmentEmailStatus);
        var duplicate = await _client.PostAsJsonAsync("/api/employees", new
        {
            name = "Duplicate", email = NewEmail(), role = "Admin", username = username.ToUpperInvariant(), password = "new-password"
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        var login = await _client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest(username, "new-password"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var badLogin = await _client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest(username, "wrong"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);
    }

    [Fact]
    public async Task ReactivationCanRestoreStatusOrReplaceLostPhoneEnrollment()
    {
        await AuthenticateAsync();
        var email = NewEmail();
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        var originalCode = MessageFor(email).Code;

        var store = factory.Services.GetRequiredService<InMemoryStore>();
        var storedEmployee = Assert.Single(store.Employees, e => e.Id == worker.Id);
        storedEmployee.Status = EmployeeStatus.Ready;
        var device = new DeviceKey { Id = 123456, EmployeeId = worker.Id, PublicKey = "old" };
        store.DeviceKeys.Add(device);
        var session = new Session { EmployeeId = worker.Id, DeviceKeyId = device.Id };
        store.Sessions.Add(session);

        var deactivate = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Locked" });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        Assert.NotNull(session.RevokedAt);
        var restore = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Ready" });
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        Assert.Equal("Ready", (await restore.Content.ReadFromJsonAsync<EmployeeResponse>())!.Status);
        Assert.Null(device.RevokedAt);

        await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Locked" });
        var reset = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Initialized", resetEnrollment = true });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        var reinitialized = await reset.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(reinitialized);
        Assert.Equal("Initialized", reinitialized.Status);
        var replacementCode = MessageFor(email).Code;
        Assert.Equal("Sent", reinitialized.EnrollmentEmailStatus);
        Assert.Matches("^[0-9]{4}$", replacementCode);
        Assert.NotEqual(originalCode, replacementCode);
        Assert.NotNull(device.RevokedAt);
        Assert.Equal(1, store.EnrollmentCodes.Count(c => c.EmployeeId == worker.Id && c.UsedAt is null));
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        using var scope = factory.Services.CreateScope();
        var enrollment = scope.ServiceProvider.GetRequiredService<EnrollmentService>();
        Assert.Null(await enrollment.RedeemAsync(originalCode, publicKey, CancellationToken.None));
        Assert.NotNull(await enrollment.RedeemAsync(replacementCode, publicKey, CancellationToken.None));
    }

    [Fact]
    public async Task ConcurrentDuplicateAdminUsernamesCreateOnlyOneAccount()
    {
        await AuthenticateAsync();
        var username = $"concurrent-{Guid.NewGuid():N}";
        var request = new { name = "Admin", email = NewEmail(), role = "Admin", username, password = "password" };
        var responses = await Task.WhenAll(
            _client.PostAsJsonAsync("/api/employees", request),
            _client.PostAsJsonAsync("/api/employees", request));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.BadRequest);
        var store = factory.Services.GetRequiredService<InMemoryStore>();
        Assert.Single(store.UserAccounts, a => a.Username == username);
    }

    [Fact]
    public async Task UnenrolledEmployeeCanOnlyBecomeReadyDirectlyAfterLocking()
    {
        await AuthenticateAsync();
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email = NewEmail(), role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        var promote = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Ready" });
        Assert.Equal(HttpStatusCode.BadRequest, promote.StatusCode);
        await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Locked" });
        var restore = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Ready" });
        Assert.Equal("Ready", (await restore.Content.ReadFromJsonAsync<EmployeeResponse>())!.Status);
    }

    [Fact]
    public async Task IssuedCodeCanOnlyBeRedeemedOnceAndSetsWorkerReady()
    {
        await AuthenticateAsync();
        var email = NewEmail();
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        using var scope = factory.Services.CreateScope();
        var enrollment = scope.ServiceProvider.GetRequiredService<EnrollmentService>();
        var code = MessageFor(email).Code;
        var result = await enrollment.RedeemAsync(code, publicKey, CancellationToken.None);
        Assert.NotNull(result);
        Assert.Equal(worker.Id, result.EmployeeId);
        Assert.Null(await enrollment.RedeemAsync(code, publicKey, CancellationToken.None));
        var read = await _client.GetFromJsonAsync<EmployeeResponse>($"/api/employees/{worker.Id}");
        Assert.Equal("Ready", read!.Status);
    }

    [Fact]
    public async Task ExpiredCodeCannotBeRedeemed()
    {
        await AuthenticateAsync();
        var email = NewEmail();
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        var store = factory.Services.GetRequiredService<InMemoryStore>();
        var storedCode = Assert.Single(store.EnrollmentCodes, c => c.EmployeeId == worker.Id);
        storedCode.ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        using var scope = factory.Services.CreateScope();
        var enrollment = scope.ServiceProvider.GetRequiredService<EnrollmentService>();
        Assert.Null(await enrollment.RedeemAsync(MessageFor(email).Code, publicKey, CancellationToken.None));
        var read = await _client.GetFromJsonAsync<EmployeeResponse>($"/api/employees/{worker.Id}");
        Assert.Equal("Initialized", read!.Status);
    }

    [Fact]
    public async Task EmailIsRequiredOnCreateAndCannotBeClearedOnEdit()
    {
        await AuthenticateAsync();
        var missing = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", role = "Labor" });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        var invalid = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email = "not-an-email", role = "Labor" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email = NewEmail(), role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        var update = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { email = "" });
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task FailedEmailKeepsWorkerAndRestartRetriesWithNewCode()
    {
        await AuthenticateAsync();
        var sender = factory.Services.GetRequiredService<FakeEnrollmentEmailSender>();
        var email = NewEmail();
        sender.Fail = true;
        try
        {
            var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
            Assert.NotNull(worker);
            Assert.Equal("Failed", worker.EnrollmentEmailStatus);
            Assert.Equal("Initialized", worker.Status);

            sender.Fail = false;
            var retry = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { resetEnrollment = true });
            Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
            var result = await retry.Content.ReadFromJsonAsync<EmployeeResponse>();
            Assert.Equal("Sent", result!.EnrollmentEmailStatus);
            Assert.Equal(email, MessageFor(email).Recipient);
            var store = factory.Services.GetRequiredService<InMemoryStore>();
            Assert.Equal(1, store.EnrollmentCodes.Count(c => c.EmployeeId == worker.Id && c.UsedAt is null));
        }
        finally
        {
            sender.Fail = false;
        }
    }

    [Fact]
    public async Task LockAndRestartEnrollmentUnlocksLaborAndInvalidatesOldCode()
    {
        await AuthenticateAsync();
        var email = NewEmail();
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        var oldCode = MessageFor(email).Code;
        var locked = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Locked" });
        Assert.Equal("Locked", (await locked.Content.ReadFromJsonAsync<EmployeeResponse>())!.Status);

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        using var scope = factory.Services.CreateScope();
        var enrollment = scope.ServiceProvider.GetRequiredService<EnrollmentService>();
        Assert.Null(await enrollment.RedeemAsync(oldCode, publicKey, CancellationToken.None));
        var unlocked = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Ready" });
        Assert.Equal("Ready", (await unlocked.Content.ReadFromJsonAsync<EmployeeResponse>())!.Status);
        Assert.Null(await enrollment.RedeemAsync(oldCode, publicKey, CancellationToken.None));
        var store = factory.Services.GetRequiredService<InMemoryStore>();
        Assert.DoesNotContain(store.DeviceKeys, key => key.EmployeeId == worker.Id);
        await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Locked" });

        var restarted = await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { resetEnrollment = true });
        var result = await restarted.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.Equal(HttpStatusCode.OK, restarted.StatusCode);
        Assert.Equal("Initialized", result!.Status);
        Assert.Null(await enrollment.RedeemAsync(oldCode, publicKey, CancellationToken.None));
        Assert.NotNull(await enrollment.RedeemAsync(MessageFor(email).Code, publicKey, CancellationToken.None));
    }

    [Fact]
    public async Task LockingAdminRevokesSessionAndUnlockRestoresLogin()
    {
        await AuthenticateAsync();
        var username = $"locked-{Guid.NewGuid():N}";
        var create = await _client.PostAsJsonAsync("/api/employees", new
        {
            name = "Admin", email = NewEmail(), role = "Admin", username, password = "password"
        });
        var admin = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(admin);
        using var adminClient = factory.CreateClient();
        var login = await adminClient.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest(username, "password"));
        var session = await login.Content.ReadFromJsonAsync<AdminLoginResponse>();
        Assert.NotNull(session);
        adminClient.DefaultRequestHeaders.Add("X-Session-Id", session.SessionId.ToString());
        var locked = await _client.PutAsJsonAsync($"/api/employees/{admin.Id}", new { status = "Locked" });
        Assert.Equal("Locked", (await locked.Content.ReadFromJsonAsync<EmployeeResponse>())!.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminClient.GetAsync("/api/employees")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminClient.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest(username, "password"))).StatusCode);
        var unlocked = await _client.PutAsJsonAsync($"/api/employees/{admin.Id}", new { status = "Ready" });
        Assert.Equal("Ready", (await unlocked.Content.ReadFromJsonAsync<EmployeeResponse>())!.Status);
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest(username, "password"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminClient.GetAsync("/api/employees")).StatusCode);
    }

    [Fact]
    public async Task LockingLaborAccountBlocksNewAndExistingLoginChallenges()
    {
        await AuthenticateAsync();
        var email = NewEmail();
        var create = await _client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        var worker = await create.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        using var scope = factory.Services.CreateScope();
        var enrollment = scope.ServiceProvider.GetRequiredService<EnrollmentService>();
        Assert.NotNull(await enrollment.RedeemAsync(MessageFor(email).Code, publicKey, CancellationToken.None));
        var store = factory.Services.GetRequiredService<InMemoryStore>();
        var device = Assert.Single(store.DeviceKeys, key => key.EmployeeId == worker.Id);
        var login = scope.ServiceProvider.GetRequiredService<LaborLoginService>();
        var challenge = await login.IssueChallengeAsync(device.Id, CancellationToken.None);
        Assert.NotNull(challenge);
        var signature = Convert.ToBase64String(ecdsa.SignData(
            System.Text.Encoding.UTF8.GetBytes(challenge.Nonce),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Locked" });
        Assert.Null(await login.IssueChallengeAsync(device.Id, CancellationToken.None));
        Assert.Null(await login.VerifyAsync(challenge.Id, signature, CancellationToken.None));
        await _client.PutAsJsonAsync($"/api/employees/{worker.Id}", new { status = "Ready" });
        Assert.NotNull(await login.IssueChallengeAsync(device.Id, CancellationToken.None));
    }

    [Fact]
    public async Task UnconfiguredMailServerReportsFailure()
    {
        var sender = new SmtpEnrollmentEmailSender(new ConfigurationBuilder().Build(), new FakeSmtpSecretsHandler());
        var error = await Assert.ThrowsAsync<EnrollmentEmailException>(() =>
            sender.SendAsync("admin@farm.test", "worker@farm.test", "1234", DateTimeOffset.UtcNow, CancellationToken.None));
        Assert.Contains("not configured", error.Message);
    }

    private static string NewEmail() => $"employee-{Guid.NewGuid():N}@farm.test";

    private (string Sender, string Recipient, string Code, DateTimeOffset ExpiresAt) MessageFor(string email) =>
        factory.Services.GetRequiredService<FakeEnrollmentEmailSender>().Messages.Last(message => message.Recipient == email);

    private async Task AuthenticateAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest("admin", "admin"));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<AdminLoginResponse>();
        Assert.NotNull(login);
        _client.DefaultRequestHeaders.Add("X-Session-Id", login.SessionId.ToString());
    }
}
