namespace Sylva.Data.Models;

public enum EmployeeStatus
{
    Initialized = 1,
    Ready = 2,
    Locked = 3
}

public sealed class Employee
{
    /// <summary>Database-generated; doubles as the employee number.</summary>
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public RoleType Role { get; set; }
    public EmployeeStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public UserAccount? Account { get; set; }
}
