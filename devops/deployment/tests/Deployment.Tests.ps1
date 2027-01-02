$deploymentDirectory = Split-Path -Parent $PSScriptRoot

function New-TestScript {
    param([string]$Source, [string]$Destination)

    $text = Get-Content -LiteralPath $Source -Raw
    $pattern = 'if \(-not (?:\$principal|\(\[Security\.Principal\.WindowsPrincipal\]::new\(\$identity\)\))\.IsInRole\(\[Security\.Principal\.WindowsBuiltInRole\]::Administrator\)\)'
    if ([regex]::Matches($text, $pattern).Count -ne 1) {
        throw 'Could not isolate the administrator check in the test copy.'
    }
    # Service commands are mocked; only the temporary test copy bypasses elevation.
    $text = [regex]::Replace($text, $pattern, 'if ($false)')
    [IO.File]::WriteAllText($Destination, $text)
}

Describe 'In-place deployment' {
    BeforeEach {
        $root = Join-Path (Get-Item TestDrive:\).FullName ([guid]::NewGuid().ToString('N'))
        $release = Join-Path $root 'release'
        $artifact = Join-Path $root 'artifact'
        $secrets = Join-Path $root 'secrets'
        $backup = Join-Path $root 'backup.zip'
        $credentials = Join-Path $secrets 'smtp.dpapi.bin'
        New-Item -ItemType Directory -Force -Path $release, $artifact, $secrets,
            (Join-Path $release 'wwwroot'), (Join-Path $artifact 'wwwroot') | Out-Null
        [IO.File]::WriteAllText((Join-Path $release 'appsettings.json'),
            '{"Smtp":{"Host":"relay","Username":"old","Password":"old","CredentialsFile":"legacy-secret.bin"}}')
        [IO.File]::WriteAllText((Join-Path $release 'legacy-secret.bin'), 'encrypted')
        [IO.File]::WriteAllText((Join-Path $release 'wwwroot\old.html'), 'old')
        [IO.File]::WriteAllText((Join-Path $artifact 'Sylva.Api.exe'), 'binary')
        [IO.File]::WriteAllText((Join-Path $artifact 'appsettings.json'), '{}')
        [IO.File]::WriteAllText((Join-Path $artifact 'wwwroot\index.html'), 'new')
        [IO.File]::WriteAllText($credentials, 'encrypted')
        $deploy = Join-Path $root 'Deploy-Test.ps1'
        New-TestScript (Join-Path $deploymentDirectory 'Deploy-SylvaOps.ps1') $deploy
        $global:TestServiceExecutable = Join-Path $release 'Sylva.Api.exe'
        Mock Get-CimInstance { [pscustomobject]@{ PathName = "`"$global:TestServiceExecutable`" --environment Development" } }
        Mock Stop-Service {}
        Mock Start-Service {}
        Mock Get-Service {
            $service = [pscustomobject]@{ Status = 'Running' }
            $service | Add-Member -MemberType ScriptMethod -Name WaitForStatus -Value { param($status, $timeout) }
            $service
        }
    }

    It 'backs up the old release without secrets and preserves settings' {
        & $deploy -ArtifactPath $artifact -ReleasePath $release -CredentialsFile $credentials `
            -BackupPath $backup -ServiceName 'TestService'

        $settings = Get-Content -LiteralPath (Join-Path $release 'appsettings.json') -Raw | ConvertFrom-Json
        $settings.Smtp.Host | Should Be 'relay'
        $settings.Smtp.CredentialsFile | Should Be $credentials
        $settings.Smtp.Username | Should BeNullOrEmpty
        $settings.Smtp.Password | Should BeNullOrEmpty
        Test-Path -LiteralPath (Join-Path $release 'wwwroot\old.html') | Should Be $false
        Test-Path -LiteralPath (Join-Path $release 'wwwroot\index.html') | Should Be $true
        $zip = [IO.Compression.ZipFile]::OpenRead($backup)
        try {
            @($zip.Entries | Where-Object { $_.FullName -eq 'legacy-secret.bin' }).Count | Should Be 0
            @($zip.Entries | Where-Object { $_.FullName -eq 'wwwroot/old.html' }).Count | Should Be 1
        }
        finally {
            $zip.Dispose()
        }
        Assert-MockCalled Stop-Service -Times 1 -Exactly -Scope It
        Assert-MockCalled Start-Service -Times 1 -Exactly -Scope It
    }

    It 'does not stop the service when credentials are missing' {
        Remove-Item -LiteralPath $credentials
        { & $deploy -ArtifactPath $artifact -ReleasePath $release -CredentialsFile $credentials `
            -BackupPath $backup -ServiceName 'TestService' } | Should Throw
        Assert-MockCalled Stop-Service -Times 0 -Exactly -Scope It
    }

    It 'rejects a credentials path override before stopping the service' {
        [IO.File]::WriteAllText((Join-Path $release 'appsettings.Development.json'),
            '{"Smtp":{"CredentialsFile":"other.bin"}}')
        { & $deploy -ArtifactPath $artifact -ReleasePath $release -CredentialsFile $credentials `
            -BackupPath $backup -ServiceName 'TestService' } | Should Throw
        Assert-MockCalled Stop-Service -Times 0 -Exactly -Scope It
    }
}

Describe 'Deployment orchestration' {
    BeforeEach {
        $root = Join-Path (Get-Item TestDrive:\).FullName ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $root | Out-Null
        $orchestrator = Join-Path $root 'Invoke-Test.ps1'
        New-TestScript (Join-Path $deploymentDirectory 'Invoke-SylvaOpsDeployment.ps1') $orchestrator
        [IO.File]::WriteAllText((Join-Path $root 'Build-SylvaOps.ps1'), @'
param($OutputPath)
Add-Content -LiteralPath (Join-Path $PSScriptRoot 'steps.txt') -Value 'build'
'@)
        [IO.File]::WriteAllText((Join-Path $root 'Deploy-SylvaOps.ps1'), @'
param($ArtifactPath, $ReleasePath, $CredentialsFile, $BackupPath, $ServiceName)
Add-Content -LiteralPath (Join-Path $PSScriptRoot 'steps.txt') -Value 'deploy'
'@)
        [IO.File]::WriteAllText((Join-Path $root 'Verify-SylvaOps.ps1'), @'
param($ServiceName, $BaseUrl)
Add-Content -LiteralPath (Join-Path $PSScriptRoot 'steps.txt') -Value 'verify'
'@)
    }

    It 'runs all three steps in order and creates unique logs' {
        & $orchestrator -ReleasePath (Join-Path $root 'release')
        & $orchestrator -ReleasePath (Join-Path $root 'release')
        (Get-Content -LiteralPath (Join-Path $root 'steps.txt')) -join ',' | Should Be 'build,deploy,verify,build,deploy,verify'
        $logs = @(Get-ChildItem -LiteralPath (Join-Path $root 'logs') -File)
        $logs.Count | Should Be 2
        foreach ($log in $logs) {
            (Get-Content -LiteralPath $log.FullName -Raw) | Should Match 'Deployment succeeded'
        }
    }

    It 'stops after failure and logs the failed stage without the error text' {
        [IO.File]::WriteAllText((Join-Path $root 'Deploy-SylvaOps.ps1'), @'
param($ArtifactPath, $ReleasePath, $CredentialsFile, $BackupPath, $ServiceName)
Add-Content -LiteralPath (Join-Path $PSScriptRoot 'steps.txt') -Value 'deploy'
throw 'sensitive-test-value'
'@)
        { & $orchestrator -ReleasePath (Join-Path $root 'release') } | Should Throw
        (Get-Content -LiteralPath (Join-Path $root 'steps.txt')) -join ',' | Should Be 'build,deploy'
        $log = Get-ChildItem -LiteralPath (Join-Path $root 'logs') -File | Select-Object -First 1
        $contents = Get-Content -LiteralPath $log.FullName -Raw
        $contents | Should Match 'failed during deploy'
        $contents | Should Not Match 'sensitive-test-value'
    }

    It 'records verification failure instead of reporting deployment success' {
        [IO.File]::WriteAllText((Join-Path $root 'Verify-SylvaOps.ps1'), @'
param($ServiceName, $BaseUrl)
throw 'verification failed'
'@)
        { & $orchestrator -ReleasePath (Join-Path $root 'release') } | Should Throw
        $log = Get-ChildItem -LiteralPath (Join-Path $root 'logs') -File | Select-Object -First 1
        $contents = Get-Content -LiteralPath $log.FullName -Raw
        $contents | Should Match 'failed during verify'
        $contents | Should Not Match 'Deployment succeeded'
    }
}

Describe 'Deployment verification' {
    BeforeAll {
        if (-not ('SylvaTestHttpResponse' -as [type])) {
            Add-Type -TypeDefinition @'
using System.Net;
public sealed class SylvaTestHttpResponse : WebResponse
{
    public HttpStatusCode StatusCode { get; set; }
}
'@
        }
    }

    BeforeEach {
        $global:TestApiStatus = [System.Net.HttpStatusCode]::BadRequest
        Mock Get-Service { [pscustomobject]@{ Status = 'Running' } }
        Mock Invoke-WebRequest {
            if ([string]$Uri -like '*/api/auth/admin/login') {
                $response = [SylvaTestHttpResponse]::new()
                $response.StatusCode = $global:TestApiStatus
                throw [System.Net.WebException]::new('HTTP error', $null, [System.Net.WebExceptionStatus]::ProtocolError, $response)
            }
            [pscustomobject]@{ StatusCode = 200; Headers = @{ 'Content-Type' = 'text/html; charset=utf-8' } }
        }
    }

    It 'accepts the website and API validation responses' {
        & (Join-Path $deploymentDirectory 'Verify-SylvaOps.ps1') -ServiceName 'TestService' -BaseUrl 'http://127.0.0.1:5266'
        Assert-MockCalled Invoke-WebRequest -Times 2 -Exactly -Scope It
    }

    It 'rejects an unexpected API response' {
        $global:TestApiStatus = [System.Net.HttpStatusCode]::Unauthorized
        { & (Join-Path $deploymentDirectory 'Verify-SylvaOps.ps1') -ServiceName 'TestService' -BaseUrl 'http://127.0.0.1:5266' } | Should Throw
    }
}

Describe 'One-time SMTP provisioning' {
    It 'creates a protected file and refuses to overwrite it' {
        $root = (Get-Item TestDrive:\).FullName
        $path = Join-Path $root 'smtp.dpapi.bin'
        $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
        Mock Get-Credential {
            [pscredential]::new('test@example.com', (ConvertTo-SecureString 'test-password' -AsPlainText -Force))
        }
        try {
            $script = Join-Path (Split-Path -Parent $deploymentDirectory) 'provisioning\New-SmtpCredentialsFile.ps1'
            & $script -Path $path
            $acl = Get-Acl -LiteralPath $path
            $rules = @($acl.Access)
            $acl.AreAccessRulesProtected | Should Be $true
            $rules.Count | Should Be 1
            $rules[0].IdentityReference.Translate([Security.Principal.SecurityIdentifier]).Value | Should Be $identity.User.Value
            ($rules[0].FileSystemRights -band [Security.AccessControl.FileSystemRights]::Write) | Should Be 0
            $plaintext = [Security.Cryptography.ProtectedData]::Unprotect(
                [IO.File]::ReadAllBytes($path), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
            $credentials = [Text.Encoding]::UTF8.GetString($plaintext) | ConvertFrom-Json
            $credentials.Username | Should Be 'test@example.com'
            $credentials.Password | Should Be 'test-password'
            { & $script -Path $path } | Should Throw
        }
        finally {
            if (Test-Path -LiteralPath $path) {
                $acl = [Security.AccessControl.FileSecurity]::new()
                $acl.SetAccessRuleProtection($true, $false)
                $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($identity.User, 'FullControl', 'Allow'))
                [IO.File]::SetAccessControl($path, $acl)
                Remove-Item -LiteralPath $path -Force
            }
        }
    }
}
