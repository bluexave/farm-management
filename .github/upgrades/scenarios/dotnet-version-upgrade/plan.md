# .NET Version Upgrade Plan

## Overview

**Target**: Upgrade all five SDK-style .NET 9 projects to .NET 10.
**Scope**: Small solution, 5 projects and 1,058 LOC.

### Selected Strategy
**All-at-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: All five projects target net9.0, use SDK-style projects, and form a small modern .NET solution.

## Upgrade Options

| Option | Selected | Why |
|--------|----------|-----|
| Upgrade Strategy | All-at-Once | All five projects target net9.0 and are SDK-style, making a single atomic upgrade suitable. |
| Unsupported Packages | Resolve Inline | The assessment reports one incompatible package; resolve it inline rather than defer replacement work. |
| Unsupported API Handling | Fix Inline | The assessment identifies one binary-incompatible and four source-incompatible APIs, all to be addressed in the upgrade task. |
| Test Coverage | Skip | Confirmed selection; proceed without generating pre-upgrade tests. |

## Tasks

### 01-sdk-prerequisites: Verify .NET 10 tooling

Confirm the .NET 10 SDK is available and that repository SDK selection through `global.json`, if present, permits the target framework. This is the prerequisite for the atomic project upgrade; the assessment covers five SDK-style projects moving from net9.0 to net10.0.

**Done when**: The .NET 10 SDK is usable for this repository and any `global.json` setting is compatible with it.

---

### 02-upgrade-all-projects: Upgrade the solution to .NET 10

Upgrade `Farm.Api`, `Farm.Business`, `Farm.Data.InMemory`, `Farm.Data`, and `Farm.Tests` together from net9.0 to net10.0, including the project references and package versions identified in the assessment. Resolve the incompatible package inline and address the breaking API findings inline, including the binary-incompatible DI `Configure<T>` API and source-incompatible cryptography APIs. Review the `HttpContent` behavioral-change notices as advisory compatibility items; the confirmed Test Coverage selection is Skip, so do not add generated baseline tests or separate manual-test obligations.

Keep the upgrade atomic across all project types rather than ordering by dependency tier. Include the existing `Farm.Tests` project in the upgrade work; the assessed package set also includes recommended .NET 10 package updates and a deprecated xUnit package notice.

**Done when**: All five projects target net10.0; incompatible packages are resolved and applicable recommended package updates are applied; identified binary/source API incompatibilities are fixed; the whole solution builds without errors; and the existing applicable test suite passes.
