using Sylva.Business.Security;
using Sylva.Data.Repositories;
using Microsoft.Extensions.Options;

namespace Sylva.Business.Enrollment;

public sealed class EnrollmentCodeRedemptionService(
    IEnrollmentRepository enrollments,
    IUnitOfWork unitOfWork,
    TimeProvider time,
    EnrollmentCodeHasher codeHasher,
    IOptions<BrokerSettings> broker)
{
    public async Task<EnrollmentResult?> RedeemAsync(string code, string publicKey, CancellationToken ct)
    {
        if (!DeviceSignatures.IsValidPublicKey(publicKey))
            return null;

        var now = time.GetUtcNow();
        var enrollment = await enrollments.FindActiveByHashAsync(codeHasher.Hash(code), now, ct);
        if (enrollment is null)
            return null;

        var employeeId = await enrollments.TryRedeemAsync(enrollment.Id, publicKey, now, ct);
        if (employeeId is null)
            return null;

        await unitOfWork.SaveChangesAsync(ct);
        return new EnrollmentResult(employeeId.Value, broker.Value.Uri, broker.Value.QueueName);
    }
}
