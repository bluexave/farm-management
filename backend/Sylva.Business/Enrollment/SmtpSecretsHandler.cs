using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Sylva.Business.Enrollment;

public sealed record SmtpCredentials(string Username, string Password);

public interface ISmtpSecretsHandler
{
    SmtpCredentials Load();
}

public sealed class SmtpSecretsHandler(IConfiguration configuration) : ISmtpSecretsHandler
{
    public SmtpCredentials Load()
    {
        var configuredPath = configuration["Smtp:CredentialsFile"];
        if (string.IsNullOrWhiteSpace(configuredPath))
            throw new InvalidOperationException("SMTP credentials file is not configured.");

        var path = Path.GetFullPath(configuredPath, AppContext.BaseDirectory);
        byte[] encrypted;
        try
        {
            encrypted = File.ReadAllBytes(path);
        }
        catch (FileNotFoundException)
        {
            throw new InvalidOperationException("SMTP credentials missing.");
        }
        catch (DirectoryNotFoundException)
        {
            throw new InvalidOperationException("SMTP credentials missing.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("SMTP credentials file could not be read.");
        }

        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("SMTP credentials require Windows DPAPI.");

        try
        {
            var access = new FileInfo(path).GetAccessControl(AccessControlSections.Access);
            using var identity = WindowsIdentity.GetCurrent();
            var currentUser = identity.User;
            if (currentUser is null || !access.AreAccessRulesProtected)
                throw new InvalidOperationException("SMTP credentials file access must be restricted to the service account.");

            var serviceCanRead = false;
            foreach (FileSystemAccessRule rule in access.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                if (rule.AccessControlType != AccessControlType.Allow)
                    continue;
                if (!currentUser.Equals(rule.IdentityReference))
                    throw new InvalidOperationException("SMTP credentials file access must be restricted to the service account.");
                serviceCanRead |= (rule.FileSystemRights & FileSystemRights.ReadData) != 0;
            }
            if (!serviceCanRead)
                throw new InvalidOperationException("SMTP credentials file access must be restricted to the service account.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("SMTP credentials file permissions could not be read.");
        }

        byte[] plaintext;
        try
        {
            plaintext = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException)
        {
            throw new InvalidOperationException("SMTP credentials could not be decrypted for this service account.");
        }

        try
        {
            var credentials = JsonSerializer.Deserialize<SmtpCredentials>(plaintext);
            if (credentials is null || string.IsNullOrWhiteSpace(credentials.Username) ||
                string.IsNullOrWhiteSpace(credentials.Password))
                throw new InvalidOperationException("SMTP credentials file contains invalid credentials.");

            return credentials;
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("SMTP credentials file contains invalid credentials.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
