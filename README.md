# Sylva farm management

Sylva is a farm-management prototype with a React backoffice (**SylvaOps**), a
React Native Android app (**SylvaLens**), and an ASP.NET Core API.

## Architecture

```text
SylvaOps browser ---- HTTPS ----\
                                > Sylva.Api -> Sylva.Business -> Sylva.Data
SylvaLens Android --- HTTPS ---/                     |               |
                                                  MailKit     In-memory store
```

- `backend\Sylva.Api`: HTTP endpoints, authentication and optional static
  hosting for SylvaOps.
- `backend\Sylva.Business`: employee management, enrollment, sessions and
  SMTP email.
- `backend\Sylva.Data` and `backend\Sylva.Data.InMemory`: data contracts and
  the current in-memory implementation.
- `frontend\backoffice`: Vite/React management UI.
- `frontend\android`: worker enrollment and an in-memory GPS space map.
- `backend\Sylva.Tests`: backend tests.

**Test deployment only:** data and registrations are lost on restart, known
mock credentials are seeded, and worker enrollment is Development-only. Use
disposable data and restrict access to trusted devices.

## Deployment

Sylva.Api runs as a Windows Service and serves the built backoffice. Tailscale
Serve can provide HTTPS to authorized devices. SMTP credentials are provisioned
once as a service-account-only Windows DPAPI file outside the release folder.

Each update runs **build → deploy → verify** through
`devops\deployment\Invoke-SylvaOpsDeployment.ps1`. See the
[deployment guide](devops/deployment/README.md) for provisioning, first installation,
script order, logging and rollback.

For development, see the [backoffice guide](frontend/backoffice/README.md) and
[Android guide](frontend/android/README.md).
