using System.Security.Cryptography;
using System.Text;

namespace Sylva.Business.Security;

public static class DeviceSignatures
{
    public static bool IsValidPublicKey(string publicKey)
    {
        try
        {
            using var ecdsa = ImportPublicKey(publicKey);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    public static bool Verify(string publicKey, string payload, string signature)
    {
        try
        {
            using var ecdsa = ImportPublicKey(publicKey);
            return ecdsa.VerifyData(
                Encoding.UTF8.GetBytes(payload),
                Convert.FromBase64String(signature),
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    private static ECDsa ImportPublicKey(string publicKey)
    {
        var ecdsa = ECDsa.Create();
        try
        {
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return ecdsa;
        }
        catch
        {
            ecdsa.Dispose();
            throw;
        }
    }
}
