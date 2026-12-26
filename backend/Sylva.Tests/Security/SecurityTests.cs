using System.Security.Cryptography;
using System.Text;
using Sylva.Business.Security;
using Xunit;

namespace Sylva.Tests.Security;

public sealed class SecurityTests
{
    [Fact]
    public void PasswordHash_VerifiesCorrectPasswordOnly()
    {
        var hash = PasswordHashing.Hash("correct horse");

        Assert.True(PasswordHashing.Verify("correct horse", hash));
        Assert.False(PasswordHashing.Verify("wrong", hash));
    }

    [Fact]
    public void DeviceSignature_AcceptsValidSignatureAndRejectsTamperedPayload()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKey = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());
        var signature = Convert.ToBase64String(ecdsa.SignData(
            Encoding.UTF8.GetBytes("{\"pumpId\":\"p1\"}"),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation));

        Assert.True(DeviceSignatures.IsValidPublicKey(publicKey));
        Assert.True(DeviceSignatures.Verify(publicKey, "{\"pumpId\":\"p1\"}", signature));
        Assert.False(DeviceSignatures.Verify(publicKey, "{\"pumpId\":\"p2\"}", signature));
    }

    [Fact]
    public void DeviceSignature_RejectsInvalidPublicKey()
    {
        Assert.False(DeviceSignatures.IsValidPublicKey("not-a-key"));
    }
}
