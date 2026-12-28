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

function Get-SmtpCredentials {
    param([string]$ProjectPath)

    [xml]$projectXml = Get-Content -LiteralPath $ProjectPath -Raw
    $secretsId = [string]$projectXml.Project.PropertyGroup.UserSecretsId
    if ([string]::IsNullOrWhiteSpace($secretsId) -or [string]::IsNullOrWhiteSpace($env:APPDATA)) {
        throw 'The project user-secrets ID or the current user profile is unavailable.'
    }

    $secretsPath = Join-Path $env:APPDATA "Microsoft\UserSecrets\$secretsId\secrets.json"
    if (-not (Test-Path -LiteralPath $secretsPath -PathType Leaf)) {
        throw "User secrets not found for the current account: $secretsPath"
    }
    $secrets = Get-Content -LiteralPath $secretsPath -Raw | ConvertFrom-Json
    $username = $secrets.'Smtp:Username'
    $password = $secrets.'Smtp:Password'
    if ($null -ne $secrets.Smtp) {
        if ($null -eq $username) { $username = $secrets.Smtp.Username }
        if ($null -eq $password) { $password = $secrets.Smtp.Password }
    }
    if ([string]::IsNullOrWhiteSpace($username) -or [string]::IsNullOrWhiteSpace($password)) {
        throw 'The current account must have nonempty Smtp:Username and Smtp:Password user secrets.'
    }
    return @{ Username = $username; Password = $password }
}

function Set-DeployedSmtpCredentials {
    param([string]$Path, [hashtable]$Credentials, [Security.Principal.SecurityIdentifier]$ServiceSid)

    $settings = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    if ($null -eq $settings.Smtp) {
        $settings | Add-Member -MemberType NoteProperty -Name Smtp -Value ([pscustomobject]@{})
    }
    $settings.Smtp | Add-Member -MemberType NoteProperty -Name Username -Value $Credentials.Username -Force
    $settings.Smtp | Add-Member -MemberType NoteProperty -Name Password -Value $Credentials.Password -Force

    $acl = Get-Acl -LiteralPath $Path
    $acl.SetAccessRuleProtection($true, $false)
    foreach ($rule in @($acl.Access)) {
        [void]$acl.RemoveAccessRuleSpecific($rule)
    }
    $systemSid = [Security.Principal.SecurityIdentifier]::new([Security.Principal.WellKnownSidType]::LocalSystemSid, $null)
    $adminsSid = [Security.Principal.SecurityIdentifier]::new([Security.Principal.WellKnownSidType]::BuiltinAdministratorsSid, $null)
    foreach ($sid in @($systemSid, $adminsSid)) {
        $rule = [Security.AccessControl.FileSystemAccessRule]::new($sid, 'FullControl', 'Allow')
        $acl.AddAccessRule($rule)
    }
    $serviceRule = [Security.AccessControl.FileSystemAccessRule]::new($ServiceSid, 'Read', 'Allow')
    $acl.AddAccessRule($serviceRule)
    Set-Acl -LiteralPath $Path -AclObject $acl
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
$credentials = Get-SmtpCredentials -ProjectPath $project
$serviceAccount = $service.StartName
if ($serviceAccount -eq 'LocalSystem') {
    $serviceSid = [Security.Principal.SecurityIdentifier]::new([Security.Principal.WellKnownSidType]::LocalSystemSid, $null)
}
else {
    if ($serviceAccount.StartsWith('.\')) {
        $serviceAccount = "$env:COMPUTERNAME\$($serviceAccount.Substring(2))"
    }
    $serviceSid = ([Security.Principal.NTAccount]::new($serviceAccount)).Translate([Security.Principal.SecurityIdentifier])
}

Write-Host 'Building the backoffice...'
$previousApiBase = $env:REACT_APP_API_BASE_URL
Push-Location $backoffice
try {
    $env:REACT_APP_API_BASE_URL = '/api'
    & npm.cmd run build
    if ($LASTEXITCODE -ne 0) { throw 'Backoffice build failed.' }
}
finally {
    $env:REACT_APP_API_BASE_URL = $previousApiBase
    Pop-Location
}

try {
    Write-Host "Stopping $serviceName..."
    Stop-Service -Name $serviceName
    (Get-Service -Name $serviceName).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
    $serviceStopped = $true

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Write-Host "Backing up the release to $backup..."
    [System.IO.Compression.ZipFile]::CreateFromDirectory($release, $backup)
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

    Write-Host 'Provisioning SMTP credentials in the deployed settings...'
    Set-DeployedSmtpCredentials -Path $settingsPath -Credentials $credentials -ServiceSid $serviceSid

    Write-Host 'Updating the backoffice...'
    if (Test-Path -LiteralPath $webRoot) {
        Remove-Item -LiteralPath 'C:\Publish\SylvaOps\releases\demo-001\wwwroot' -Recurse -Force
    }
    New-Item -ItemType Directory -Path $webRoot | Out-Null
    Copy-Item -Path (Join-Path $backoffice 'build\*') -Destination $webRoot -Recurse -Force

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
