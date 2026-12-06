using System.Security.Cryptography;
using System.Text;
using Farm.Business.Security;
using Farm.Data.Models;
using Farm.Data.Repositories;
using Microsoft.Extensions.Options;

namespace Farm.Business.Enrollment;

public sealed class EnrollmentService(
    IEmployeeRepository employees,
    IEnrollmentRepository enrollments,
    IDeviceKeyRepository deviceKeys,
    IUnitOfWork unitOfWork,
    TimeProvider time,
    IOptions<BrokerSettings> broker)
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);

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
            CodeHash = HashCode(code),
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
        var enrollment = await enrollments.FindActiveByHashAsync(HashCode(code), now, ct);
        if (enrollment is null || !await enrollments.TryMarkUsedAsync(enrollment.Id, now, ct))
        {
            return null;
        }

        deviceKeys.Add(new DeviceKey
        {
            EmployeeId = enrollment.EmployeeId,
            PublicKey = publicKey,
            RegisteredAt = now
        });
        await unitOfWork.SaveChangesAsync(ct);

        return new EnrollmentResult(enrollment.EmployeeId, broker.Value.Uri, broker.Value.QueueName);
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

    private static string HashCode(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim().ToUpperInvariant())));
}

public sealed record IssuedEnrollmentCode(string Code, DateTimeOffset ExpiresAt);

public sealed record EnrollmentResult(int EmployeeId, string BrokerUri, string QueueName);

public sealed class BrokerSettings
{
    public string Uri { get; set; } = string.Empty;
    public string QueueName { get; set; } = "farm-submissions";
}
