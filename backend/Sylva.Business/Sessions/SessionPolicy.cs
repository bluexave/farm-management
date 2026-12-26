namespace Sylva.Business.Sessions;

public static class SessionPolicy
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan MaxLifetime = TimeSpan.FromHours(1);

    public static DateTimeOffset IdleDeadline(DateTimeOffset now, DateTimeOffset absoluteExpiresAt)
    {
        var idleExpiresAt = now.Add(IdleTimeout);
        return idleExpiresAt < absoluteExpiresAt ? idleExpiresAt : absoluteExpiresAt;
    }
}
