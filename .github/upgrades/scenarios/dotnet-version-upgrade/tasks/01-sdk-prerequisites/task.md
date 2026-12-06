# 01-sdk-prerequisites: Verify .NET 10 tooling

Confirm the .NET 10 SDK is available and that repository SDK selection through `global.json`, if present, permits the target framework. This is the prerequisite for the atomic project upgrade; the assessment covers five SDK-style projects moving from net9.0 to net10.0.

**Done when**: The .NET 10 SDK is usable for this repository and any `global.json` setting is compatible with it.

## Research findings

- **Repository scope:** `dotnet sln backend/Farm.sln list` confirmed five projects: `Farm.Api`, `Farm.Business`, `Farm.Data`, `Farm.Data.InMemory`, and `Farm.Tests`. The assessment identifies them as SDK-style; direct inspection of all five project files confirmed each currently targets `net9.0`. The upgrade target is `net10.0`.
- **SDK selection/configuration:** No `global.json` was found in the repository. The repository-level SDK selection is therefore the installed default; running `dotnet --version` at the repository root returned `10.0.404`.
- **Installed tooling:** `dotnet --list-sdks` lists `9.0.310` and `10.0.404`. The .NET upgrade SDK validation tool reports a compatible SDK for `net10.0`; its Windows check also found Visual Studio MSBuild and `Microsoft.WebApplication.targets`.
- **Dependency/package scope:** This is a tooling prerequisite only; no project, source, or package changes are needed. The assessment's per-project/package migration findings are outside this task's scope.
- **Execution approach:** Confirm local SDK resolution with the CLI and the dedicated SDK validator; check SDK pinning with the dedicated `global.json` validator. Since no project/configuration inputs change, no build or test is required by this task's Done when criterion.

## Decomposition assessment

- **Execution guidance evaluated:** `execution.md`; loaded its always-applicable `breakdown-hints/common.md` and the test-project-relevant `breakdown-hints/test.md`.
- **Verdict:** Atomic. This task performs one environment/tooling prerequisite check and makes no project changes. The common multi-project migration hint does not apply; the test hints do not trigger because no test project or references are being modified.
