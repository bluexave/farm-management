using Farm.Data.Models;

namespace Farm.Data.Repositories;

public interface IEmployeeRepository
{
    void Add(Employee employee);
    Task<Employee?> FindWithAccountAsync(int id, CancellationToken ct);
    Task<bool> ExistsAsync(int id, CancellationToken ct);
    Task<int> CountExistingAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
    Task<List<Employee>> ListAsync(CancellationToken ct);
}

public interface IUserAccountRepository
{
    void Add(UserAccount account);
    Task<UserAccount?> FindByEmployeeIdAsync(int employeeId, CancellationToken ct);
    Task<UserAccount?> FindByUsernameAsync(string username, CancellationToken ct);
}

public interface ISessionRepository
{
    void Add(Session session);
    Task<Session?> FindAsync(Guid id, CancellationToken ct);
    Task RevokeForDeviceKeyAsync(int deviceKeyId, DateTimeOffset now, CancellationToken ct);
    Task RevokeForEmployeeAsync(int employeeId, DateTimeOffset now, CancellationToken ct);
}

public interface IAuthChallengeRepository
{
    void Add(AuthChallenge challenge);
    Task<AuthChallenge?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> TryMarkUsedAsync(Guid id, DateTimeOffset usedAt, CancellationToken ct);
}
