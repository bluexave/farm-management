using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Data.InMemory;

public sealed class InMemoryEmployeeRepository(InMemoryStore store) : IEmployeeRepository
{
    public void Add(Employee employee)
    {
        lock (store.SyncRoot)
        {
            employee.Id = checked((store.Employees.Max(e => (int?)e.Id) ?? 0) + 1);
            store.Employees.Add(employee);
        }
    }

    public EmployeeRegistrationResult TryRegister(Employee employee, UserAccount? account, EnrollmentCode? enrollment, DateTimeOffset now)
    {
        lock (store.SyncRoot)
        {
            if (account?.Username is not null && store.UserAccounts.Any(a =>
                string.Equals(a.Username, account.Username, StringComparison.OrdinalIgnoreCase)))
                return EmployeeRegistrationResult.UsernameTaken;

            if (enrollment is not null && store.EnrollmentCodes.Any(c =>
                c.CodeHash == enrollment.CodeHash && c.UsedAt is null && c.ExpiresAt > now))
                return EmployeeRegistrationResult.EnrollmentCodeTaken;

            var employeeId = checked((store.Employees.Max(e => (int?)e.Id) ?? 0) + 1);
            var enrollmentId = enrollment is null ? 0 : checked((store.EnrollmentCodes.Max(e => (int?)e.Id) ?? 0) + 1);
            employee.Id = employeeId;
            store.Employees.Add(employee);
            if (account is not null)
            {
                account.EmployeeId = employee.Id;
                store.UserAccounts.Add(account);
                employee.Account = account;
            }
            if (enrollment is not null)
            {
                enrollment.Id = enrollmentId;
                enrollment.EmployeeId = employee.Id;
                store.EnrollmentCodes.Add(enrollment);
            }
            return EmployeeRegistrationResult.Created;
        }
    }

    public EmployeeReinitializationResult TryReinitialize(int employeeId, EnrollmentCode enrollment, DateTimeOffset now)
    {
        lock (store.SyncRoot)
        {
            var employee = store.Employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee is null || employee.Role != RoleType.Labor)
                return EmployeeReinitializationResult.InvalidStatus;
            var account = store.UserAccounts.FirstOrDefault(a => a.EmployeeId == employeeId);
            if (store.EnrollmentCodes.Any(c => c.CodeHash == enrollment.CodeHash && c.UsedAt is null && c.ExpiresAt > now))
                return EmployeeReinitializationResult.EnrollmentCodeTaken;

            var enrollmentId = checked((store.EnrollmentCodes.Max(e => (int?)e.Id) ?? 0) + 1);
            foreach (var existing in store.EnrollmentCodes.Where(c => c.EmployeeId == employeeId && c.UsedAt is null))
                existing.UsedAt = now;
            foreach (var key in store.DeviceKeys.Where(k => k.EmployeeId == employeeId && k.RevokedAt is null))
                key.RevokedAt = now;
            foreach (var session in store.Sessions.Where(s => s.EmployeeId == employeeId && s.RevokedAt is null))
                session.RevokedAt = now;
            enrollment.Id = enrollmentId;
            store.EnrollmentCodes.Add(enrollment);
            employee.Status = EmployeeStatus.Initialized;
            if (account is null)
            {
                account = new UserAccount { EmployeeId = employeeId };
                store.UserAccounts.Add(account);
                employee.Account = account;
            }
            return EmployeeReinitializationResult.Reinitialized;
        }
    }

    public bool TryChangeStatus(int employeeId, EmployeeStatus status, DateTimeOffset now)
    {
        lock (store.SyncRoot)
        {
            var employee = store.Employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee is null)
                return false;
            if (employee.Status == status)
                return true;
            if (status == EmployeeStatus.Locked && employee.Status is EmployeeStatus.Initialized or EmployeeStatus.Ready)
            {
                employee.Status = EmployeeStatus.Locked;
                foreach (var session in store.Sessions.Where(s => s.EmployeeId == employeeId && s.RevokedAt is null))
                    session.RevokedAt = now;
                return true;
            }
            if (status == EmployeeStatus.Ready && employee.Status == EmployeeStatus.Locked)
            {
                employee.Status = EmployeeStatus.Ready;
                return true;
            }
            return false;
        }
    }

    public Task<Employee?> FindWithAccountAsync(int id, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            var employee = store.Employees.FirstOrDefault(e => e.Id == id);
            if (employee is not null)
            {
                employee.Account ??= store.UserAccounts.FirstOrDefault(a => a.EmployeeId == id);
            }

            return Task.FromResult(employee);
        }
    }

    public Task<bool> ExistsAsync(int id, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.Employees.Any(e => e.Id == id));
        }
    }

    public Task<int> CountExistingAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.Employees.Count(e => ids.Contains(e.Id)));
        }
    }

    public Task<List<Employee>> ListAsync(CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            foreach (var employee in store.Employees)
                employee.Account ??= store.UserAccounts.FirstOrDefault(a => a.EmployeeId == employee.Id);
            return Task.FromResult(store.Employees.ToList());
        }
    }
}

