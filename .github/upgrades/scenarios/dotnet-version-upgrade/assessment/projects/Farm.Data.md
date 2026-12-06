# Farm.Data\Farm.Data.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net9.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 0
- **Dependants**: 4
- **Number of Files**: 11
- **Number of Files with Incidents**: 1
- **Lines of Code**: 154
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

## Related Projects

**Depended on by (4)** — projects that reference this one:

- [C:\Projects\Agri\backend\Farm.Api\Farm.Api.csproj](../projects/Farm.Api.md)
- [C:\Projects\Agri\backend\Farm.Business\Farm.Business.csproj](../projects/Farm.Business.md)
- [C:\Projects\Agri\backend\Farm.Data.InMemory\Farm.Data.InMemory.csproj](../projects/Farm.Data.InMemory.md)
- [C:\Projects\Agri\backend\Farm.Tests\Farm.Tests.csproj](../projects/Farm.Tests.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (4)"]
        P1["<b>📦&nbsp;Farm.Tests.csproj</b><br/><small>net9.0</small>"]
        P2["<b>📦&nbsp;Farm.Business.csproj</b><br/><small>net9.0</small>"]
        P4["<b>📦&nbsp;Farm.Api.csproj</b><br/><small>net9.0</small>"]
        P5["<b>📦&nbsp;Farm.Data.InMemory.csproj</b><br/><small>net9.0</small>"]
        click P1 "../projects/Farm.Tests.md"
        click P2 "../projects/Farm.Business.md"
        click P4 "../projects/Farm.Api.md"
        click P5 "../projects/Farm.Data.InMemory.md"
    end
    subgraph current["Farm.Data.csproj"]
        MAIN["<b>📦&nbsp;Farm.Data.csproj</b><br/><small>net9.0</small>"]
        click MAIN "../projects/Farm.Data.md"
    end
    P1 --> MAIN
    P2 --> MAIN
    P4 --> MAIN
    P5 --> MAIN

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 217 |  |
| ***Total APIs Analyzed*** | ***217*** |  |

