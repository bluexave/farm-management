using Sylva.Business.Auth;
using Sylva.Business.Enrollment;
using Sylva.Business.Sessions;
using Sylva.Data.Repositories;

namespace Sylva.Api.Auth;

public static class WorkerEnrollmentEndpoints
{
    public static void MapWorkerEnrollment(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            return;

        app.MapPost("/api/auth/worker/enroll", Enroll)
            .WithName("EnrollWorkerDevice")
            .WithSummary("Enroll a worker device using an emailed code");
        app.MapGet("/api/auth/worker/blocked", ListBlocked)
            .WithName("ListBlockedWorkerDevices")
            .WithSummary("List blocked device fingerprints for an administrator");
        app.MapDelete("/api/auth/worker/blocked/{fingerprint}", Unblock)
            .WithName("UnblockWorkerDevice")
            .WithSummary("Unblock a device fingerprint");

        app.MapPost("/api/auth/worker/test/challenge", IssueChallenge)
            .WithName("TestWorkerChallenge");
        app.MapPost("/api/auth/worker/test/verify", VerifyChallenge)
            .WithName("TestWorkerSignature");
    }

    private static IResult Enroll(WorkerEnrollmentRequest request, WorkerEnrollmentService service, HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (request.Code is null || request.PublicKey is null || request.Signature is null)
            return TypedResults.BadRequest();
        var result = service.Enroll(request.Code, request.PublicKey, request.Signature);
        return result?.Status switch
        {
            WorkerEnrollmentStatus.Enrolled => TypedResults.Ok(new WorkerEnrollmentResponse(result.DeviceKeyId!.Value)),
            WorkerEnrollmentStatus.Blocked => TypedResults.Problem(statusCode: StatusCodes.Status423Locked, title: "Device blocked. Contact admin to unblock."),
            _ => TypedResults.Unauthorized()
        };
    }

    private static async Task<IResult> ListBlocked(HttpRequest request, ISessionRepository sessions,
        IEmployeeRepository employees, SessionService sessionService, WorkerEnrollmentService service, CancellationToken ct)
    {
        var (valid, _, error) = await request.ValidateAdminSessionAsync(sessions, employees, sessionService, ct);
        return valid ? TypedResults.Ok(service.ListBlocked()) : error!;
    }

    private static async Task<IResult> Unblock(string fingerprint, HttpRequest request,
        ISessionRepository sessions, IEmployeeRepository employees, SessionService sessionService,
        WorkerEnrollmentService service, CancellationToken ct)
    {
        var (valid, _, error) = await request.ValidateAdminSessionAsync(sessions, employees, sessionService, ct);
        if (!valid)
            return error!;
        return service.Unblock(fingerprint) ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<IResult> IssueChallenge(WorkerChallengeRequest request, LaborLoginService service, CancellationToken ct)
    {
        var challenge = await service.IssueChallengeAsync(request.DeviceKeyId, ct);
        return challenge is null ? TypedResults.Unauthorized() : TypedResults.Ok(new WorkerChallengeResponse(challenge.Id, challenge.Nonce));
    }

    private static async Task<IResult> VerifyChallenge(WorkerVerifyRequest request, LaborLoginService service, CancellationToken ct)
    {
        if (request.Signature is null)
            return TypedResults.BadRequest();
        var session = await service.VerifyAsync(request.ChallengeId, request.Signature, ct);
        return session is null ? TypedResults.Unauthorized() : TypedResults.Ok(new WorkerVerificationResponse(session.Id));
    }
}

/// <summary>Code and proof of possession for a worker device.</summary>
public sealed record WorkerEnrollmentRequest(string? Code, string? PublicKey, string? Signature);
/// <summary>Identifier of the newly registered device key.</summary>
public sealed record WorkerEnrollmentResponse(int DeviceKeyId);
/// <summary>Device key identifier for a development verification challenge.</summary>
public sealed record WorkerChallengeRequest(int DeviceKeyId);
/// <summary>One-use challenge for a device signature.</summary>
public sealed record WorkerChallengeResponse(Guid Id, string Nonce);
/// <summary>Signed development verification challenge.</summary>
public sealed record WorkerVerifyRequest(Guid ChallengeId, string? Signature);
/// <summary>Session created by a successful development verification.</summary>
public sealed record WorkerVerificationResponse(Guid SessionId);
