using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Api.Auth;

public static class AuthorizationExtensions
{
    public static async Task<(bool IsValid, int? AdminEmployeeId, IResult? ErrorResult)> ValidateAdminSessionAsync(
        this HttpRequest request,
        ISessionRepository sessions,
        IEmployeeRepository employees)
    {
        // Extract SessionId from header
        if (!request.Headers.TryGetValue("X-Session-Id", out var sessionIdValue))
        {
            return (false, null, TypedResults.Unauthorized());
        }

        if (!Guid.TryParse(sessionIdValue.ToString(), out var sessionId))
        {
            return (false, null, TypedResults.Unauthorized());
        }

        // Find session
        var session = await sessions.FindAsync(sessionId, default);
        if (session is null)
        {
            return (false, null, TypedResults.Unauthorized());
        }

        // Check expiration
        if (session.ExpiresAt <= DateTimeOffset.UtcNow || session.AbsoluteExpiresAt <= DateTimeOffset.UtcNow)
        {
            return (false, null, TypedResults.Unauthorized());
        }

        // Check revocation
        if (session.RevokedAt.HasValue)
        {
            return (false, null, TypedResults.Unauthorized());
        }

        // Get employee and verify admin role
        var employee = await employees.FindWithAccountAsync(session.EmployeeId, default);
        if (employee is null || employee.Status != EmployeeStatus.Ready || employee.Role != RoleType.Admin)
        {
            return (false, null, TypedResults.Unauthorized());
        }

        return (true, employee.Id, null);
    }
}
