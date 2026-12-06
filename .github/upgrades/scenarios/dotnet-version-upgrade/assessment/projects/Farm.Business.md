# Farm.Business\Farm.Business.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net9.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 1
- **Dependants**: 3
- **Number of Files**: 8
- **Number of Files with Incidents**: 3
- **Lines of Code**: 352
- **Estimated LOC to modify**: 5+ (at least 1.4% of the project)

## Related Projects

**Depends on (1)** — projects this one references:

- [C:\Projects\Agri\backend\Farm.Data\Farm.Data.csproj](../projects/Farm.Data.md)

**Depended on by (3)** — projects that reference this one:

- [C:\Projects\Agri\backend\Farm.Api\Farm.Api.csproj](../projects/Farm.Api.md)
- [C:\Projects\Agri\backend\Farm.Data.InMemory\Farm.Data.InMemory.csproj](../projects/Farm.Data.InMemory.md)
- [C:\Projects\Agri\backend\Farm.Tests\Farm.Tests.csproj](../projects/Farm.Tests.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (3)"]
        P1["<b>📦&nbsp;Farm.Tests.csproj</b><br/><small>net9.0</small>"]
        P4["<b>📦&nbsp;Farm.Api.csproj</b><br/><small>net9.0</small>"]
        P5["<b>📦&nbsp;Farm.Data.InMemory.csproj</b><br/><small>net9.0</small>"]
        click P1 "../projects/Farm.Tests.md"
        click P4 "../projects/Farm.Api.md"
        click P5 "../projects/Farm.Data.InMemory.md"
    end
    subgraph current["Farm.Business.csproj"]
        MAIN["<b>📦&nbsp;Farm.Business.csproj</b><br/><small>net9.0</small>"]
        click MAIN "../projects/Farm.Business.md"
    end
    subgraph downstream["Dependencies (1)"]
        P3["<b>📦&nbsp;Farm.Data.csproj</b><br/><small>net9.0</small>"]
        click P3 "../projects/Farm.Data.md"
    end
    P1 --> MAIN
    P4 --> MAIN
    P5 --> MAIN
    MAIN --> P3

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 1 | High - Require code changes |
| 🟡 Source Incompatible | 4 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 373 |  |
| ***Total APIs Analyzed*** | ***378*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| Microsoft.Extensions.Configuration.Abstractions | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |
| Microsoft.Extensions.DependencyInjection.Abstractions | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |
| Microsoft.Extensions.Logging.Abstractions | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |
| Microsoft.Extensions.Options | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |
| Microsoft.Extensions.Options.ConfigurationExtensions | 9.0.23 | 10.0.15 | 🟡 Potential | NuGet package upgrade is recommended |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

