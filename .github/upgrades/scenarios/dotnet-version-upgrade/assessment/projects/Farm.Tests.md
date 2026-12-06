# Farm.Tests\Farm.Tests.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net9.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** DotNetCoreApp
- **Dependencies**: 4
- **Dependants**: 0
- **Number of Files**: 6
- **Number of Files with Incidents**: 2
- **Lines of Code**: 162
- **Estimated LOC to modify**: 2+ (at least 1.2% of the project)

## Related Projects

**Depends on (4)** — projects this one references:

- [C:\Projects\Agri\backend\Farm.Api\Farm.Api.csproj](../projects/Farm.Api.md)
- [C:\Projects\Agri\backend\Farm.Business\Farm.Business.csproj](../projects/Farm.Business.md)
- [C:\Projects\Agri\backend\Farm.Data.InMemory\Farm.Data.InMemory.csproj](../projects/Farm.Data.InMemory.md)
- [C:\Projects\Agri\backend\Farm.Data\Farm.Data.csproj](../projects/Farm.Data.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["Farm.Tests.csproj"]
        MAIN["<b>📦&nbsp;Farm.Tests.csproj</b><br/><small>net9.0</small>"]
        click MAIN "../projects/Farm.Tests.md"
    end
    subgraph downstream["Dependencies (4)"]
        P4["<b>📦&nbsp;Farm.Api.csproj</b><br/><small>net9.0</small>"]
        P2["<b>📦&nbsp;Farm.Business.csproj</b><br/><small>net9.0</small>"]
        P3["<b>📦&nbsp;Farm.Data.csproj</b><br/><small>net9.0</small>"]
        P5["<b>📦&nbsp;Farm.Data.InMemory.csproj</b><br/><small>net9.0</small>"]
        click P4 "../projects/Farm.Api.md"
        click P2 "../projects/Farm.Business.md"
        click P3 "../projects/Farm.Data.md"
        click P5 "../projects/Farm.Data.InMemory.md"
    end
    MAIN --> P4
    MAIN --> P2
    MAIN --> P3
    MAIN --> P5

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 2 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 230 |  |
| ***Total APIs Analyzed*** | ***232*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |
| Microsoft.Extensions.Configuration | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |
| xunit | 2.9.2 | — | 🔵 Optional | NuGet package is deprecated |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

