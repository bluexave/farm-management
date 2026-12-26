using Sylva.Data.Models;

namespace Sylva.Data.Repositories;

public interface IEnrollmentRepository
{
    void Add(EnrollmentCode code);
    Task<EnrollmentCode?> FindActiveByHashAsync(string codeHash, DateTimeOffset now, CancellationToken ct);
    Task<int?> TryRedeemAsync(int id, string publicKey, DateTimeOffset now, CancellationToken ct);
}
