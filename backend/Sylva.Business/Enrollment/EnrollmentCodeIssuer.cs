using System.Security.Cryptography;
using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Business.Enrollment;

public sealed class EnrollmentCodeIssuer(
    IEmployeeRepository employees,
    IEnrollmentRepository enrollments,
    IUnitOfWork unitOfWork,
    TimeProvider time,
    EnrollmentCodeHasher codeHasher)
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromDays(7);

    public async Task<IssuedEnrollmentCode?> IssueCodeAsync(int employeeId, CancellationToken ct)
    {
        if (!await employees.ExistsAsync(employeeId, ct))
            return null;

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
