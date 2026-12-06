namespace Farm.Data.Models;

public sealed class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public static class RoleIds
{
    public const int Admin = 1;
    public const int Labor = 2;
}

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Labor = "Labor";

    public static string FromId(int roleId) => roleId == RoleIds.Admin ? Admin : Labor;
}
