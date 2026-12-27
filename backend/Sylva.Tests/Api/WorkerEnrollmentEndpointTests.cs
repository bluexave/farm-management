using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Sylva.Api.Auth;
using Sylva.Api.Employee;
using Sylva.Data.InMemory;
using Microsoft.Extensions.DependencyInjection;

namespace Sylva.Tests.Api;

public sealed class WorkerEnrollmentEndpointTests(ApiFixture factory) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task EnrollsOnceAndVerifiesSignedChallenge()
    {
        using var client = factory.CreateClient();
        await Authenticate(client);
        var email = $"{Guid.NewGuid():N}@farm.test";
        var created = await client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var code = factory.Services.GetRequiredService<FakeEnrollmentEmailSender>().Messages.Last(m => m.Recipient == email).Code;
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = Enrollment(key, code);

        var response = await client.PostAsJsonAsync("/api/auth/worker/enroll", request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var enrolled = await response.Content.ReadFromJsonAsync<WorkerEnrollmentResponse>();
        Assert.NotNull(enrolled);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/worker/enroll", request)).StatusCode);

        var challengeResponse = await client.PostAsJsonAsync("/api/auth/worker/test/challenge", new WorkerChallengeRequest(enrolled.DeviceKeyId));
        var challenge = await challengeResponse.Content.ReadFromJsonAsync<WorkerChallengeResponse>();
        Assert.NotNull(challenge);
        var verify = new WorkerVerifyRequest(challenge.Id, Sign(key, challenge.Nonce));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/worker/test/verify", verify)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/worker/test/verify", verify)).StatusCode);
        var otherChallenge = await (await client.PostAsJsonAsync("/api/auth/worker/test/challenge", new WorkerChallengeRequest(enrolled.DeviceKeyId)))
            .Content.ReadFromJsonAsync<WorkerChallengeResponse>();
        Assert.NotNull(otherChallenge);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/worker/test/verify",
            new WorkerVerifyRequest(otherChallenge.Id, Sign(key, otherChallenge.Nonce + "x")))).StatusCode);
    }

    [Fact]
    public async Task FiveFailedAttemptsBlockKeyUntilAdminUnblocks()
    {
        using var client = factory.CreateClient();
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var fingerprint = Convert.ToHexString(SHA256.HashData(key.ExportSubjectPublicKeyInfo()));
        for (var i = 0; i < 4; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/worker/enroll", Enrollment(key, "9999"))).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.PostAsJsonAsync("/api/auth/worker/enroll", Enrollment(key, "9999"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/worker/blocked")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"/api/auth/worker/blocked/{fingerprint}")).StatusCode);
        await Authenticate(client);
        var blocked = await client.GetFromJsonAsync<string[]>("/api/auth/worker/blocked");
        Assert.Contains(fingerprint, blocked!);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/auth/worker/blocked/{fingerprint}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/worker/enroll", Enrollment(key, "9999"))).StatusCode);
    }

    [Fact]
    public async Task ExpiredCodeIsRejectedAndConcurrentRedemptionOnlySucceedsOnce()
    {
        using var client = factory.CreateClient();
        await Authenticate(client);
        var email = $"{Guid.NewGuid():N}@farm.test";
        var created = await client.PostAsJsonAsync("/api/employees", new { name = "Worker", email, role = "Labor" });
        var worker = await created.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(worker);
        var code = factory.Services.GetRequiredService<FakeEnrollmentEmailSender>().Messages.Last(m => m.Recipient == email).Code;
        var store = factory.Services.GetRequiredService<InMemoryStore>();
        var stored = store.EnrollmentCodes.Single(c => c.EmployeeId == worker.Id);
        var expiry = stored.ExpiresAt;
        stored.ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        using var first = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/worker/enroll", Enrollment(first, code))).StatusCode);
        stored.ExpiresAt = expiry;
        using var second = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var responses = await Task.WhenAll(
            client.PostAsJsonAsync("/api/auth/worker/enroll", Enrollment(first, code)),
            client.PostAsJsonAsync("/api/auth/worker/enroll", Enrollment(second, code)));
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ConcurrentFailuresBlockOnTheFifthAttempt()
    {
        using var isolated = new ApiFixture();
        using var client = isolated.CreateClient();
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = Enrollment(key, "9999");
        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => client.PostAsJsonAsync("/api/auth/worker/enroll", request)));
        Assert.Equal(4, responses.Count(response => response.StatusCode == HttpStatusCode.Unauthorized));
        Assert.Equal(6, responses.Count(response => response.StatusCode == HttpStatusCode.Locked));
    }

    private static WorkerEnrollmentRequest Enrollment(ECDsa key, string code) =>
        new(code, Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()), Sign(key, $"sylvalens-enrollment-v1:{code}"));

    private static string Sign(ECDsa key, string payload) => Convert.ToBase64String(key.SignData(
        Encoding.UTF8.GetBytes(payload), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

    private static async Task Authenticate(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/admin/login", new AdminLoginRequest("admin", "admin"));
        var session = await response.Content.ReadFromJsonAsync<AdminLoginResponse>();
        Assert.NotNull(session);
        client.DefaultRequestHeaders.Add("X-Session-Id", session.SessionId.ToString());
    }
}
