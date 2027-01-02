param(
    [Parameter(Mandatory = $true)]
    [string]$ArtifactPath,
    [Parameter(Mandatory = $true)]
    [string]$ReleasePath,
    [Parameter(Mandatory = $true)]
    [string]$CredentialsFile,
    [Parameter(Mandatory = $true)]
    [string]$BackupPath,
    [Parameter(Mandatory = $true)]
    [string]$ServiceName
)

$ErrorActionPreference = 'Stop'
$artifact = [IO.Path]::GetFullPath($ArtifactPath).TrimEnd('\')
$release = [IO.Path]::GetFullPath($ReleasePath).TrimEnd('\')
$credentials = [IO.Path]::GetFullPath($CredentialsFile)
$backup = [IO.Path]::GetFullPath($BackupPath)
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this script from an Administrator PowerShell window.'
}
if ($release -eq [IO.Path]::GetPathRoot($release).TrimEnd('\') -or
    -not (Test-Path -LiteralPath $release -PathType Container)) {
    throw "A non-root, existing release folder is required: $release"
}
if ((Get-Item -LiteralPath $release -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw 'The release folder cannot be a reparse point.'
}
$releasePrefix = $release + '\'
if ($artifact.StartsWith($releasePrefix, [StringComparison]::OrdinalIgnoreCase) -or
    $release.StartsWith($artifact + '\', [StringComparison]::OrdinalIgnoreCase) -or
    [string]::Equals($artifact, $release, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The build artifact and release folders must be separate.'
}
if ($credentials.StartsWith($releasePrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Provision the credentials file outside the release folder.'
}
if ($backup.StartsWith($releasePrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The backup must be outside the release folder.'
}
foreach ($required in @('Sylva.Api.exe', 'appsettings.json', 'wwwroot\index.html')) {
    if (-not (Test-Path -LiteralPath (Join-Path $artifact $required) -PathType Leaf)) {
        throw "Build artifact is missing $required."
    }
}
$credentialsDirectory = Split-Path -Parent $credentials
$credentialsName = Split-Path -Leaf $credentials
$credentialsEntry = if (Test-Path -LiteralPath $credentialsDirectory -PathType Container) {
    @(Get-ChildItem -LiteralPath $credentialsDirectory -File -Force |
        Where-Object { [string]::Equals($_.Name, $credentialsName, [StringComparison]::OrdinalIgnoreCase) })
}
else {
    @()
}
if ($credentialsEntry.Count -eq 0) {
    Write-Warning "SMTP credentials missing: $credentials."
    throw 'Provision SMTP credentials before deploying; the service will not start without them.'
}
if (Test-Path -LiteralPath $backup) {
    throw "Backup already exists: $backup"
}
$settingsPath = Join-Path $release 'appsettings.json'
if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf)) {
    throw "Deployed settings file not found: $settingsPath"
}
$baseSettings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$previousCredentials = $baseSettings.'Smtp:CredentialsFile'
if ([string]::IsNullOrWhiteSpace($previousCredentials) -and $null -ne $baseSettings.Smtp) {
    $previousCredentials = $baseSettings.Smtp.CredentialsFile
}
if ([string]::IsNullOrWhiteSpace($previousCredentials)) {
    $previousCredentials = 'smtp.dpapi.bin'
}
if (-not [IO.Path]::IsPathRooted($previousCredentials)) {
    $previousCredentials = Join-Path $release $previousCredentials
}
$previousCredentials = [IO.Path]::GetFullPath($previousCredentials)
$service = Get-CimInstance -ClassName Win32_Service -Filter "Name='$ServiceName'"
if ($null -eq $service) {
    throw "Windows service not found: $ServiceName"
}
$executable = Join-Path $release 'Sylva.Api.exe'
$servicePathPattern = '^\s*"?{0}"?(?:\s|$)' -f [regex]::Escape($executable)
if ($service.PathName -notmatch $servicePathPattern) {
    throw "Service $ServiceName does not run $executable. No changes were made."
}
if ($service.PathName -match '(?i)Smtp(?::|__)CredentialsFile') {
    throw 'Remove the SMTP credentials path override from the service command line.'
}
foreach ($file in Get-ChildItem -LiteralPath $release -File | Where-Object { $_.Name -match '^appsettings(?:\.[^\\/]+)?\.json$' }) {
    $settings = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    if ($file.Name -ne 'appsettings.json' -and
        ($null -ne $settings.'Smtp:CredentialsFile' -or
        ($null -ne $settings.Smtp -and $null -ne $settings.Smtp.CredentialsFile))) {
        throw "Remove the SMTP credentials path override from $($file.Name)."
    }
}
$webRoot = Join-Path $release 'wwwroot'
if ((Test-Path -LiteralPath $webRoot) -and
    ((Get-Item -LiteralPath $webRoot -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'The website directory cannot be a reparse point.'
}
foreach ($item in Get-ChildItem -LiteralPath $release -Recurse -Force) {
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "The release contains a reparse point: $($item.FullName)"
    }
}

Write-Host "Stopping $ServiceName..."
Stop-Service -Name $ServiceName
(Get-Service -Name $ServiceName).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$backupAcl = [Security.AccessControl.FileSecurity]::new()
$backupAcl.SetAccessRuleProtection($true, $false)
$backupAcl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($identity.User, 'FullControl', 'Allow'))
$backupStream = [IO.FileStream]::new(
    $backup, [IO.FileMode]::CreateNew, [Security.AccessControl.FileSystemRights]::Write,
    [IO.FileShare]::None, 4096, [IO.FileOptions]::None, $backupAcl)
try {
    $archive = [IO.Compression.ZipArchive]::new($backupStream, [IO.Compression.ZipArchiveMode]::Create, $true)
    try {
        foreach ($file in Get-ChildItem -LiteralPath $release -Recurse -File -Force) {
            if ($file.FullName.EndsWith('.dpapi.bin', [StringComparison]::OrdinalIgnoreCase) -or
                [string]::Equals($file.FullName, $previousCredentials, [StringComparison]::OrdinalIgnoreCase)) {
                continue
            }
            $entry = $file.FullName.Substring($releasePrefix.Length).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry)
        }
    }
    finally {
        $archive.Dispose()
    }
}
finally {
    $backupStream.Dispose()
}
Write-Host "Backup created: $backup"

if (Test-Path -LiteralPath $webRoot) {
    Remove-Item -LiteralPath $webRoot -Recurse -Force
}
foreach ($file in Get-ChildItem -LiteralPath $artifact -Recurse -File -Force) {
    $relative = $file.FullName.Substring($artifact.Length + 1)
    $target = Join-Path $release $relative
    if ($relative -match '^appsettings(?:\.[^\\/]+)?\.json$' -and (Test-Path -LiteralPath $target -PathType Leaf)) {
        continue
    }
    $directory = Split-Path -Parent $target
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $target -Force
}

foreach ($file in Get-ChildItem -LiteralPath $release -File | Where-Object { $_.Name -match '^appsettings(?:\.[^\\/]+)?\.json$' }) {
    $settings = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    foreach ($name in @('Smtp:Username', 'Smtp:Password', 'Smtp:CredentialsFile')) {
        $settings.PSObject.Properties.Remove($name)
    }
    if ($null -ne $settings.Smtp) {
        $settings.Smtp.PSObject.Properties.Remove('Username')
        $settings.Smtp.PSObject.Properties.Remove('Password')
    }
    if ($file.Name -eq 'appsettings.json') {
        if ($null -eq $settings.Smtp) {
            $settings | Add-Member -MemberType NoteProperty -Name Smtp -Value ([pscustomobject]@{})
        }
        $settings.Smtp | Add-Member -MemberType NoteProperty -Name CredentialsFile -Value $credentials -Force
    }
    [IO.File]::WriteAllText($file.FullName, ($settings | ConvertTo-Json -Depth 100), [Text.UTF8Encoding]::new($false))
}

Start-Service -Name $ServiceName
(Get-Service -Name $ServiceName).WaitForStatus('Running', [TimeSpan]::FromSeconds(30))
Write-Host "Deployment completed. Backup: $backup"
