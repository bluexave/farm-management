using System.Security.Cryptography;
using System.Text;
using Sylva.Business.Security;
using Sylva.Data.Models;
using Sylva.Data.Repositories;
using Microsoft.Extensions.Options;

namespace Sylva.Business.Enrollment;

public sealed class EnrollmentService(
    IEmployeeRepository employees,
    IEnrollmentRepository enrollments,
    IDeviceKeyRepository deviceKeys,
    IUnitOfWork unitOfWork,
    TimeProvider time,
    EnrollmentCodeHasher codeHasher,
    IOptions<BrokerSettings> broker)
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromDays(7);

    public async Task<IssuedEnrollmentCode?> IssueCodeAsync(int employeeId, CancellationToken ct)
    {
        if (!await employees.ExistsAsync(employeeId, ct))
        {
            return null;
        }

        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var expiresAt = time.GetUtcNow().Add(CodeLifetime);
        enrollments.Add(new EnrollmentCode
        {
            EmployeeId = employeeId,
            CodeHash = codeHasher.Hash(code),
            ExpiresAt = expiresAt
        });
        await unitOfWork.SaveChangesAsync(ct);
        return new IssuedEnrollmentCode(code, expiresAt);
    }

    public async Task<EnrollmentResult?> RedeemAsync(string code, string publicKey, CancellationToken ct)
    {
        if (!DeviceSignatures.IsValidPublicKey(publicKey))
        {
            return null;
        }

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


    public async Task<bool> RevokeDeviceKeyAsync(int keyId, CancellationToken ct)
    {
        var key = await deviceKeys.FindActiveByIdAsync(keyId, ct);
        if (key is null)
        {
            return false;
        }

        key.RevokedAt = time.GetUtcNow();
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    public (IssuedEnrollmentCode Issued, EnrollmentCode Stored) PrepareInitialCode(int employeeId)
    {
        var code = RandomNumberGenerator.GetInt32(10_000).ToString("D4", System.Globalization.CultureInfo.InvariantCulture);
        var expiresAt = time.GetUtcNow().Add(CodeLifetime);
        return (new IssuedEnrollmentCode(code, expiresAt), new EnrollmentCode
        {
            EmployeeId = employeeId,
            CodeHash = codeHasher.Hash(code),
            ExpiresAt = expiresAt
        });
    }
}

public sealed class EnrollmentCodeHasher
{
    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    public string Hash(string code) =>
        Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(code.Trim().ToUpperInvariant())));
}

public sealed record IssuedEnrollmentCode(string Code, DateTimeOffset ExpiresAt);

public sealed record EnrollmentResult(int EmployeeId, string BrokerUri, string QueueName);

public sealed class BrokerSettings
{
    public string Uri { get; set; } = string.Empty;
    public string QueueName { get; set; } = "farm-submissions";
}
