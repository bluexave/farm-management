$ErrorActionPreference = 'Stop'

$release = 'C:\Publish\SylvaOps\releases\demo-001'
$webRoot = 'C:\Publish\SylvaOps\releases\demo-001\wwwroot'
$serviceName = 'SylvaOps'
$repositoryRoot = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($repositoryRoot)) {
    $repositoryRoot = (Get-Location).Path
}
$project = Join-Path $repositoryRoot 'backend\Sylva.Api\Sylva.Api.csproj'
$backoffice = Join-Path $repositoryRoot 'frontend\backoffice'
$settingsPath = Join-Path $release 'appsettings.json'
$backup = Join-Path (Split-Path -Parent $release) ("demo-001-backup-{0}-{1}.zip" -f (Get-Date -Format 'yyyyMMdd-HHmmss'), ([guid]::NewGuid().ToString('N')))
$backupComplete = $false
$serviceStopped = $false

function Remove-LegacySmtpCredentials {
    param([string]$Path)

    $settings = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    foreach ($name in @('Smtp:Username', 'Smtp:Password')) {
        $settings.PSObject.Properties.Remove($name)
    }
    if ($null -ne $settings.Smtp) {
        $settings.Smtp.PSObject.Properties.Remove('Username')
        $settings.Smtp.PSObject.Properties.Remove('Password')
    }
    $json = $settings | ConvertTo-Json -Depth 100
    [IO.File]::WriteAllText($Path, $json, [Text.UTF8Encoding]::new($false))
}

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = [Security.Principal.WindowsPrincipal]::new($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this script from an Administrator PowerShell window.'
}

if (-not (Test-Path -LiteralPath $release -PathType Container)) {
    throw "Release folder not found: $release"
}
if (-not (Test-Path -LiteralPath $project -PathType Leaf)) {
    throw "API project not found: $project. Run the script file or change to the repository root before running its contents."
}
Get-Command npm.cmd, dotnet -ErrorAction Stop | Out-Null
$service = Get-CimInstance -ClassName Win32_Service -Filter "Name='$serviceName'"
if ($null -eq $service) {
    throw "Windows service not found: $serviceName"
}
$executable = Join-Path $release 'Sylva.Api.exe'
$servicePathPattern = '^\s*"?{0}"?(?:\s|$)' -f [regex]::Escape($executable)
if ($service.PathName -notmatch $servicePathPattern) {
    throw "Service $serviceName does not run $executable. No changes were made."
}
if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf)) {
    throw "Deployed settings file not found: $settingsPath"
}
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$configuredCredentialsFile = if ($null -ne $settings.Smtp -and -not [string]::IsNullOrWhiteSpace($settings.Smtp.CredentialsFile)) {
    $settings.Smtp.CredentialsFile
}
else {
    'smtp.dpapi.bin'
}
if (-not [IO.Path]::IsPathRooted($configuredCredentialsFile)) {
    $configuredCredentialsFile = Join-Path $release $configuredCredentialsFile
}
$configuredCredentialsFile = [IO.Path]::GetFullPath($configuredCredentialsFile)

Write-Host 'Building the backoffice...'
$previousApiBase = $env:VITE_API_BASE_URL
Push-Location $backoffice
try {
    $env:VITE_API_BASE_URL = '/api'
    & npm.cmd run build
    if ($LASTEXITCODE -ne 0) { throw 'Backoffice build failed.' }
}
finally {
    $env:VITE_API_BASE_URL = $previousApiBase
    Pop-Location
}

