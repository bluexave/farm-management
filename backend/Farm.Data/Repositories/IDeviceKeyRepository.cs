using Farm.Data.Models;

namespace Farm.Data.Repositories;

public interface IDeviceKeyRepository
{
    void Add(DeviceKey key);
    Task<DeviceKey?> FindActiveByIdAsync(int id, CancellationToken ct);
    Task<List<string>> ListActivePublicKeysAsync(int employeeId, CancellationToken ct);
}
