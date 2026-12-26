using Sylva.Data.Models;

namespace Sylva.Data.Repositories;

public interface IEmployeeRepository
{
    void Add(Employee employee);
    EmployeeRegistrationResult TryRegister(Employee employee, UserAccount? account, EnrollmentCode? enrollment, DateTimeOffset now);
    EmployeeReinitializationResult TryReinitialize(int employeeId, EnrollmentCode enrollment, DateTimeOffset now);
    bool TryChangeStatus(int employeeId, EmployeeStatus status, DateTimeOffset now);
    Task<Employee?> FindWithAccountAsync(int id, CancellationToken ct);
    Task<bool> ExistsAsync(int id, CancellationToken ct);
    Task<int> CountExistingAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
    Task<List<Employee>> ListAsync(CancellationToken ct);
}

public enum EmployeeRegistrationResult
{
    Created,
    UsernameTaken,
    EnrollmentCodeTaken
}

public enum EmployeeReinitializationResult
{
    Reinitialized,
    InvalidStatus,
    EnrollmentCodeTaken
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
