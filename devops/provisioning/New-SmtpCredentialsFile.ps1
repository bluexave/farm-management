param(
    [Parameter(Mandatory = $true)]
    [string]$Path
)

$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion.Major -ne 5) {
    throw 'Run this script with Windows PowerShell 5.1 under the service account.'
}

$path = [IO.Path]::GetFullPath($Path)
if (Test-Path -LiteralPath $path) {
    throw "File already exists: $path"
}

$credential = Get-Credential -Message 'Enter the SMTP username and app password'
if ($null -eq $credential -or [string]::IsNullOrWhiteSpace($credential.UserName)) {
    throw 'SMTP credentials are required.'
}
$password = $credential.GetNetworkCredential().Password
if ([string]::IsNullOrWhiteSpace($password)) {
    throw 'SMTP credentials are required.'
}

$json = @{ Username = $credential.UserName; Password = $password } | ConvertTo-Json -Compress
$plaintext = [Text.Encoding]::UTF8.GetBytes($json)
try {
    Add-Type -AssemblyName System.Security
    $encrypted = [Security.Cryptography.ProtectedData]::Protect(
        $plaintext, $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
}
finally {
    [Array]::Clear($plaintext, 0, $plaintext.Length)
    $password = $null
    $json = $null
}

$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
$acl = [Security.AccessControl.FileSecurity]::new()
$acl.SetOwner($sid)
$acl.SetAccessRuleProtection($true, $false)
$acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid, 'Read', 'Allow'))
$created = $false
try {
    $file = [IO.FileStream]::new(
        $path, [IO.FileMode]::CreateNew, [Security.AccessControl.FileSystemRights]::Write,
        [IO.FileShare]::None, 4096, [IO.FileOptions]::None, $acl)
    $created = $true
    try {
        $file.Write($encrypted, 0, $encrypted.Length)
    }
    finally {
        $file.Dispose()
    }
}
catch {
    if ($created) {
        $cleanupAcl = [Security.AccessControl.FileSecurity]::new()
        $cleanupAcl.SetAccessRuleProtection($true, $false)
        $cleanupAcl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid, 'FullControl', 'Allow'))
        [IO.File]::SetAccessControl($path, $cleanupAcl)
        Remove-Item -LiteralPath $path -Force
    }
    throw
}

Write-Host "Encrypted SMTP credentials created at $path for $($sid.Value)."
