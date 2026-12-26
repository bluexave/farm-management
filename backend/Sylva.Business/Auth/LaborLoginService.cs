using System.Security.Cryptography;
using Sylva.Business.Security;
using Sylva.Business.Sessions;
using Sylva.Data.Models;
using Sylva.Data.Repositories;

namespace Sylva.Business.Auth;

public sealed class LaborLoginService(
    IDeviceKeyRepository deviceKeys,
    IEmployeeRepository employees,
    IAuthChallengeRepository challenges,
    IUnitOfWork unitOfWork,
    SessionService sessions,
    TimeProvider time)
{
    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(2);

    public async Task<LaborChallenge?> IssueChallengeAsync(int deviceKeyId, CancellationToken ct)
    {
        var key = await deviceKeys.FindActiveByIdAsync(deviceKeyId, ct);
        if (key is null)
        {
            return null;
        }
        var employee = await employees.FindWithAccountAsync(key.EmployeeId, ct);
        if (employee?.Role != RoleType.Labor || employee.Status != EmployeeStatus.Ready)
            return null;

        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var expiresAt = time.GetUtcNow().Add(ChallengeLifetime);
        var challenge = new AuthChallenge
        {
            DeviceKeyId = deviceKeyId,
            Nonce = nonce,
            ExpiresAt = expiresAt
        };
        challenges.Add(challenge);
        await unitOfWork.SaveChangesAsync(ct);
        return new LaborChallenge(challenge.Id, nonce);
    }

    public async Task<Session?> VerifyAsync(Guid challengeId, string signature, CancellationToken ct)
    {
        var challenge = await challenges.FindAsync(challengeId, ct);
        var now = time.GetUtcNow();
        if (challenge is null || challenge.UsedAt is not null || now >= challenge.ExpiresAt)
        {
            return null;
        }

        if (!await challenges.TryMarkUsedAsync(challengeId, now, ct))
        {
            return null;
        }

        var key = await deviceKeys.FindActiveByIdAsync(challenge.DeviceKeyId, ct);
        if (key is null || !DeviceSignatures.Verify(key.PublicKey, challenge.Nonce, signature))
        {
            return null;
        }

        var employee = await employees.FindWithAccountAsync(key.EmployeeId, ct);
        if (employee is null || employee.Status != EmployeeStatus.Ready || employee.Role != RoleType.Labor)
        {
            return null;
        }

        return await sessions.CreateAsync(employee.Id, key.Id, ct);
    }
}

public sealed record LaborChallenge(Guid Id, string Nonce);
