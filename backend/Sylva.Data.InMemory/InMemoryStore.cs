using Sylva.Data.Models;

namespace Sylva.Data.InMemory;

public sealed class InMemoryStore
{
    public object SyncRoot { get; } = new();
    public List<Employee> Employees { get; } = [];
    public List<UserAccount> UserAccounts { get; } = [];
    public List<Session> Sessions { get; } = [];
    public List<DeviceKey> DeviceKeys { get; } = [];
    public List<AuthChallenge> AuthChallenges { get; } = [];
    public List<EnrollmentCode> EnrollmentCodes { get; } = [];
    public Dictionary<string, int> EnrollmentFailures { get; } = new(StringComparer.Ordinal);
}
