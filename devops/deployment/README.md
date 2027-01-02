# SylvaOps deployment

These scripts update an **existing** Windows Service in place. Run them on the
Windows build/host machine using Windows PowerShell 5.1. Install the .NET 10 SDK
and Node.js first; run `npm ci` in `frontend\backoffice` if dependencies are
missing. Use a restricted test environment only.

## One-time provisioning

1. Create a dedicated service account (currently `sylvasvc`) with **Log on as a
   service** and read/execute access to the release. Create
   `C:\Publish\SylvaOps\secrets` and temporarily allow that account to create a
   file there.
2. On the host, run the following in Windows PowerShell 5.1 **as that service
   account with its profile loaded**. Enter the SMTP username and app password
   at the prompt:

   ```powershell
   .\devops\provisioning\New-SmtpCredentialsFile.ps1 -Path 'C:\Publish\SylvaOps\secrets\smtp.dpapi.bin'
   ```

3. Remove the account's temporary directory write access, but keep traversal.
   The file has a protected ACL granting only that account read access. Never
   place credentials in settings, command arguments, or source control. DPAPI
   binds the file to this account and machine; reprovision after changing either.
   For rotation, create a new file under the service identity and deploy with
   its path.

Existing installations with a file in the release directory need a new file at
the shared path before their first deployment using these scripts. Do not copy
the file as another user or relax its ACL. Older backups can contain plaintext
credentials and must be restricted or securely disposed of.

## First service installation

The deployment orchestrator requires an existing service. For a first
installation, build into a **new** release folder from the repository root:

```powershell
.\devops\deployment\Build-SylvaOps.ps1 -OutputPath 'C:\Publish\SylvaOps\releases\demo-001'
```

Set the shared credentials path in that release's `appsettings.json`:

```powershell
$settingsPath = 'C:\Publish\SylvaOps\releases\demo-001\appsettings.json'
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$settings.Smtp.CredentialsFile = 'C:\Publish\SylvaOps\secrets\smtp.dpapi.bin'
[IO.File]::WriteAllText($settingsPath, ($settings | ConvertTo-Json -Depth 100), [Text.UTF8Encoding]::new($false))
```

Ensure the service account can traverse the secrets directory and read the
file. As Administrator, register and start the service:

```powershell
$binary = '"C:\Publish\SylvaOps\releases\demo-001\Sylva.Api.exe" --urls http://127.0.0.1:5266 --environment Development --Spa:ServeStaticFiles=true'
if (-not (Test-Path -LiteralPath 'C:\Publish\SylvaOps\secrets\smtp.dpapi.bin' -PathType Leaf)) {
    Write-Warning 'SMTP credentials missing. The service will not start until they are provisioned.'
}
New-Service -Name 'SylvaOps' -DisplayName 'SylvaOps' -BinaryPathName $binary -Credential (Get-Credential) -StartupType Automatic
sc.exe failure SylvaOps reset= 86400 actions= restart/5000/restart/5000/restart/60000
Start-Service SylvaOps
.\devops\deployment\Verify-SylvaOps.ps1 -ServiceName 'SylvaOps' -BaseUrl 'http://127.0.0.1:5266'
```

The service needs Event Log source permissions. For HTTPS access, configure
[Tailscale Serve](https://tailscale.com/docs/features/tailscale-serve) to proxy
the loopback URL and restrict access to trusted test devices. Do not use Funnel.

## Each deployment

Run from the repository root in an elevated Windows PowerShell 5.1 window:

```powershell
.\devops\deployment\Invoke-SylvaOpsDeployment.ps1
```

Pass `-ReleasePath`, `-CredentialsFile`, `-ServiceName`, or `-BaseUrl` if the
defaults differ. The service must already point to `Sylva.Api.exe` in the
release folder. Configure the credentials path only in the base
`appsettings.json`, not in environment-specific settings, the service command
line or environment variables. Check that `VITE_PUBLIC_API_BASE_URL` is not set
in the environment or local `.env` files unless the QR should use a different
HTTPS origin.

The orchestrator runs:

1. `Build-SylvaOps.ps1`: publish the API and build the backoffice into a fresh
   artifact; the running release is untouched.
2. `Deploy-SylvaOps.ps1`: check prerequisites, stop the service, create a
   restricted ZIP backup, update the release while preserving settings, remove
   legacy SMTP credentials from settings, and restart the service. Missing
   credentials stop the update before the service is stopped.
3. `Verify-SylvaOps.ps1`: check service status, the HTML page, and the API's
   validation response.

Each run gets a unique timestamp/ID and a text log under `devops\deployment\logs`;
artifacts are under `devops\deployment\artifacts`. Both are ignored by Git. Logs
record stage outcomes and failure types, not console output or credentials.
Backups exclude DPAPI files and are readable only by the updating account.

To run the isolated script tests with the Pester module in Windows PowerShell:

```powershell
Invoke-Pester -Script .\devops\deployment\tests\Deployment.Tests.ps1
```

If deployment or verification fails, inspect the console, log and service
status. Rollback is **manual**: stop the service, restore the complete backup
to the release location, restore its matching protected credentials file or
configure the shared one, then start and verify the service. The backup may
contain old plaintext settings and never contains the DPAPI file. Do not restore
over a running service. Every restart resets the in-memory data.
