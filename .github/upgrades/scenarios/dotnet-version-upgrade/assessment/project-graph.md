# Projects Relationship Graph

[← Back to the assessment index](../assessment.md)

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>📦&nbsp;Farm.Tests.csproj</b><br/><small>net9.0</small>"]
    P2["<b>📦&nbsp;Farm.Business.csproj</b><br/><small>net9.0</small>"]
    P3["<b>📦&nbsp;Farm.Data.csproj</b><br/><small>net9.0</small>"]
    P4["<b>📦&nbsp;Farm.Api.csproj</b><br/><small>net9.0</small>"]
    P5["<b>📦&nbsp;Farm.Data.InMemory.csproj</b><br/><small>net9.0</small>"]
    P1 --> P4
    P1 --> P2
    P1 --> P3
    P1 --> P5
    P2 --> P3
    P4 --> P2
    P4 --> P5
    P4 --> P3
    P5 --> P2
    P5 --> P3
    click P1 "projects/Farm.Tests.md"
    click P2 "projects/Farm.Business.md"
    click P3 "projects/Farm.Data.md"
    click P4 "projects/Farm.Api.md"
    click P5 "projects/Farm.Data.InMemory.md"

```

