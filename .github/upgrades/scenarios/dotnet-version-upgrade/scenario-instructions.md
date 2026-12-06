# .NET Version Upgrade

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: .NET 10 (LTS)

## Source Control
- **Source Branch**: main
- **Working Branch**: upgrade-dotnet-10
- **Commit Strategy**: After Each Task
- **Branch Sync**: Auto (Merge)

## Decisions
- **Upgrade Strategy**: All-at-Once
- **Unsupported Packages**: Resolve Inline
- **Unsupported API Handling**: Fix Inline
- **Test Coverage**: Skip generating pre-upgrade tests

## Upgrade Options

### Strategy
- Upgrade Strategy: All-at-Once

### Compatibility
- Unsupported Packages: Resolve Inline (1 incompatible package)
- Unsupported API Handling: Fix Inline

### Reliability
- Test Coverage: Skip

## Strategy
**Selected**: All-at-Once
**Rationale**: All five projects target net9.0 and are SDK-style; a single atomic upgrade is appropriate for this small modern .NET solution.

### Execution Constraints
- Upgrade all projects together; do not introduce dependency-tier sequencing.
- Verify .NET 10 SDK and `global.json` compatibility before the upgrade.
- Update project target frameworks and package references across the solution, then resolve build issues in one bounded pass.
- Run the whole-solution build and applicable existing test suite after the atomic changes build.
- Do not generate pre-upgrade test coverage; the confirmed selection is Skip.

## Planning Decision
- The All-at-Once strategy recommends **Single Commit at End**; the existing `## Source Control` field remains **After Each Task** and is preserved unchanged.
