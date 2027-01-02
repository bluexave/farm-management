# Farm Management

Farm management prototype with **SylvaOps**, a Vite-built React backoffice;
**Sylva.Api**, an ASP.NET Core API; and **SylvaLens**, a development-only
Android worker enrollment app. Most farm workflows in the diagrams remain
planned.

## Why build this app?

The app is intended to:

1. Manage farm inventory and track supplies and assets.
2. Manage labor assignments and make work visible.
3. Collect data on revenue, operating costs and capital expenditure.
4. Provide one source for farm project statuses and results.
5. Eventually provide a website to share projects and results with potential
   donors.

The farm project aims to test whether small rural businesses can earn
sustainable profits by combining livestock, vegetables and trees with managed
decomposition. The hypothesis is that decomposers such as snails, larvae and
worms, integrated between animals and plants, may reduce input costs while
improving soil health and contributing to carbon removal. Profitability, soil
improvement and carbon outcomes are **hypotheses to measure**, not established
results or guarantees. Any climate claims will require suitable measurement,
comparison and consideration of uncertainty and emissions.

## Pilot scope

The planned pilot focuses on maintaining water infrastructure and making labor
and task progress visible. Beyond enrollment, these workflows are not yet implemented:

- A project manager (PM) creates workers, goals and tasks and views results.
- Worker task delivery through the queue is still to be designed.
- Workers record a pump's water depth and timestamp before and after use,
  plus an estimate of the tank's fill level and an optional comment.
- SylvaLens saves work locally and submits signed messages through the cloud
  queue. The PC imports them when it is online.

Depth readings need a consistent measurement reference and units. Tank fill is
an estimate of the amount in the tank, not a direct measurement of how much
water was pumped. The 120-gallon tank's gallon definition remains to be
specified.

Inventory, financial reporting, public donor pages, plant and soil monitoring,
and AI-assisted assessment are future capabilities, not implemented features.
The current milestone adds worker enrollment to PM authentication and employee
management.

## Current sprint

The admin creates a labor employee and emails a four-digit enrollment code.
On the public SylvaOps login screen the worker selects **Enroll a labor
device** and scans the QR code on another screen with SylvaLens. After
confirming the trusted HTTPS address, the worker enters the code in the app.
Sylva.Api registers the phone's public key and SylvaLens opens the **GPS space
map**.
Later launches check the locally stored device key and do not contact Sylva.Api.
This is not a fresh server login and cannot detect a revoked key or locked user.

