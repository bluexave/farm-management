namespace Sylva.Data.Models;

public sealed class Session
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int EmployeeId { get; set; }
    public int? DeviceKeyId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastActivityAt { get; set; }

    /// <summary>Sliding inactivity deadline.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Hard cap; activity cannot extend the session beyond this.</summary>
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
