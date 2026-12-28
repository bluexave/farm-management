using Sylva.Data.Models;
using Sylva.Data.Repositories;
using Sylva.Business.Sessions;

namespace Sylva.Api.Auth;

public static class AuthorizationExtensions
{
    public static async Task<(bool IsValid, int? AdminEmployeeId, IResult? ErrorResult)> ValidateAdminSessionAsync(
        this HttpRequest request,
        ISessionRepository sessions,
        IEmployeeRepository employees,
        SessionService sessionService,
        CancellationToken ct)
    {
        if (!request.Headers.TryGetValue("X-Session-Id", out var sessionIdValue))
        {
            return (false, null, TypedResults.Unauthorized());
        }

        if (!Guid.TryParse(sessionIdValue.ToString(), out var sessionId))
        {
            return (false, null, TypedResults.Unauthorized());
        }

        var session = await sessions.FindAsync(sessionId, ct);
        if (session is null)
        {
            return (false, null, TypedResults.Unauthorized());
        }

        var employee = await employees.FindWithAccountAsync(session.EmployeeId, ct);
        if (employee is null || employee.Status != EmployeeStatus.Ready || employee.Role != RoleType.Admin)
        {
            return (false, null, TypedResults.Unauthorized());
        }

        return await sessionService.TouchAsync(sessionId, ct) is null
            ? (false, null, TypedResults.Unauthorized())
            : (true, employee.Id, null);
    }
}