public sealed class InMemoryUserAccountRepository(InMemoryStore store) : IUserAccountRepository
{
    public void Add(UserAccount account)
    {
        lock (store.SyncRoot)
        {
            store.UserAccounts.Add(account);
        }
    }

    public Task<UserAccount?> FindByEmployeeIdAsync(int employeeId, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.UserAccounts.FirstOrDefault(a => a.EmployeeId == employeeId));
        }
    }

    public Task<UserAccount?> FindByUsernameAsync(string username, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.UserAccounts.FirstOrDefault(a =>
                a.Username is not null && string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase)));
        }
    }
}

public sealed class InMemorySessionRepository(InMemoryStore store) : ISessionRepository
{
    public void Add(Session session)
    {
        lock (store.SyncRoot)
        {
            store.Sessions.Add(session);
        }
    }

    public Task<Session?> FindAsync(Guid id, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.Sessions.FirstOrDefault(s => s.Id == id));
        }
    }

    public Task RevokeForDeviceKeyAsync(int deviceKeyId, DateTimeOffset now, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            foreach (var session in store.Sessions.Where(s => s.DeviceKeyId == deviceKeyId && s.RevokedAt is null))
            {
                session.RevokedAt = now;
            }
        }

        return Task.CompletedTask;
    }

    public Task RevokeForEmployeeAsync(int employeeId, DateTimeOffset now, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            foreach (var session in store.Sessions.Where(s => s.EmployeeId == employeeId && s.RevokedAt is null))
            {
                session.RevokedAt = now;
            }
        }

        return Task.CompletedTask;
    }
}

public sealed class InMemoryDeviceKeyRepository(InMemoryStore store) : IDeviceKeyRepository
{
    public void Add(DeviceKey key)
    {
        lock (store.SyncRoot)
        {
            key.Id = checked((store.DeviceKeys.Max(k => (int?)k.Id) ?? 0) + 1);
            store.DeviceKeys.Add(key);
        }
    }

    public Task<DeviceKey?> FindActiveByIdAsync(int id, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.DeviceKeys.FirstOrDefault(k => k.Id == id && k.RevokedAt is null));
        }
    }

    public Task<List<string>> ListActivePublicKeysAsync(int employeeId, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.DeviceKeys
                .Where(k => k.EmployeeId == employeeId && k.RevokedAt is null)
                .Select(k => k.PublicKey)
                .ToList());
        }
    }

}

public sealed class InMemoryAuthChallengeRepository(InMemoryStore store) : IAuthChallengeRepository
{
    public void Add(AuthChallenge challenge)
    {
        lock (store.SyncRoot)
        {
            store.AuthChallenges.Add(challenge);
        }
    }

    public Task<AuthChallenge?> FindAsync(Guid id, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.AuthChallenges.FirstOrDefault(c => c.Id == id));
        }
    }

    public Task<bool> TryMarkUsedAsync(Guid id, DateTimeOffset usedAt, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            var challenge = store.AuthChallenges.FirstOrDefault(c => c.Id == id && c.UsedAt is null);
            if (challenge is null)
            {
                return Task.FromResult(false);
            }

            challenge.UsedAt = usedAt;
            return Task.FromResult(true);
        }
    }
}

