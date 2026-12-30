using Sylva.Data.Models;

namespace Sylva.Business.Enrollment;

public sealed class EnrollmentService(
    EnrollmentCodeIssuer issuer,
    EnrollmentCodeRedemptionService redemption,
    DeviceKeyRevocationService revocation)
{
    public static readonly TimeSpan CodeLifetime = EnrollmentCodeIssuer.CodeLifetime;

    public Task<IssuedEnrollmentCode?> IssueCodeAsync(int employeeId, CancellationToken ct) =>
        issuer.IssueCodeAsync(employeeId, ct);

    public Task<EnrollmentResult?> RedeemAsync(string code, string publicKey, CancellationToken ct) =>
        redemption.RedeemAsync(code, publicKey, ct);

    public Task<bool> RevokeDeviceKeyAsync(int keyId, CancellationToken ct) =>
        revocation.RevokeAsync(keyId, ct);

    public (IssuedEnrollmentCode Issued, EnrollmentCode Stored) PrepareInitialCode(int employeeId) =>
        issuer.PrepareInitialCode(employeeId);
}
