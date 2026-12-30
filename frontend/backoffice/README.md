# SylvaOps backoffice

SylvaOps is the React backoffice and uses the Sylva.Api backend. For the
SylvaLens worker Android app, see [SylvaLens setup](../android/README.md).

For the always-on Windows Service deployment, including the combined website
and Sylva.Api, see [Windows demo hosting](../../README.md#windows-demo-hosting).
`npm start` remains a development server and does not install a service.

## Development enrollment QR

The public login page offers **Enroll a labor device**. It displays the current
HTTPS origin as a QR; when Sylva.Api is at another origin, set
`REACT_APP_PUBLIC_API_BASE_URL` to its HTTPS origin before building. Use an
origin without a path, query, credentials or trailing API segment. Set
`REACT_APP_API_BASE_URL` to the Sylva.Api base including `/api` if it is
not on the same origin. On plain HTTP local development the existing default
is `http://localhost:5266/api` and the QR requires an explicit HTTPS origin.
Create React App embeds these settings at build time; rebuild after changes.
Do not put secrets in these settings.

Serve the SylvaOps build and Sylva.Api under a trusted Tailscale Serve HTTPS origin, or configure the
API origin and CORS explicitly. Worker enrollment routes are Development-only.
The Development API uses in-memory data and known mock credentials, so expose
it only in a restricted test environment with disposable data. Share the trusted
SylvaOps link manually; showing the QR on another screen lets the phone scan
it. The QR contains no code or credentials.

For a same-origin development test, from the repository root build the
SylvaOps, copy its output into the Sylva.Api web root, and run Sylva.Api with the
Development data provider and static files enabled:

```powershell
Push-Location frontend\backoffice
npm ci
npm run build
Pop-Location
New-Item -ItemType Directory -Force backend\Sylva.Api\wwwroot | Out-Null
Copy-Item -Recurse -Force frontend\backoffice\build\* backend\Sylva.Api\wwwroot
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5266'
$env:Spa__ServeStaticFiles = 'true'
dotnet run --project backend\Sylva.Api --no-launch-profile
```

In another terminal, configure Tailscale Serve to proxy to
`http://127.0.0.1:5266` using the [Tailscale tunnel setup](../../README.md#tailscale-tunnel-setup).
The browser and Android phone must be connected and authorized on the tailnet.
Open the HTTPS URL shown by Serve, and ensure no local
`REACT_APP_API_BASE_URL` or `REACT_APP_PUBLIC_API_BASE_URL` overrides the
same-origin settings. Configure SMTP before creating a worker, and stop Serve
and the API after the test. Static files are a build output and must be copied
again after each SylvaOps rebuild.

This project was bootstrapped with [Create React App](https://github.com/facebook/create-react-app).

## Source organization

Shared navigation and UI components live in `src/components`. Employee management
lives in `src/features/employees`: its hook owns API state, while its components
own the list and forms. Employee API requests and types remain in `src/services`
and `src/types`.
Session storage, login state and logout revocation are centralized in
`src/services/session.ts`; protected screens use `useRequiredSession`.

## Available Scripts

In the project directory, you can run:

### `npm start`

Runs the app in the development mode.\
Open [http://localhost:3000](http://localhost:3000) to view it in the browser.

The page will reload if you make edits.\
You will also see any lint errors in the console.

### `npm test`

Launches the test runner in the interactive watch mode.\
See the section about [running tests](https://facebook.github.io/create-react-app/docs/running-tests) for more information.

### `npm run build`

Builds the app for production to the `build` folder.\
It correctly bundles React in production mode and optimizes the build for the best performance.

The build is minified and the filenames include the hashes.\
Your app is ready to be deployed!

See the section about [deployment](https://facebook.github.io/create-react-app/docs/deployment) for more information.

### `npm run eject`

**Note: this is a one-way operation. Once you `eject`, you can’t go back!**

If you aren’t satisfied with the build tool and configuration choices, you can `eject` at any time. This command will remove the single build dependency from your project.

Instead, it will copy all the configuration files and the transitive dependencies (webpack, Babel, ESLint, etc) right into your project so you have full control over them. All of the commands except `eject` will still work, but they will point to the copied scripts so you can tweak them. At this point you’re on your own.

You don’t have to ever use `eject`. The curated feature set is suitable for small and middle deployments, and you shouldn’t feel obligated to use this feature. However we understand that this tool wouldn’t be useful if you couldn’t customize it when you are ready for it.

## Learn More

You can learn more in the [Create React App documentation](https://facebook.github.io/create-react-app/docs/getting-started).

To learn React, check out the [React documentation](https://reactjs.org/).
