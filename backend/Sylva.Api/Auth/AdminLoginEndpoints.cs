using Sylva.Business.Auth;
using Sylva.Business.Sessions;

namespace Sylva.Api.Auth;

public static class AdminLoginEndpoints
{
    public static IEndpointRouteBuilder MapAdminLogin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/admin/login", LoginAsync)
            .WithName("AdminLogin")
            .AllowAnonymous();
        app.MapPost("/api/auth/admin/logout", LogoutAsync)
            .WithName("AdminLogout")
            .WithSummary("Revoke the current session")
            .AllowAnonymous();
        return app;
    }

    private static async Task<IResult> LoginAsync(
        AdminLoginRequest request,
        AdminLoginService adminLogin,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(AdminLoginRequest.Username)] = ["Username and password are required."]
            });
        }

        var session = await adminLogin.LoginAsync(request.Username, request.Password, ct);
        if (session is null)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(new AdminLoginResponse(session.Id, session.ExpiresAt, session.AbsoluteExpiresAt));
    }

    private static async Task<IResult> LogoutAsync(
        HttpRequest request,
        SessionService sessions,
        CancellationToken ct)
    {
        if (!request.Headers.TryGetValue("X-Session-Id", out var value) ||
            !Guid.TryParse(value.ToString(), out var sessionId) || sessionId == Guid.Empty)
            return TypedResults.Unauthorized();

        await sessions.RevokeAsync(sessionId, ct);
        return TypedResults.NoContent();
    }
}
