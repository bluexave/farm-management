using Farm.Business.Security;
using Farm.Data.Models;

namespace Farm.Data.InMemory;

public static class MockFarmData
{
    public static InMemoryStore Create()
    {
        var store = new InMemoryStore();
        var now = DateTimeOffset.UtcNow;

        AddEmployee(store, 1, "Active Admin", RoleType.Admin, isActive: true, now, AccountStatus.Ready, "admin", "admin-password");
        AddEmployee(store, 2, "Locked Admin", RoleType.Admin, isActive: true, now, AccountStatus.Locked, "locked", "locked-password");
        AddEmployee(store, 3, "Inactive Admin", RoleType.Admin, isActive: false, now, AccountStatus.Ready, "inactive", "inactive-password");
        AddEmployee(store, 4, "Labor Worker", RoleType.Labor, isActive: true, now);

        return store;
    }

    private static void AddEmployee(
        InMemoryStore store,
        int id,
        string name,
        RoleType role,
        bool isActive,
        DateTimeOffset now,
        AccountStatus? status = null,
        string? username = null,
        string? password = null)
    {
        store.Employees.Add(new Employee
        {
            Id = id,
            Name = name,
            Email = $"{username ?? "employee" + id}@farm.test",
            Role = role,
            IsActive = isActive,
            CreatedAt = now
        });

        if (status is not null && username is not null && password is not null)
        {
            store.UserAccounts.Add(new UserAccount
            {
                EmployeeId = id,
                Status = status.Value,
                Username = username,
                PasswordHash = PasswordHashing.Hash(password)
            });
        }
    }
}
