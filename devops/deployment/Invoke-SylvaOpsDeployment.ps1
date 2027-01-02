param(
    [string]$ReleasePath = 'C:\Publish\SylvaOps\releases\demo-001',
    [string]$CredentialsFile = 'C:\Publish\SylvaOps\secrets\smtp.dpapi.bin',
    [string]$ServiceName = 'SylvaOps',
    [string]$BaseUrl = 'http://127.0.0.1:5266'
)

$ErrorActionPreference = 'Stop'
$deploymentId = '{0}-{1}' -f (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssfffZ'), [guid]::NewGuid().ToString('N')
$logDirectory = Join-Path $PSScriptRoot 'logs'
$artifact = Join-Path (Join-Path $PSScriptRoot 'artifacts') $deploymentId
$backup = Join-Path (Split-Path -Parent ([IO.Path]::GetFullPath($ReleasePath))) "sylvaops-backup-$deploymentId.zip"
New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null
$logPath = Join-Path $logDirectory "$deploymentId.txt"
$log = [IO.StreamWriter]::new([IO.FileStream]::new($logPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read))
$log.AutoFlush = $true

function Write-DeploymentLog {
    param([string]$Message)
    $line = '{0} {1}' -f [DateTimeOffset]::UtcNow.ToString('o'), $Message
    $log.WriteLine($line)
    Write-Host $line
}

$stage = 'initialization'
try {
    Write-DeploymentLog "Deployment $deploymentId started."
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    if (-not ([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Run this script from an Administrator PowerShell window.'
    }
    $stage = 'build'
    Write-DeploymentLog 'Build started.'
    & (Join-Path $PSScriptRoot 'Build-SylvaOps.ps1') -OutputPath $artifact
    Write-DeploymentLog 'Build succeeded.'
    $stage = 'deploy'
    Write-DeploymentLog "Deploy started. Backup path: $backup"
    & (Join-Path $PSScriptRoot 'Deploy-SylvaOps.ps1') -ArtifactPath $artifact `
        -ReleasePath $ReleasePath -CredentialsFile $CredentialsFile -BackupPath $backup -ServiceName $ServiceName
    Write-DeploymentLog 'Deploy succeeded.'
    $stage = 'verify'
    Write-DeploymentLog 'Verification started.'
    & (Join-Path $PSScriptRoot 'Verify-SylvaOps.ps1') -ServiceName $ServiceName -BaseUrl $BaseUrl
    Write-DeploymentLog 'Verification succeeded.'
    Write-DeploymentLog 'Deployment succeeded.'
}
catch {
    Write-DeploymentLog "Deployment failed during $stage. Error type: $($_.Exception.GetType().FullName). See console for details."
    if ($stage -eq 'deploy' -or $stage -eq 'verify') {
        Write-DeploymentLog "Check service status. If the backup was completed, restore it manually: $backup"
    }
    throw
}
finally {
    $log.Dispose()
}
