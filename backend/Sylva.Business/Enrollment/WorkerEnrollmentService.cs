using System.Security.Cryptography;
using Sylva.Business.Security;
using Sylva.Data.Repositories;

namespace Sylva.Business.Enrollment;

public sealed class WorkerEnrollmentService(
    IWorkerEnrollmentRepository repository,
    EnrollmentCodeHasher codeHasher,
    TimeProvider time)
{
    public WorkerEnrollmentResult? Enroll(string code, string publicKey, string signature)
    {
        if (code.Length != 4 || code.Any(c => c is < '0' or > '9') ||
            publicKey.Length > 256 || signature.Length > 128)
            return null;

        try
        {
            var bytes = Convert.FromBase64String(publicKey);
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(bytes, out var bytesRead);
            if (bytesRead != bytes.Length || key.ExportParameters(false).Curve.Oid.Value != "1.2.840.10045.3.1.7")
                return null;
            var canonicalKey = key.ExportSubjectPublicKeyInfo();
            var encodedKey = Convert.ToBase64String(canonicalKey);
            if (!DeviceSignatures.Verify(encodedKey, $"sylvalens-enrollment-v1:{code}", signature))
                return null;
            var fingerprint = Convert.ToHexString(SHA256.HashData(canonicalKey));
            return repository.TryEnroll(codeHasher.Hash(code), encodedKey, fingerprint, time.GetUtcNow());
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return null;
        }
    }

    public IReadOnlyList<string> ListBlocked() => repository.ListBlocked();
    public bool Unblock(string fingerprint) => repository.Unblock(fingerprint);
}
