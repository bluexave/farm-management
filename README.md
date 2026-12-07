# Farm Management

Planning repository for a farm management application. This repository contains
architecture diagrams and an initial folder structure; the application has not
yet been implemented.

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

The initial focus is maintaining existing water infrastructure and making labor
and task progress visible:

- A project manager (PM) creates workers, goals and tasks and views results.
- Workers manually refresh their assigned tasks when the PC is online.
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
The first development milestone is expected to start with the C# monolith and
PM website: PM authentication and the ability to create workers and
time-limited enrollment codes.

## Architecture

```text
Worker Android app -- signed submissions --> CloudAMQP queue
                                                   |
                                           PC background worker
                                                   |
                                                   v
PM React website -- HTTPS via ngrok --> ASP.NET Core monolith
Worker app ------ HTTPS via ngrok -->       |       |
  enrollment and manual refresh      domain services
                                             |
                                      local database
```

The REST API and background queue worker run inside **one ASP.NET Core
application** on the private PC and share the same domain services and
database. The worker calls C# services directly; it does not send an internal
HTTP request to the REST API.

- The **PM website** uses the REST API for authentication, tasks and reading
  farm data. It uses the ngrok HTTPS address even on the host PC.
- The **Android app** uses the same REST API for initial enrollment and manual
  task refresh. It submits worker updates through CloudAMQP instead.
- The **cloud queue** holds messages while the PC is offline, subject to the
  provider's retention and capacity limits. Queue acceptance is not proof the
  PC has processed a message.
- The **background worker** receives queued messages, validates device
  signatures and permissions, calls the relevant domain service, and
  acknowledges messages after durable saving.
- The **local database** stores identities, tasks, farm records and processed
  message IDs. It must be backed up and restores should be tested.

When the PC or ngrok is offline, the website, enrollment and task refresh are
unavailable. The Android app retains previously downloaded tasks and unsent
work locally. A PM can notify workers when the server is available for a
manual refresh.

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
  code-protection key is also process-local. Labor enrollment and login HTTP
  endpoints are not implemented. Four-digit codes have limited entropy.
- During worker enrollment, the worker receives a single-use, expiring code by
  email and scans the QR endpoint. The app generates a key pair on the device, sends its public key
  and code over HTTPS, and receives its user ID and shared broker connection
  details. The private key remains on the phone.
- Android Keystore protects the device key and backs secure storage for broker
  credentials. The backend stores the registered public key and can revoke
  it. A reset requires a new enrollment code and device key.
- Broker credentials authenticate connections to CloudAMQP; they are separate
  from the worker's message signature. The initial pilot accepts shared broker
  access, including the risk that a phone with those credentials may be able
  to read or remove queued messages. Revoking a device key does not revoke
  shared broker access.
- The PC verifies that the key is registered, checks the signature and worker
  permissions, and uses unique message IDs to prevent duplicate processing.
  The signed message format and secure, replay-resistant authentication for
  task refresh must be defined before implementation.
- Store message IDs and resulting records together before acknowledging a
  queue delivery. Handle temporary failures with retries and log invalid
  messages. A later refresh may retrieve processing outcomes; that confirmation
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

The React Native app may require native Android integration for non-exportable
key generation and signing. A compatible Android queue client or publishing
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
dotnet user-secrets set "Smtp:Username" "<yahoo-email>" --project backend\Farm.Api
dotnet user-secrets set "Smtp:Password" "<yahoo-app-password>" --project backend\Farm.Api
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

## Planned repository structure

```text
diagrams/                     Component diagrams
backend/
  Farm.Api/
    Authentication/           PM login and worker enrollment
    Tasks/                    Task endpoints and domain logic
    WaterLevels/              Pump readings and domain logic
    Messaging/                Cloud queue background worker
    Data/                     Database and migrations
  Farm.Tests/                 Backend tests
apps/
  pm-web/                     React PM website
  worker-android/             React Native worker app
```

These are placeholder directories, not runnable projects. Framework versions,
package choices and setup commands will be documented as development begins.
