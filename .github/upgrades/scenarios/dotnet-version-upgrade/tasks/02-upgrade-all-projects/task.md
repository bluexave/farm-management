# 02-upgrade-all-projects: Upgrade the solution to .NET 10

Upgrade `Farm.Api`, `Farm.Business`, `Farm.Data.InMemory`, `Farm.Data`, and `Farm.Tests` together from net9.0 to net10.0, including the project references and package versions identified in the assessment. Resolve the incompatible package inline and address the breaking API findings inline, including the binary-incompatible DI `Configure<T>` API and source-incompatible cryptography APIs. Review the `HttpContent` behavioral-change notices as advisory compatibility items; the confirmed Test Coverage selection is Skip, so do not add generated baseline tests or separate manual-test obligations.

Keep the upgrade atomic across all project types rather than ordering by dependency tier. Include the existing `Farm.Tests` project in the upgrade work; the assessed package set also includes recommended .NET 10 package updates and a deprecated xUnit package notice.

**Done when**: All five projects target net10.0; incompatible packages are resolved and applicable recommended package updates are applied; identified binary/source API incompatibilities are fixed; the whole solution builds without errors; and the existing applicable test suite passes.
