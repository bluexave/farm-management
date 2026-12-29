# SylvaLens Android app (development only)

SylvaLens performs one-time HTTPS enrollment with Sylva.Api and then shows the
GPS space map (Sprint 2, for testing GPS precision). Later launches only check
the local Android Keystore key and enrollment marker. They do not authenticate
with the server, check revocation, or connect to a queue. Queue messages and
durable retries are future work.

## GPS space map

- **Add point** waits for a fix of 10 m accuracy or better, then collects
  readings for 15 seconds. Stand still and keep the app in front.
- Outliers are dropped and the rest averaged. Fewer than 10 good readings or a
  confidence below 70 asks you to measure again. After two retakes a
  low-confidence reading can be kept.
- Lines join points in capture order and show distance and bearing from true
  north. The map recentres and rescales itself, north up, with a scale bar.
  Shaded circles show the reported accuracy.
- Tap a point to edit its name and description and see its coordinates.
- A new reading near an earlier point offers **Close shape**, which spreads the
  gap across the loop in proportion to time. **Undo close** restores the
  measured positions.
- **Save** keeps maps in memory only. They are lost when the app process ends.
  Nothing is sent to the server.

Confidence measures how well the readings agree, not how close they are to the
true position. Phone GPS can be off by several metres, so check results against
a tape measure. Thresholds are in `src/location/captureConfig.ts`.

## Code layout

| Folder | Contents |
| --- | --- |
| `src/enrollment` | QR scan, enrollment request and screen |
| `src/location` | GPS capture, filtering and confidence |
| `src/spaceMap` | Map geometry, snapping, RAM store and screen |
| `src/shared` | Projection, distance and bearing |
| `android/app/src/main/java/com/sylvalens/{camera,keystore,location}` | Native modules by phone feature |

## Prerequisites and build

- Node.js 22.11 or later and JDK 17 or later.
- Android SDK, platform, build tools, NDK and emulator or an Android device;
  versions are specified in `android/build.gradle`. Configure `ANDROID_HOME`.
- An HTTPS-accessible Development Sylva.Api and SylvaOps login page. The
  backend currently stores all data in memory and has known mock credentials:
  use disposable test data and a restricted test environment only.
- Tailscale installed and connected on the phone, with permission to reach the
  host, for the [Tailscale Serve setup](../../README.md#tailscale-tunnel-setup).

From `frontend\android` run:

```powershell
npm ci
cd android
.\gradlew.bat assembleRelease
```

The resulting `app\build\outputs\apk\release\app-release.apk` is a
self-contained **debug-signed development APK**. Share it privately and install
it manually on test devices; allow installation from the chosen source on the
device. It is not production-signed and must not be used for production. The
default Android debug keystore is local to the build machine.
Keep the same debug keystore for updates to an installed APK; a differently
signed APK requires uninstalling the old app and enrolling again.

On Windows, if native compilation fails because paths are too long, set
`GRADLE_USER_HOME` to a short directory before running Gradle.

## Enrollment and recovery

1. An admin creates a labor employee with an email address. Configure SMTP as
   described in the root README; the email contains a four-digit single-use
   code.
2. Connect the phone to Tailscale. On another authorized device, open the
   trusted Tailscale Serve HTTPS SylvaOps login page and select
   **Enroll a labor device**. In the app scan its QR, verify the displayed
   address with the admin, enter the code and select **Enroll**.
3. If five codes fail, send the displayed fingerprint to the admin, who can
   unblock it in Employee Management. Reinstalling can bypass the block; this
   is not secure against brute force.
4. If enrollment may have succeeded but its response was lost, or the key was
   lost, ask the admin to restart enrollment and issue a new code. A backend
   restart loses all records and requires recreating the employee. On an
   already-enrolled phone, select **Reset enrollment** after the admin has
   restarted enrollment. Reset removes the local key but does not revoke it
   server-side; only the admin's restart does that.

## Verification

Run `npm test -- --runInBand`, `npm run lint` and `npx tsc --noEmit`. `tsc` is
TypeScript 7, while the `typescript` package is aliased to the 6.x API because
ESLint's TypeScript tooling does not support 7 yet. For the real Android
Keystore integration test, start Sylva.Api in Development over trusted HTTPS, create a
fresh labor employee, and use its code once. With an emulator/device connected,
run from the `android` directory:

```powershell
.\gradlew.bat connectedDebugAndroidTest "-Pandroid.testInstrumentationRunnerArguments.apiBase=https://YOUR-TEST-API" "-Pandroid.testInstrumentationRunnerArguments.code=YOUR-TEST-CODE"
```

The test enrolls a temporary key using the app's Android Keystore module,
verifies a signed challenge through the development-only API and checks replay
and tampering rejection. It removes its temporary key and consumes the code,
so restart enrollment before enrolling the real test app. Arguments can be
visible in command history and process listings; use only disposable test
codes. Without both arguments the integration test is skipped, not passed.

For an isolated local TLS fixture, the test also accepts a base64-encoded
`testCertificate` instrumentation argument as its sole trust anchor; this
does not change the app's TLS trust. The optional `leaveAppEnrolled=true` test
argument uses the app's real key and enrollment state instead of temporary
state so the space map screen can be checked after replacing the debug app
with the release APK. It is allowed only on an emulator without existing app
enrollment; use a disposable emulator.