public sealed class InMemoryEnrollmentRepository(InMemoryStore store) : IEnrollmentRepository
{
    public void Add(EnrollmentCode code)
    {
        lock (store.SyncRoot)
        {
            code.Id = checked((store.EnrollmentCodes.Max(e => (int?)e.Id) ?? 0) + 1);
            store.EnrollmentCodes.Add(code);
        }
    }

    public Task<EnrollmentCode?> FindActiveByHashAsync(string codeHash, DateTimeOffset now, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            return Task.FromResult(store.EnrollmentCodes.FirstOrDefault(c =>
                c.CodeHash == codeHash && c.UsedAt is null && c.ExpiresAt > now));
        }
    }

    public Task<int?> TryRedeemAsync(int id, string publicKey, DateTimeOffset now, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            var code = store.EnrollmentCodes.FirstOrDefault(c => c.Id == id && c.UsedAt is null && c.ExpiresAt > now);
            var employee = code is null ? null : store.Employees.FirstOrDefault(e => e.Id == code.EmployeeId);
            if (employee is null || employee.Role != RoleType.Labor || employee.Status != EmployeeStatus.Initialized)
                return Task.FromResult<int?>(null);

            var keyId = checked((store.DeviceKeys.Max(k => (int?)k.Id) ?? 0) + 1);
            store.DeviceKeys.Add(new DeviceKey { Id = keyId, EmployeeId = employee.Id, PublicKey = publicKey, RegisteredAt = now });
            code!.UsedAt = now;
            employee.Status = EmployeeStatus.Ready;
            return Task.FromResult<int?>(employee.Id);
        }
    }
}

public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct) => Task.FromResult(0);
}

public sealed class InMemoryWorkerEnrollmentRepository(InMemoryStore store) : IWorkerEnrollmentRepository
{
    public WorkerEnrollmentResult TryEnroll(string codeHash, string publicKey, string fingerprint, DateTimeOffset now)
    {
        lock (store.SyncRoot)
        {
            store.EnrollmentFailures.TryGetValue(fingerprint, out var failures);
            if (failures >= 5)
                return new(WorkerEnrollmentStatus.Blocked);

            var code = store.EnrollmentCodes.FirstOrDefault(c =>
                c.CodeHash == codeHash && c.UsedAt is null && c.ExpiresAt > now);
            var employee = code is null ? null : store.Employees.FirstOrDefault(e => e.Id == code.EmployeeId);
            if (employee is null || employee.Role != RoleType.Labor || employee.Status != EmployeeStatus.Initialized)
            {
                store.EnrollmentFailures[fingerprint] = ++failures;
                return new(failures >= 5 ? WorkerEnrollmentStatus.Blocked : WorkerEnrollmentStatus.InvalidCode);
            }

            var keyId = checked((store.DeviceKeys.Max(k => (int?)k.Id) ?? 0) + 1);
            store.DeviceKeys.Add(new DeviceKey { Id = keyId, EmployeeId = employee.Id, PublicKey = publicKey, RegisteredAt = now });
            code!.UsedAt = now;
            employee.Status = EmployeeStatus.Ready;
            store.EnrollmentFailures.Remove(fingerprint);
            return new(WorkerEnrollmentStatus.Enrolled, keyId);
        }
    }

    public IReadOnlyList<string> ListBlocked()
    {
        lock (store.SyncRoot)
            return store.EnrollmentFailures.Where(pair => pair.Value >= 5).Select(pair => pair.Key).ToArray();
    }

    public bool Unblock(string fingerprint)
    {
        lock (store.SyncRoot)
        {
            if (!store.EnrollmentFailures.TryGetValue(fingerprint, out var failures) || failures < 5)
                return false;
            return store.EnrollmentFailures.Remove(fingerprint);
        }
    }
}
