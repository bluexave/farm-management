## Detected Hints

### hint: multi-project-dependency-ordering
- **Status**: resolved
- **Priority**: MUST
- **Evidence**: The task covers five connected projects and a multi-project TFM/package migration. The hint recommends dependency-tier sequencing, but the selected All-at-Once strategy in `scenario-instructions.md` explicitly requires one atomic upgrade and the task says not to sequence by dependency tier.
- **Detected**: 2026-12-06, during task `02-upgrade-all-projects` breakdown assessment

### hint: test-project-lifecycle
- **Status**: resolved
- **Priority**: MUST
- **Evidence**: `Farm.Tests` references projects in scope, so its framework/package changes and validation stay with the same upgrade. There is one test project, no project move, and no separate test-work requirement that warrants another task.
- **Detected**: 2026-12-06, during task `02-upgrade-all-projects` breakdown assessment

## Breakdown Decisions

### task: 02-upgrade-all-projects
- Not broken down: the selected All-at-Once constraint requires all five projects to be upgraded together; dependency-tier subtasks would violate it. No matching forwarded skill provided additional breakdown hints.
