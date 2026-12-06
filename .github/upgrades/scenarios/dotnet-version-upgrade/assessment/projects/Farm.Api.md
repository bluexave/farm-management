# Farm.Api\Farm.Api.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net9.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** AspNetCore
- **Dependencies**: 3
- **Dependants**: 1
- **Number of Files**: 6
- **Number of Files with Incidents**: 1
- **Lines of Code**: 73
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

## Related Projects

**Depends on (3)** — projects this one references:

- [C:\Projects\Agri\backend\Farm.Business\Farm.Business.csproj](../projects/Farm.Business.md)
- [C:\Projects\Agri\backend\Farm.Data.InMemory\Farm.Data.InMemory.csproj](../projects/Farm.Data.InMemory.md)
- [C:\Projects\Agri\backend\Farm.Data\Farm.Data.csproj](../projects/Farm.Data.md)

**Depended on by (1)** — projects that reference this one:

- [C:\Projects\Agri\backend\Farm.Tests\Farm.Tests.csproj](../projects/Farm.Tests.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (1)"]
        P1["<b>📦&nbsp;Farm.Tests.csproj</b><br/><small>net9.0</small>"]
        click P1 "../projects/Farm.Tests.md"
    end
    subgraph current["Farm.Api.csproj"]
        MAIN["<b>📦&nbsp;Farm.Api.csproj</b><br/><small>net9.0</small>"]
        click MAIN "../projects/Farm.Api.md"
    end
    subgraph downstream["Dependencies (3)"]
        P2["<b>📦&nbsp;Farm.Business.csproj</b><br/><small>net9.0</small>"]
        P5["<b>📦&nbsp;Farm.Data.InMemory.csproj</b><br/><small>net9.0</small>"]
        P3["<b>📦&nbsp;Farm.Data.csproj</b><br/><small>net9.0</small>"]
        click P2 "../projects/Farm.Business.md"
        click P5 "../projects/Farm.Data.InMemory.md"
        click P3 "../projects/Farm.Data.md"
    end
    P1 --> MAIN
    MAIN --> P2
    MAIN --> P5
    MAIN --> P3

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 138 |  |
| ***Total APIs Analyzed*** | ***138*** |  |

