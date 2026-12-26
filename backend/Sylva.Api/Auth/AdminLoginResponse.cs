namespace Sylva.Api.Auth;

public sealed record AdminLoginResponse(Guid SessionId, DateTimeOffset ExpiresAt, DateTimeOffset AbsoluteExpiresAt);
