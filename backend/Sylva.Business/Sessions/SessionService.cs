using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Business.Sessions;

public sealed class SessionService(
    ISessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider time)
{
    public async Task<Session> CreateAsync(int employeeId, int? deviceKeyId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var absoluteExpiresAt = now.Add(SessionPolicy.MaxLifetime);
        var session = new Session
        {
            EmployeeId = employeeId,
            DeviceKeyId = deviceKeyId,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = SessionPolicy.IdleDeadline(now, absoluteExpiresAt),
            AbsoluteExpiresAt = absoluteExpiresAt
        };
        sessions.Add(session);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    public async Task<Session?> TouchAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await sessions.FindAsync(sessionId, ct);
        var now = time.GetUtcNow();
        if (session is null || session.RevokedAt is not null || now >= session.ExpiresAt || now >= session.AbsoluteExpiresAt)
        {
            return null;
        }

        session.LastActivityAt = now;
        session.ExpiresAt = SessionPolicy.IdleDeadline(now, session.AbsoluteExpiresAt);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    public async Task RevokeAsync(Guid sessionId, CancellationToken ct)
    {
        var session = await sessions.FindAsync(sessionId, ct);
        if (session is null || session.RevokedAt is not null)
            return;

        session.RevokedAt = time.GetUtcNow();
        await unitOfWork.SaveChangesAsync(ct);
    }
}
