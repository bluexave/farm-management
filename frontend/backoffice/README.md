# SylvaOps backoffice

SylvaOps is a React backoffice built with Vite and uses the Sylva.Api backend.
For the SylvaLens worker Android app, see [SylvaLens setup](../android/README.md).

For the always-on Windows Service deployment, including the combined website
and Sylva.Api, see the [deployment guide](../../devops/deployment/README.md).
`npm start` starts the Vite development server; it does not install a service.

## Development enrollment QR

The public login page offers **Enroll a labor device**. It displays the current
HTTPS origin as a QR; when Sylva.Api is at another origin, set
`VITE_PUBLIC_API_BASE_URL` to its HTTPS origin before building. Use an origin
without a path, query, credentials or trailing API segment. Set
`VITE_API_BASE_URL` to the Sylva.Api base including `/api` if it is not on the
same origin. On plain HTTP local development the existing default is
`http://localhost:5266/api` and the QR requires an explicit HTTPS origin.
Vite embeds these settings at build time; rebuild after changes. Do not put
secrets in these settings.

Serve the SylvaOps build and Sylva.Api under a trusted Tailscale Serve HTTPS
origin, or configure the API origin and CORS explicitly. Worker enrollment
routes are Development-only. The Development API uses in-memory data and known
mock credentials, so expose it only in a restricted test environment with
disposable data. Share the trusted SylvaOps link manually; showing the QR on
another screen lets the phone scan it. The QR contains no code or credentials.

For a same-origin development test, from the repository root build SylvaOps,
copy its Vite output into the Sylva.Api web root, and run Sylva.Api with the
Development data provider and static files enabled. First provision a DPAPI
credentials file under the developer account as described in the
[deployment guide](../../devops/deployment/README.md), and configure its absolute path
in the local API settings:

```powershell
Push-Location frontend\backoffice
npm ci
npm run build
Pop-Location
New-Item -ItemType Directory -Force backend\Sylva.Api\wwwroot | Out-Null
Copy-Item -Recurse -Force frontend\backoffice\dist\* backend\Sylva.Api\wwwroot
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5266'
$env:Spa__ServeStaticFiles = 'true'
dotnet run --project backend\Sylva.Api --no-launch-profile
```

In another terminal, configure Tailscale Serve to proxy to
`http://127.0.0.1:5266` using the [deployment guide](../../devops/deployment/README.md).
The browser and Android phone must be connected and authorized on the tailnet.
Open the HTTPS URL shown by Serve, and ensure no local `VITE_API_BASE_URL` or
`VITE_PUBLIC_API_BASE_URL` overrides the same-origin settings. Configure SMTP
before creating a worker, and stop Serve and the API after the test. Static
files are build output and must be copied again after each SylvaOps rebuild.

## Source organization

Shared navigation and UI components live in `src/components`. Employee
management lives in `src/features/employees`: its hook owns API state, while
its components own the list and forms. Employee API requests and types remain
in `src/services` and `src/types`. Session storage, login state and logout
revocation are centralized in `src/services/session.ts`; protected screens use
`useRequiredSession`.

## Available scripts

- `npm start` starts the Vite development server.
- `npm test` runs the Vitest suite once.
- `npm run build` type-checks and builds the production site into `dist`.
