using Farm.Data.Models;

namespace Farm.Data.Repositories;

public interface IEnrollmentRepository
{
    void Add(EnrollmentCode code);
    Task<EnrollmentCode?> FindActiveByHashAsync(string codeHash, DateTimeOffset now, CancellationToken ct);
    Task<bool> TryMarkUsedAsync(int id, DateTimeOffset usedAt, CancellationToken ct);
}