Sprint 2 tests whether phone GPS can produce usable points, distances and
bearings. Maps stay in the phone's memory and are not sent anywhere. See the
[SylvaLens guide](frontend/android/README.md#gps-space-map).

After five incorrect codes, the public key is blocked. The phone displays its
fingerprint; an admin can match and unblock it in Employee Management. This is
not a reliable physical-device block: reinstalling can create a new key, and
there is no shared rate limit. Four-digit codes are guessable. **Use only
disposable test data; this is not secure for production or real workers.**

All data and enrollment blocks are in memory. A backend restart erases users,
enrollment codes and registered keys; the app may still open the space map
locally, but the backend no longer knows the key. Restart enrollment after
recreating the worker before relying on future server interactions. If an
enrollment response is lost, ask an admin to restart enrollment and issue a new
code rather than assuming success.

The Sylva.Api enrollment and device-test routes are available only in the Development
environment. Known mock admin credentials are seeded in all environments.
Anyone who can reach Sylva.Api may be able to take over test accounts.
Restrict tailnet access to trusted test devices, never use real data, and stop
Tailscale Serve when testing ends.

## Sprint 3: API and business architecture

The Sprint 3 refactor is implemented.

- Integrate the existing server-side sessions with ASP.NET Core authentication
  and authorization. Authenticate the session once, establish the caller's
  identity, and apply admin or worker policies to protected endpoint groups.
  Keep login and enrollment explicitly anonymous and preserve the existing
  session-header contract unless client changes are coordinated.
- Use 401 for missing or invalid credentials and 403 for an authenticated
  caller who lacks permission. Standardize validation and error responses
  without exposing credential details.
- Simplify employee endpoints by removing repeated session checks and response
  mapping. Split handlers by operation if useful after the shared concerns are
  extracted. Decide explicitly which admin checks remain business invariants.
- Support worker sessions issued after device-key challenge verification;
  document and test key revocation and authorization behavior before using
  worker-protected endpoints.
- Preserve or explicitly revise session idle refresh, absolute expiry and
  idempotent logout behavior, including the treatment of denied requests.
  Update API integration tests and clients for any deliberate contract changes.

### Business-layer organization

- Organize enrollment code by feature and responsibility. Move the public
  `BrokerSettings`, `EnrollmentCodeHasher`, `IssuedEnrollmentCode`, and
  `EnrollmentResult` types into discoverable, appropriately named files.
  Keep related types together where that improves clarity; file length alone
  is not a reason to split a type.
- Separate enrollment code issuance and preparation, redemption, and device
  key revocation into focused responsibilities. Review worker enrollment and
  blocked-device management as related but distinct workflows before deciding
  where their boundaries belong. Avoid adding interfaces or layers without a
  concrete need.
- Preserve existing enrollment and employee registration/reset behavior,
  configuration binding, dependency-injection lifetimes, and public API
  contracts. In particular, keep the same hasher instance shared by code
  issuance and redemption. Update call sites and run existing enrollment and
  employee integration tests; add focused tests for any uncovered behavior.
- Splitting `EmployeeManagementService` is outside this work's scope; only
  update its enrollment dependencies as needed.

## Architecture

```text
SylvaOps browser / SylvaLens -- Tailscale + HTTPS --> Tailscale Serve
                                                          |
                                              Windows Service on private PC
                                              Sylva.Api serves SylvaOps + API
                                              (in-memory data)

Future, not implemented:
SylvaLens -- signed submissions --> CloudAMQP queue
                                                   |
                                           PC background worker
                                                   |
                                                   v
                                      shared domain services
                                                |
                                         local database
```

The Windows Service is an optional deployment mode for Sylva.Api; normal
`dotnet run` and React `npm start` development remain available.
Sylva.Api and the intended background queue worker will run inside **one ASP.NET Core
application** on the private PC and share the same domain services and
database. The worker calls C# services directly; it does not send an internal
HTTP request to Sylva.Api.

- **SylvaOps** currently uses Sylva.Api for authentication and
  employee management. Tasks and farm-data views are future work.
- **SylvaLens** uses Sylva.Api for initial enrollment only. Worker
  messaging through CloudAMQP is future work; task delivery is not yet designed.
- The future **cloud queue** should hold messages while the PC is offline, subject to the
  provider's retention and capacity limits. Queue acceptance is not proof the
  PC has processed a message.
- The future **background worker** should receive queued messages, validate device
  signatures and permissions, calls the relevant domain service, and
  and acknowledge messages after durable saving.
- The future **local database** should store identities, tasks, farm records and
  processed message IDs. It must be backed up and restores should be tested.

When the PC, Windows Service or Tailscale Serve is offline, remote website
access and enrollment are unavailable. Remote clients must also be connected
to the tailnet and authorized by its access policy.
The local space map remains available after enrollment. Offline task
storage and message retry are future work.

### Component diagrams

- [Cloud queue](diagrams/cloud-message-queue.svg)
- [SylvaLens Android app](diagrams/android-app.svg)
- [SylvaOps backoffice](diagrams/react-website.svg)
- [Sylva.Api REST API](diagrams/rest-api.svg)
- [Background queue service](diagrams/background-service.svg)

## Authentication and messaging

- The PM account uses a separate login and authorization for management
  operations. Authenticated requests extend the five-minute idle deadline,
  up to a one-hour maximum session lifetime; an idle page does not keep a
  session alive. Logout revokes the current session on the server. If logout
  fails, retry while connected: clearing browser storage alone cannot revoke it.
- Employee creation requires an email address; admin creation also requires a
  username and password. Labor creation and enrollment restart email a
  four-digit code valid for one week. An employee can be locked and
  reactivated to Ready; restarting labor enrollment instead sets Initialized
  and revokes previous device keys. Reactivating a worker who has never
  enrolled does not register a device; restart enrollment to issue a usable code.
  Employee data and codes are in memory and disappear on restart; the
  code-protection key is also process-local. Labor enrollment and test-only
  challenge endpoints exist only in Development. Four-digit codes have limited entropy.
- During worker enrollment, the worker receives a single-use, expiring code by
  email and scans the QR containing the HTTPS API origin. The app generates a
  key in Android Keystore and sends its public key, code and proof of key
  possession over HTTPS. The backend returns a device key ID. The private key
  stays on the phone; no broker credentials are issued in this sprint.
- The backend can revoke the registered key during enrollment restart. Local
  space map access does not check revocation.
- Future broker credentials authenticate connections to CloudAMQP; they are separate
  from the worker's message signature. The initial pilot accepts shared broker
  access, including the risk that a phone with those credentials may be able
  to read or remove queued messages. Revoking a device key does not revoke
  shared broker access.
- The future PC worker must verify that the key is registered, check the signature and worker
  permissions, and use unique message IDs to prevent duplicate processing.
  The signed message format and secure, replay-resistant authentication for
  future task delivery must be defined before implementation.
- Store message IDs and resulting records together before acknowledging a
  queue delivery. Handle temporary failures with retries and log invalid
  messages. A later worker interaction may retrieve processing outcomes; that confirmation
  mechanism is not yet designed.

CloudAMQP's free shared plan does not allow managing separate broker users and
permissions. Direct Android publishing, its protocol, broker permissions and
free-plan durability limits must be validated before relying on the service.
Never commit credentials, private keys, enrollment codes or farm data.

## Proposed technology stack

| Component | Proposed technology |
| --- | --- |
| Sylva.Api | C# and ASP.NET Core REST API with a planned hosted background service |
| Database | SQLite and Entity Framework Core on the private PC |
| Cloud queue | CloudAMQP, with the RabbitMQ .NET client on the PC |
| SylvaOps | React and TypeScript, served by Sylva.Api through Tailscale Serve over HTTPS |
| SylvaLens | React Native and TypeScript, Android Keystore and local SQLite |
| Device enrollment | QR scanning and a one-time code over HTTPS |
| Testing | xUnit for C#, focused frontend tests and Android device testing |

SylvaLens uses native Android Keystore integration for non-exportable key
generation and signing. A compatible Android queue client or publishing
protocol remains to be selected and tested.

### Enrollment email configuration

The business layer sends enrollment email using MailKit and requires STARTTLS.
`appsettings.json` defaults to Yahoo Mail (`smtp.mail.yahoo.com`, port `587`);
configure `Smtp:Host`, `Smtp:Port` and `Smtp:CredentialsFile` there. Relative
credentials paths are resolved against the application binary directory, not
the current working directory. Credentials are never read from configuration,
user secrets or environment variables. For Yahoo, use the full Yahoo email
address and an app password. The administrator's employee email is the From
address and must be permitted by the relay.

The credentials file contains a DPAPI `CurrentUser`-protected UTF-8 JSON object
with `Username` and `Password`. It is Windows-only and must be created on the
target machine under the identity that runs the API, with that user's profile
loaded. A file created by an administrator or on another machine will not work
for `sylvasvc`. The API fails startup if the file is absent, unreadable, invalid
or cannot be decrypted; missing files produce `SMTP credentials missing.` It
also rejects inherited ACLs and access grants to other identities. Check the
Application event log or console for the startup error.

Before deploying, run the following in **Windows PowerShell 5.1 as the service
account** (currently `sylvasvc`) on the target machine. The account must have a
loaded profile, access to the script and temporary permission to create a file
in the release folder. Enter the SMTP username and app password in the prompt;
do not place them in commands or settings:

```powershell
.\New-SmtpCredentialsFile.ps1 -Path 'C:\Publish\SylvaOps\releases\demo-001\smtp.dpapi.bin'
```

The script refuses to overwrite a file and creates it with a protected ACL
granting only the current account read access. Verify the executing identity is
the configured service account, then remove its temporary directory write
permission while retaining directory traversal and file read access. Windows
administrators can still take ownership. For local development, create the file
under the developer's own identity in the binary output folder, or set an
absolute `Smtp:CredentialsFile` path in local configuration. Do not commit the
encrypted file or credentials.

Provision a separate file for each release when using separate release folders.
For rotation, create a new file under the same service identity, update
`Smtp:CredentialsFile`, and restart the service. Protect any copies and backups;
DPAPI user scope binds them to the account and machine. If the machine or
service identity changes, reprovision the file. Remove old plaintext SMTP
credentials from deployed settings, user secrets and environment variables;
restrict or securely dispose of old backups containing them.

If the relay is not configured or rejects a message, the employee remains
pending and SylvaOps reports the failure; restart enrollment to issue and
send a new code. A successful send means the relay accepted the message, not
that it reached the inbox.

## Windows demo hosting

The published Sylva.Api can run directly as a native Windows Service and serve
the built SylvaOps website and `/api` from the same origin. The service starts at boot;
NSSM and IIS are not required. Tailscale Serve provides HTTPS access within a
private tailnet. This is a **restricted test deployment, not production-ready**:
all environments seed known mock credentials and lose in-memory data on restart.
Enrollment and test routes are available only in Development, which also
disables static files by default. Restrict tailnet policy to trusted test
devices, including the Android phone; tailnet membership alone is not a
substitute for application authorization. Use disposable data only.

### Build a release

On the build machine, install the .NET 10 SDK and Node.js. From the repository
root, with SylvaOps dependencies already installed, run:

```powershell
$release = 'C:\Deploy\SylvaOps\releases\demo-001'
if (Test-Path $release) { throw 'Choose a new release folder.' }
Push-Location frontend\backoffice
$previousApiBase = $env:VITE_API_BASE_URL
try {
    $env:VITE_API_BASE_URL = '/api'
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Backoffice build failed.' }
} finally {
    $env:VITE_API_BASE_URL = $previousApiBase
    Pop-Location
}
dotnet publish backend\Sylva.Api\Sylva.Api.csproj -c Release -r win-x64 --self-contained true -o $release
if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }
New-Item -ItemType Directory -Force (Join-Path $release 'wwwroot') | Out-Null
Copy-Item -Recurse -Force frontend\backoffice\dist\* (Join-Path $release 'wwwroot')
```

Run `npm ci` in `frontend\backoffice` first if dependencies are missing.
The build-time `/api` override is restored in the terminal afterward; it
doesn't change the development default. Check that no
`VITE_PUBLIC_API_BASE_URL` setting in the environment or local `.env`
files points the QR at a different origin. Use a fresh release folder for each
build so stale static assets are not retained. The self-contained publish
includes the .NET runtime; use the RID for the target Windows architecture.

### Register and operate the service

On the host, copy the release to the intended path. Create a dedicated service
account, grant it **Log on as a service** and read/execute access to the release
folder, and provision SMTP credentials for that account as described above.
Check the service name and port are unused; do not run an old NSSM or IIS
instance on the same address and port. From elevated PowerShell, for the
example release path, register a service named `SylvaOps` that runs Sylva.Api
and serves the SylvaOps website:

```powershell
$binary = '"C:\Deploy\SylvaOps\releases\demo-001\Sylva.Api.exe" --urls http://127.0.0.1:5266 --environment Development --Spa:ServeStaticFiles=true'
$credentialsFile = 'C:\Deploy\SylvaOps\releases\demo-001\smtp.dpapi.bin'
if (-not (Test-Path -LiteralPath $credentialsFile -PathType Leaf)) {
    Write-Warning 'SMTP credentials missing. The service will not start until they are provisioned.'
}
New-Service -Name 'SylvaOps' -DisplayName 'SylvaOps' -BinaryPathName $binary -Credential (Get-Credential) -StartupType Automatic
sc.exe failure SylvaOps reset= 86400 actions= restart/5000/restart/5000/restart/60000
Start-Service SylvaOps
Get-Service SylvaOps
```

The explicit Development environment enables worker enrollment, and the SPA
override enables the website despite Development defaults. Configure Windows
Service recovery and inspect the Application and System event logs if startup
fails. Recovery after an unexpected failure does not guarantee recovery from
every clean application exit. The service account needs appropriate Event Log
source permissions; an administrator may need to create the source.

Verify `http://127.0.0.1:5266` locally, then follow the Tailscale setup below.
The host and its network must remain online.

To deploy an update, build another release, stop the service, update its binary
path to the new release and start it again. Keep the prior release for rollback.
Restarting resets all users, enrollment codes, sessions and device registrations.

For an in-place update of `C:\Publish\SylvaOps\releases\demo-001` on the
build/host machine, open PowerShell as Administrator and run from the repository
root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Update-SylvaOpsDemo.ps1
```

If running the script contents interactively instead, first change to the
repository root so its project paths can be resolved.

The script requires the `SylvaOps` service to point to that release. It builds
the backoffice, stops the service, saves a ZIP of the existing release in its
parent `releases` folder, publishes the API in place, replaces the website and
starts the service. It preserves the credentials file in place, excludes
`*.dpapi.bin` and the configured credentials file from the ZIP, and removes
legacy SMTP username and password entries from deployed `appsettings*.json`.
New ZIP backups are restricted to the account running the update.
Configure the credentials file path in the base `appsettings.json` for this
script; do not override it in environment-specific settings, command-line
arguments, or environment variables. The script warns if that file is missing;
the service will fail to start until it is provisioned. The supplied file must
already have the service-account-only ACL described above.

Other existing `appsettings*.json` settings are preserved. Restrict access to
the `releases` folder and ZIP backups: old backups can contain plaintext
credentials. The ZIP does not contain the DPAPI file; retain or reprovision it
separately when rolling back. If an update fails after the backup, inspect the
service and restore the ZIP before restarting an incomplete release. Check
build-time QR URL overrides as described above.

### Tailscale tunnel setup

Use [Tailscale Serve](https://tailscale.com/docs/features/tailscale-serve),
not Funnel: Serve is accessible only to authorized tailnet devices; Funnel
exposes a service to the public internet.

1. Install and sign in to Tailscale on the Windows host, the browser device,
   and the Android phone. Connect them to the same tailnet, or explicitly
   share the host with the intended testers. The phone must remain connected
   to Tailscale while enrolling. A scanned QR does not grant network access.
2. In the Tailscale admin console enable MagicDNS and HTTPS certificates.
   Serve may offer an interactive prompt for missing prerequisites. Certificate
   Transparency logs publish the host and tailnet DNS names; avoid sensitive
   names. See [Tailscale HTTPS setup](https://tailscale.com/docs/how-to/set-up-https-certificates).
3. Configure and review tailnet grants or ACLs so only the intended browser
   and Android test devices can reach the host on TCP port 443. Tailnet
   defaults may permit broader access; inspect existing rules and shared-device
   access rather than assuming membership is sufficiently restricted. Verify
   that a non-authorized device cannot connect.
4. On the host, with Sylva.Api listening on `127.0.0.1:5266`, use
   Tailscale 1.52 or later. First run `tailscale serve status` and
   `tailscale funnel status` and check for existing configuration on HTTPS
   port 443. Do not overwrite another service; resolve any conflict before
   continuing. Then run in PowerShell:

   ```powershell
   tailscale serve --bg --https=443 http://127.0.0.1:5266
   tailscale serve status
   ```

   Complete any authorization prompts. The status shows the
   `https://<device>.<tailnet>.ts.net` URL and the localhost proxy target.
   Background Serve resumes after reboot while Tailscale is running. Keep the
   API bound to loopback; local processes on the host can still reach it.
5. From the authorized browser device, open the exact HTTPS URL from the
   status output, check the website and sign in. With the phone connected to
   Tailscale, create a worker, scan the enrollment QR and complete enrollment.
   The QR and browser API must use this same HTTPS origin; remove conflicting
   build-time URL overrides and rebuild if needed. Do not ignore certificate
   errors. Reboot the host and verify the Windows Service, Tailscale, Serve
   status, HTTPS login and Android connectivity recover.

When testing ends, disable this Serve endpoint and confirm its status:

```powershell
tailscale serve --https=443 off
tailscale serve status
```

Stopping Serve does not stop Sylva.Api; stop the Windows Service separately if
it is no longer needed. Re-run the setup command to enable access again.

## Repository structure

```text
diagrams/                     Component diagrams
backend/
  Sylva.Api/
    Auth/                     PM login and development worker enrollment
  Sylva.Tests/                 Backend tests
frontend/
  backoffice/                 SylvaOps React PM website
  android/                    SylvaLens React Native worker app
```

See [SylvaLens setup](frontend/android/README.md) and
[SylvaOps setup](frontend/backoffice/README.md) for running and testing.
