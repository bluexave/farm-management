# Progress details — 02-upgrade-all-projects

## Research and decomposition

- Enriched `task.md` with the confirmed project inventory, package/dependency state, assessment dispositions, and behavioral API review before changing source.
- Scenario instructions confirmed All-at-Once and no dependency-tier sequencing. Execution stage and relevant hints read: `execution.md`, `breakdown-hints/common.md`, and `breakdown-hints/test.md`. TaskBreaker returned `STATUS: atomic` because the task's explicit All-at-Once requirement keeps the five-project upgrade together; outcome recorded in `breakdown-context.md`.
- `get_project_dependencies` confirmed direct package definitions in project files (no CPM). SDK validation found no `global.json`; installed .NET SDK includes `10.0.404`.
- No `// STUB:` markers were found. Test baseline generation was skipped as instructed.

## Changes made

- Retargeted all five projects to `net10.0`.
- Updated assessed Microsoft package references to `10.0.15` in Farm.Business, Farm.Data.InMemory, and Farm.Tests.
- Updated xunit from `2.9.2` to the assessment-recommended `2.9.3`, resolving the package listed as incompatible/deprecated.
- Replaced the binary-incompatible options `Configure<T>` registration with `AddOptions<T>().Bind(...)`.
- Changed both password-hashing calls to the `ReadOnlySpan<char>` PBKDF2 overload, preserving the existing iteration count, salt/key sizes, SHA-256 algorithm, and serialized hash format.
- Behavioral API review: the two `HttpContent` notices in `AdminLoginEndpointTests.cs` concern .NET 10 browser/WASM response streaming. The affected tests use an in-process `WebApplicationFactory` client and asynchronous `ReadFromJsonAsync`; they neither use browser/WASM clients nor synchronous stream operations. The documented trigger is absent, so no change or additional manual check was required. Documentation: https://learn.microsoft.com/en-us/dotnet/core/compatibility/networking/10.0/default-http-streaming

## Validation

- Working directory: `C:\Projects\Agri`; toolchain: .NET SDK `10.0.404`; configuration: default `Debug`; no environment overrides.
- `dotnet build C:\Projects\Agri\backend\Farm.sln` — exit code 0; whole-solution build PASS; 0 warnings, 0 errors. Restore completed as part of the build.
- `dotnet test C:\Projects\Agri\backend\Farm.sln` — exit code 0; PASS; 14 passed, 0 failed, 0 skipped.
- `dotnet list C:\Projects\Agri\backend\Farm.sln package --include-transitive` — exit code 0; confirmed all five projects target `net10.0`, assessed direct references resolve to the requested `10.0.15` versions, and xunit resolves to `2.9.3`. Compatible unaffected packages remain unchanged.
- `git diff --check` — exit code 0. Git emitted a line-ending notice for the task artifact (LF will become CRLF on a future Git touch); no whitespace errors were reported.
- No build/test failures or warnings occurred; no deviations from task scope.

## Integrity review

- PASS — no material correctness, package/API, scope, or behavior-preservation defects found. Review record: `C:\Projects\Agri\.github\upgrades\scenarios\dotnet-version-upgrade\tasks\02-upgrade-all-projects\review.md`.
