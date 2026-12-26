namespace Sylva.Data.Models;

public sealed class UserAccount
{
    public int EmployeeId { get; set; }

    /// <summary>Set for manager accounts only; labor accounts authenticate with device keys.</summary>
    public string? Username { get; set; }
    public string? PasswordHash { get; set; }
}
