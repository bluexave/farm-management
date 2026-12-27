# Farm Management

Farm management prototype with **SylvaOps**, a React backoffice;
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
Sylva.Api registers the phone's public key and SylvaLens displays **Hello world**.
Later launches check the locally stored device key and do not contact Sylva.Api.
This is not a fresh server login and cannot detect a revoked key or locked user.

After five incorrect codes, the public key is blocked. The phone displays its
fingerprint; an admin can match and unblock it in Employee Management. This is
not a reliable physical-device block: reinstalling can create a new key, and
there is no shared rate limit. Four-digit codes are guessable. **Use only
disposable test data; this is not secure for production or real workers.**

All data and enrollment blocks are in memory. A backend restart erases users,
enrollment codes and registered keys; the app may still show Hello world
locally, but the backend no longer knows the key. Restart enrollment after
recreating the worker before relying on future server interactions. If an
enrollment response is lost, ask an admin to restart enrollment and issue a new
code rather than assuming success.

The Sylva.Api enrollment and device-test routes are available only in the Development
environment. Known mock admin credentials are seeded in all environments.
Anyone who can reach Sylva.Api may be able to take over test accounts; a tunnel
URL is not access control. Use an appropriately restricted test environment,
never real data, and stop the tunnel when testing ends.

## Architecture

```text
SylvaOps browser / SylvaLens -- HTTPS --> restricted tunnel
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

When the PC, Windows Service or configured tunnel is offline, remote website
access and enrollment are unavailable.
The local Hello world screen remains available after enrollment. Offline task
storage and message retry are future work.

### Component diagrams

- [Cloud queue](diagrams/cloud-message-queue.svg)
- [SylvaLens Android app](diagrams/android-app.svg)
- [SylvaOps backoffice](diagrams/react-website.svg)
- [Sylva.Api REST API](diagrams/rest-api.svg)
- [Background queue service](diagrams/background-service.svg)

## Authentication and messaging

- The PM account uses a separate login and authorization for management
  operations.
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
  Hello world access does not check revocation.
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
| SylvaOps | React and TypeScript, served by Sylva.Api through an HTTPS tunnel |
| SylvaLens | React Native and TypeScript, Android Keystore and local SQLite |
| Device enrollment | QR scanning and a one-time code over HTTPS |
| Testing | xUnit for C#, focused frontend tests and Android device testing |

SylvaLens uses native Android Keystore integration for non-exportable key
generation and signing. A compatible Android queue client or publishing
protocol remains to be selected and tested.

### Enrollment email configuration

The business layer sends enrollment email through SMTP with STARTTLS. Sylva.Api's
`appsettings.json` defaults to Yahoo Mail (`smtp.mail.yahoo.com`, port `587`);
change `Smtp:Host` and `Smtp:Port` there or through configuration overrides.
The SMTP username and password are required and must not be committed. For Yahoo,
use the full Yahoo email address and a Yahoo-generated app password, not the
account's regular password. The administrator's employee email is used as the
From address and must be permitted by Yahoo for that authenticated account.

For development, store both credentials in .NET user secrets (loaded when the
API runs in the Development environment):

```powershell
dotnet user-secrets set "Smtp:Username" "<yahoo-email>" --project backend\Sylva.Api
dotnet user-secrets set "Smtp:Password" "<yahoo-app-password>" --project backend\Sylva.Api
```

User secrets are not encrypted; restrict access to the developer account. A
Windows Service runs under its own account and does not inherit the
interactive user's secrets or terminal environment. Supply credentials through
a protected server-side secret store or a deployed environment-specific
settings file, readable only by administrators and the service identity.
Settings files can contain plaintext: protect backups, keep them out of source
control, and provision them again for each release. Do not put credentials in
service command-line arguments.

If the relay is not configured or rejects a message, the employee remains
pending and SylvaOps reports the failure; restart enrollment to issue and
send a new code. A successful send means the relay accepted the message, not
that it reached the inbox.

## Windows demo hosting

The published Sylva.Api can run directly as a native Windows Service and serve
the built SylvaOps website and `/api` from the same origin. The service starts at boot;
NSSM and IIS are not required. A separate HTTPS tunnel process is needed for
remote access. This is a **restricted test deployment, not production-ready**:
all environments seed known mock credentials and lose in-memory data on restart.
Enrollment and test routes are available only in Development, which also
disables static files by default. A tunnel alone does not provide access control.

Restrict the public hostname to known testers at the edge, including the
Android device's actual public IP, and verify the restriction from outside
before exposing the demo. Browser-only Cloudflare Access authentication does
not automatically authorize SylvaLens's direct enrollment API request;
do not bypass access controls without another effective restriction. Use
disposable data and stop the tunnel when the test ends.

### Build a release

On the build machine, install the .NET 10 SDK and Node.js. From the repository
root, with SylvaOps dependencies already installed, run:

```powershell
$release = 'C:\Deploy\SylvaOps\releases\demo-001'
if (Test-Path $release) { throw 'Choose a new release folder.' }
Push-Location frontend\backoffice
$previousApiBase = $env:REACT_APP_API_BASE_URL
try {
    $env:REACT_APP_API_BASE_URL = '/api'
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Backoffice build failed.' }
} finally {
    $env:REACT_APP_API_BASE_URL = $previousApiBase
    Pop-Location
}
dotnet publish backend\Sylva.Api\Sylva.Api.csproj -c Release -r win-x64 --self-contained true -o $release
if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }
New-Item -ItemType Directory -Force (Join-Path $release 'wwwroot') | Out-Null
Copy-Item -Recurse -Force frontend\backoffice\build\* (Join-Path $release 'wwwroot')
```

Run `npm ci` in `frontend\backoffice` first if dependencies are missing.
The build-time `/api` override is restored in the terminal afterward; it
doesn't change the development default. Check that no
`REACT_APP_PUBLIC_API_BASE_URL` setting in the environment or local `.env`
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

Verify `http://127.0.0.1:5266` locally, then configure a named Cloudflare Tunnel
service and hostname to forward to that address. Configure and verify the
access restriction before enabling internet access. Check the HTTPS website and
POST login request, then test enrollment from the allowed Android device.
Reboot the host and verify both services and the external URL recover. The
computer and network must remain online. A Cloudflare account, suitable domain,
and `cloudflared` service configuration are separate prerequisites.

To deploy an update, build another release, stop the service, update its binary
path to the new release and start it again. Keep the prior release for rollback.
Restarting resets all users, enrollment codes, sessions and device registrations.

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