try {
    Write-Host "Stopping $serviceName..."
    Stop-Service -Name $serviceName
    (Get-Service -Name $serviceName).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
    $serviceStopped = $true

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Write-Host "Backing up the release to $backup..."
    $backupAcl = [Security.AccessControl.FileSecurity]::new()
    $backupAcl.SetAccessRuleProtection($true, $false)
    $backupAcl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($identity.User, 'FullControl', 'Allow'))
    $backupStream = [IO.FileStream]::new(
        $backup, [IO.FileMode]::CreateNew, [Security.AccessControl.FileSystemRights]::Write,
        [IO.FileShare]::None, 4096, [IO.FileOptions]::None, $backupAcl)
    try {
        $backupArchive = [System.IO.Compression.ZipArchive]::new($backupStream, [System.IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            $releasePrefix = $release.TrimEnd('\') + '\'
            foreach ($file in Get-ChildItem -LiteralPath $release -File -Recurse -Force) {
                if ($file.FullName.EndsWith('.dpapi.bin', [StringComparison]::OrdinalIgnoreCase) -or
                    [string]::Equals($file.FullName, $configuredCredentialsFile, [StringComparison]::OrdinalIgnoreCase)) {
                    continue
                }
                $entryName = $file.FullName.Substring($releasePrefix.Length).Replace('\', '/')
                [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($backupArchive, $file.FullName, $entryName)
            }
        }
        finally {
            $backupArchive.Dispose()
        }
    }
    finally {
        $backupStream.Dispose()
    }
    $backupComplete = $true

    $archive = [System.IO.Compression.ZipFile]::OpenRead($backup)
    try {
        try {
            Write-Host 'Publishing the API...'
            & dotnet publish $project -c Release -r win-x64 --self-contained true -o $release
            if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }
        }
        finally {
            foreach ($entry in $archive.Entries) {
                if ($entry.FullName -match '^appsettings(?:\.[^/\\]+)?\.json$') {
                    $target = Join-Path $release $entry.FullName
                    [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
                }
            }
        }
    }
    finally {
        $archive.Dispose()
    }

    Write-Host 'Removing legacy SMTP credentials from deployed settings...'
    foreach ($settingsFile in @(Get-ChildItem -LiteralPath $release -File | Where-Object { $_.Name -match '^appsettings(?:\.[^\\/]+)?\.json$' })) {
        Remove-LegacySmtpCredentials -Path $settingsFile.FullName
    }
    $settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    if ($null -eq $settings.Smtp) {
        $settings | Add-Member -MemberType NoteProperty -Name Smtp -Value ([pscustomobject]@{})
    }
    if ([string]::IsNullOrWhiteSpace($settings.Smtp.CredentialsFile)) {
        $settings.Smtp | Add-Member -MemberType NoteProperty -Name CredentialsFile -Value 'smtp.dpapi.bin' -Force
        $json = $settings | ConvertTo-Json -Depth 100
        [IO.File]::WriteAllText($settingsPath, $json, [Text.UTF8Encoding]::new($false))
    }
    $credentialsFile = $settings.Smtp.CredentialsFile
    if (-not [IO.Path]::IsPathRooted($credentialsFile)) {
        $credentialsFile = Join-Path $release $credentialsFile
    }
    if (-not (Test-Path -LiteralPath $credentialsFile -PathType Leaf)) {
        Write-Warning "SMTP credentials missing: $credentialsFile. The service will not start until the file is provisioned."
    }

    Write-Host 'Updating the backoffice...'
    if (Test-Path -LiteralPath $webRoot) {
        Remove-Item -LiteralPath 'C:\Publish\SylvaOps\releases\demo-001\wwwroot' -Recurse -Force
    }
    New-Item -ItemType Directory -Path $webRoot | Out-Null
    Copy-Item -Path (Join-Path $backoffice 'dist\*') -Destination $webRoot -Recurse -Force

    Start-Service -Name $serviceName
    (Get-Service -Name $serviceName).WaitForStatus('Running', [TimeSpan]::FromSeconds(30))
    Write-Host "Update complete. Backup: $backup"
}
catch {
    if ($backupComplete) {
        Write-Error "Update failed. The backup is at $backup. Check the service and restore the backup before restarting if the release is incomplete." -ErrorAction Continue
    }
    elseif ($serviceStopped) {
        Write-Error 'Backup failed before the release was changed. Check the stopped service and any incomplete ZIP before retrying.' -ErrorAction Continue
    }
    throw
}
