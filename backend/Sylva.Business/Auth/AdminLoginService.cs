using Sylva.Business.Security;
using Sylva.Business.Sessions;
using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Business.Auth;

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
            || employee.Status != EmployeeStatus.Ready
            || employee.Role != RoleType.Admin)
        {
            return null;
        }

        return await sessions.CreateAsync(employee.Id, null, ct);
    }
}
