namespace Sylva.Data.Models;

public sealed class EnrollmentCode
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}
