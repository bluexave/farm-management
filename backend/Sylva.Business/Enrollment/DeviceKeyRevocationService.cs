using Sylva.Data.Repositories;

namespace Sylva.Business.Enrollment;

public sealed class DeviceKeyRevocationService(
    IDeviceKeyRepository deviceKeys,
    IUnitOfWork unitOfWork,
    TimeProvider time)
{
    public async Task<bool> RevokeAsync(int keyId, CancellationToken ct)
    {
        var key = await deviceKeys.FindActiveByIdAsync(keyId, ct);
        if (key is null)
            return false;

        key.RevokedAt = time.GetUtcNow();
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }
}
