using System.Security.Cryptography;
using System.Text;

namespace Sylva.Business.Enrollment;

public sealed class EnrollmentCodeHasher
{
    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    public string Hash(string code) =>
        Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(code.Trim().ToUpperInvariant())));
}
