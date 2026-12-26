using Sylva.Business.Auth;

namespace Sylva.Api.Auth;

public static class AdminLoginEndpoints
{
    public static IEndpointRouteBuilder MapAdminLogin(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/admin/login", LoginAsync)
            .WithName("AdminLogin");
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
}
