using Farm.Business.Security;
using Farm.Data.Models;

namespace Farm.Data.InMemory;

public static class MockFarmData
{
    public static InMemoryStore Create()
    {
        var store = new InMemoryStore();
        var now = DateTimeOffset.UtcNow;

        AddEmployee(store, 1, "Xave", RoleType.Admin, EmployeeStatus.Ready, now, "xavier_baldovino@yahoo.com","admin", "admin");
        AddEmployee(store, 2, "Locked Admin", RoleType.Admin, EmployeeStatus.Locked, now, null, "locked", "locked-password");
        AddEmployee(store, 3, "Inactive Admin", RoleType.Admin, EmployeeStatus.Locked, now, null, "inactive", "inactive-password");
        AddEmployee(store, 4, "Labor Worker", RoleType.Labor, EmployeeStatus.Ready, now);

        return store;
    }

    private static void AddEmployee(
        InMemoryStore store,
        int id,
        string name,
        RoleType role,
        EmployeeStatus status,
        DateTimeOffset now,
        string? email = null,
        string? username = null,
        string? password = null)
    {
        store.Employees.Add(new Employee
        {
            Id = id,
            Name = name,
            Email = email ?? $"{username ?? "employee" + id}@farm.com",
            Role = role,
            Status = status,
            CreatedAt = now
        });

        store.UserAccounts.Add(new UserAccount
        {
            EmployeeId = id,
            Username = username,
            PasswordHash = password is null ? null : PasswordHashing.Hash(password)
        });
    }
}
