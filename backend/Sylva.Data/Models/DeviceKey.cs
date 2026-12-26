namespace Sylva.Data.Models;

public sealed class DeviceKey
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string PublicKey { get; set; } = string.Empty;
    public DateTimeOffset RegisteredAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
