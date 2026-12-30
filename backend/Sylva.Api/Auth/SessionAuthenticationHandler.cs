using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Sylva.Business.Sessions;
using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Api.Auth;

public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    TimeProvider time)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Session";
    public const string SessionHeaderName = "X-Session-Id";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(SessionHeaderName, out var sessionIdValue) ||
            !Guid.TryParse(sessionIdValue.ToString(), out var sessionId) ||
            sessionId == Guid.Empty)
            return AuthenticateResult.NoResult();

        var sessions = Context.RequestServices.GetRequiredService<ISessionRepository>();
        var employees = Context.RequestServices.GetRequiredService<IEmployeeRepository>();
        var sessionService = Context.RequestServices.GetRequiredService<SessionService>();
        var session = await sessions.FindAsync(sessionId, Context.RequestAborted);
        if (session is null)
            return AuthenticateResult.NoResult();

        var employee = await employees.FindWithAccountAsync(session.EmployeeId, Context.RequestAborted);
        if (employee is null || employee.Status != EmployeeStatus.Ready)
            return AuthenticateResult.NoResult();

        if (employee.Role == RoleType.Admin)
        {
            if (await sessionService.TouchAsync(sessionId, Context.RequestAborted) is null)
                return AuthenticateResult.NoResult();
        }
        else
        {
            var now = time.GetUtcNow();
            if (session.RevokedAt is not null || now >= session.ExpiresAt || now >= session.AbsoluteExpiresAt)
                return AuthenticateResult.NoResult();
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, employee.Id.ToString()),
            new Claim(ClaimTypes.Role, employee.Role.ToString())
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return AuthenticateResult.Success(ticket);
    }
}
