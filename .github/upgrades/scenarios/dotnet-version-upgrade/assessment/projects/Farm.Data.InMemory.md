# Farm.Data.InMemory\Farm.Data.InMemory.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net9.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 2
- **Dependants**: 2
- **Number of Files**: 4
- **Number of Files with Incidents**: 1
- **Lines of Code**: 317
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

## Related Projects

**Depends on (2)** — projects this one references:

- [C:\Projects\Agri\backend\Farm.Business\Farm.Business.csproj](../projects/Farm.Business.md)
- [C:\Projects\Agri\backend\Farm.Data\Farm.Data.csproj](../projects/Farm.Data.md)

**Depended on by (2)** — projects that reference this one:

- [C:\Projects\Agri\backend\Farm.Api\Farm.Api.csproj](../projects/Farm.Api.md)
- [C:\Projects\Agri\backend\Farm.Tests\Farm.Tests.csproj](../projects/Farm.Tests.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (2)"]
        P1["<b>📦&nbsp;Farm.Tests.csproj</b><br/><small>net9.0</small>"]
        P4["<b>📦&nbsp;Farm.Api.csproj</b><br/><small>net9.0</small>"]
        click P1 "../projects/Farm.Tests.md"
        click P4 "../projects/Farm.Api.md"
    end
    subgraph current["Farm.Data.InMemory.csproj"]
        MAIN["<b>📦&nbsp;Farm.Data.InMemory.csproj</b><br/><small>net9.0</small>"]
        click MAIN "../projects/Farm.Data.InMemory.md"
    end
    subgraph downstream["Dependencies (2)"]
        P2["<b>📦&nbsp;Farm.Business.csproj</b><br/><small>net9.0</small>"]
        P3["<b>📦&nbsp;Farm.Data.csproj</b><br/><small>net9.0</small>"]
        click P2 "../projects/Farm.Business.md"
        click P3 "../projects/Farm.Data.md"
    end
    P1 --> MAIN
    P4 --> MAIN
    MAIN --> P2
    MAIN --> P3

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 353 |  |
| ***Total APIs Analyzed*** | ***353*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| Microsoft.Extensions.DependencyInjection.Abstractions | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

