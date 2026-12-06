namespace Farm.Data.Models;

public sealed class Employee
{
    /// <summary>Database-generated; doubles as the employee number.</summary>
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public RoleType Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public UserAccount? Account { get; set; }
}
