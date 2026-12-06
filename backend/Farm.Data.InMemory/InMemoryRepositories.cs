using Farm.Data.Models;
using Farm.Data.Repositories;

namespace Farm.Data.InMemory;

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

    public Task<bool> TryMarkUsedAsync(int id, DateTimeOffset usedAt, CancellationToken ct)
    {
        lock (store.SyncRoot)
        {
            var code = store.EnrollmentCodes.FirstOrDefault(c => c.Id == id && c.UsedAt is null);
            if (code is null)
            {
                return Task.FromResult(false);
            }

            code.UsedAt = usedAt;
            return Task.FromResult(true);
        }
    }
}

public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct) => Task.FromResult(0);
}
