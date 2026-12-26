namespace Sylva.Data.Models;

public enum RoleType
{
    Admin = 1,
    Labor = 2
}

public sealed class Role
{
    public int Id { get; set; }

    public RoleType Type => (RoleType)Id;

    public string Name => Type.ToString();
}
