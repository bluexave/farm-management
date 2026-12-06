using Farm.Business.Security;
using Farm.Business.Sessions;
using Farm.Data.Models;
using Farm.Data.Repositories;

namespace Farm.Business.Auth;

public sealed class AdminLoginService(
    IUserAccountRepository accounts,
    IEmployeeRepository employees,
    SessionService sessions)
{
    public async Task<Session?> LoginAsync(string username, string password, CancellationToken ct)
    {
        var account = await accounts.FindByUsernameAsync(username.Trim(), ct);
        if (account?.PasswordHash is null || !PasswordHashing.Verify(password, account.PasswordHash))
        {
            return null;
        }

        var employee = await employees.FindWithAccountAsync(account.EmployeeId, ct);
        if (employee is null
            || !employee.IsActive
            || employee.RoleId != RoleIds.Admin
            || account.Status != AccountStatus.Ready)
        {
            return null;
        }

        return await sessions.CreateAsync(employee.Id, null, ct);
    }
}
