# Farm Management

Farm management prototype with a React backoffice, ASP.NET Core API, and a
development-only Android worker enrollment app. Most farm workflows in the
diagrams remain planned.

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
- The app saves work locally and submits signed messages through the cloud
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
On the public backoffice login screen the worker selects **Enroll a labor
device** and scans the QR code on another screen with the Android app. After
confirming the trusted HTTPS address, the worker enters the code in the app.
The API registers the phone's public key and the app displays **Hello world**.
Later launches check the locally stored device key and do not contact the API.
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

The API enrollment and device-test routes are available only in the Development
environment. Development also includes known mock admin credentials. Anyone
who can reach that environment may be able to take over test accounts; sharing
an ngrok URL is not access control. Use an appropriately restricted test
environment, never real data, and stop the tunnel when testing ends.

## Architecture

```text
Worker Android app -- HTTPS enrollment --> ASP.NET Core monolith (in memory)
          |
          +-- local enrolled key --> Hello world

Future, not implemented:
Worker Android app -- signed submissions --> CloudAMQP queue
                                                   |
                                           PC background worker
                                                   |
                                                   v
PM React website -- HTTPS via ngrok --> ASP.NET Core monolith
                                           domain services
                                             |
                                      local database
```

The intended REST API and background queue worker will run inside **one ASP.NET Core
application** on the private PC and share the same domain services and
database. The worker calls C# services directly; it does not send an internal
HTTP request to the REST API.

- The **PM website** currently uses the REST API for authentication and
  employee management. Tasks and farm-data views are future work.
- The **Android app** uses the REST API for initial enrollment only. Worker
  messaging through CloudAMQP is future work; task delivery is not yet designed.
- The future **cloud queue** should hold messages while the PC is offline, subject to the
  provider's retention and capacity limits. Queue acceptance is not proof the
  PC has processed a message.
- The future **background worker** should receive queued messages, validate device
  signatures and permissions, calls the relevant domain service, and
  and acknowledge messages after durable saving.
- The future **local database** should store identities, tasks, farm records and
  processed message IDs. It must be backed up and restores should be tested.

When the PC or ngrok is offline, the website and enrollment are unavailable.
The local Hello world screen remains available after enrollment. Offline task
storage and message retry are future work.

### Component diagrams

- [Cloud queue](diagrams/cloud-message-queue.svg)
- [Worker Android app](diagrams/android-app.svg)
- [PM React website](diagrams/react-website.svg)
- [REST API](diagrams/rest-api.svg)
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
| Backend | C# and ASP.NET Core REST API with a hosted background service |
| Database | SQLite and Entity Framework Core on the private PC |
| Cloud queue | CloudAMQP, with the RabbitMQ .NET client on the PC |
| PM website | React and TypeScript, served through ngrok |
| Worker app | React Native and TypeScript, Android Keystore and local SQLite |
| Device enrollment | QR scanning and a one-time code over HTTPS |
| Testing | xUnit for C#, focused frontend tests and Android device testing |

The Android app uses native Android Keystore integration for non-exportable key
generation and signing. A compatible Android queue client or publishing
protocol remains to be selected and tested.

### Enrollment email configuration

The business layer sends enrollment email through SMTP with STARTTLS. The API's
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

User secrets are not encrypted; restrict access to the developer account.
For IIS, configure `Smtp__Username` and `Smtp__Password` as environment
variables for the ASP.NET Core application in the deployed IIS configuration
(`system.webServer/aspNetCore/environmentVariables` in the deployed
`web.config`), or supply them from a protected server-side secret store.
For example, add these entries under the existing `aspNetCore` element on the
server, substituting the actual values:

```xml
<environmentVariables>
  <environmentVariable name="Smtp__Username" value="&lt;yahoo-email&gt;" />
  <environmentVariable name="Smtp__Password" value="&lt;yahoo-app-password&gt;" />
</environmentVariables>
```

The double underscore maps to the configuration colon. Do not put credentials
in a source-controlled `web.config`: IIS configuration may store environment
variable values as plaintext, so restrict file and configuration access to
administrators and the application identity, protect backups, and recycle the
application pool after updating them.

If the relay is not configured or rejects a message, the employee remains
pending and the backoffice reports the failure; restart enrollment to issue and
send a new code. A successful send means the relay accepted the message, not
that it reached the inbox.

## Repository structure

```text
diagrams/                     Component diagrams
backend/
  Sylva.Api/
    Auth/                     PM login and development worker enrollment
  Sylva.Tests/                 Backend tests
frontend/
  backoffice/                 React PM website
  android/                    React Native worker app
```

See [Android setup](frontend/android/README.md) and
[backoffice setup](frontend/backoffice/README.md) for running and testing.
