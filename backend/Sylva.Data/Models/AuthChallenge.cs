namespace Sylva.Data.Models;

public sealed class AuthChallenge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int DeviceKeyId { get; set; }
    public string Nonce { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}
