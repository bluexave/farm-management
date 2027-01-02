using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.Versioning;

namespace Sylva.Tests.Email;

[SupportedOSPlatform("windows")]
internal sealed class TempSmtpCredentialsFile : IDisposable
{
    public string Path { get; }
    private readonly SecurityIdentifier _user;

    public TempSmtpCredentialsFile(byte[] contents)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException();

        _user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("No Windows identity.");
        Path = System.IO.Path.GetTempFileName();
        File.WriteAllBytes(Path, contents);
        SetAccess(FileSystemRights.Read);
    }

    public void Dispose()
    {
        SetAccess(FileSystemRights.FullControl);
        File.Delete(Path);
    }

    private void SetAccess(FileSystemRights rights)
    {
        var access = new FileSecurity();
        access.SetAccessRuleProtection(true, false);
        access.AddAccessRule(new FileSystemAccessRule(_user, rights, AccessControlType.Allow));
        new FileInfo(Path).SetAccessControl(access);
    }
}
