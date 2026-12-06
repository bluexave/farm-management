# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v10.0.

Detailed findings live alongside this file in `assessment/`. This page is the index: read it first, then open only the documents you need.

## Table of Contents

- [Executive Summary](#executive-summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Detailed Reports](#detailed-reports)
  - [Projects Relationship Graph](assessment/project-graph.md)
  - [Aggregate NuGet packages details](assessment/nuget/aggregate-packages.md)
  - [Most Frequent API Issues (complete list)](assessment/api-issues/most-frequent-api-issues.md)
  - [Project Details](#project-details)

## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 5 | All require upgrade |
| Total NuGet Packages | 46 | 8 need upgrade |
| Total Code Files | 31 |  |
| Total Code Files with Incidents | 8 |  |
| Total Lines of Code | 1058 |  |
| Total Number of Issues | 21 |  |
| Proposed Target Framework | net10.0 |  |
| Estimated LOC to modify | 7+ | at least 0.7% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Test Coverage | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [Farm.Api\Farm.Api.csproj](assessment/projects/Farm.Api.md) | net9.0 | 🟢 Low | — | 0 | 0 | 0 |  | AspNetCore, Sdk Style = True |
| [Farm.Business\Farm.Business.csproj](assessment/projects/Farm.Business.md) | net9.0 | 🟢 Low | 🧪 Recommended | 5 | 5 | 0 | 5+ | ClassLibrary, Sdk Style = True |
| [Farm.Data.InMemory\Farm.Data.InMemory.csproj](assessment/projects/Farm.Data.InMemory.md) | net9.0 | 🟢 Low | — | 1 | 0 | 0 |  | ClassLibrary, Sdk Style = True |
| [Farm.Data\Farm.Data.csproj](assessment/projects/Farm.Data.md) | net9.0 | 🟢 Low | — | 0 | 0 | 0 |  | ClassLibrary, Sdk Style = True |
| [Farm.Tests\Farm.Tests.csproj](assessment/projects/Farm.Tests.md) | net9.0 | 🟢 Low | — | 3 | 2 | 0 | 2+ | DotNetCoreApp, Sdk Style = True |

🧪 **Test Coverage** — projects risky enough to add behavior-locking tests before upgrading, to catch regressions the upgrade may introduce. Requires the **dotnet-test** plugin.

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 38 | 82.6% |
| ⚠️ Incompatible | 1 | 2.2% |
| 🔄 Upgrade Recommended | 7 | 15.2% |
| ***Total NuGet Packages*** | ***46*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 1 | High - Require code changes |
| 🟡 Source Incompatible | 4 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 2 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 1311 |  |
| ***Total APIs Analyzed*** | ***1318*** |  |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| M:System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(System.String,System.Byte[],System.Int32,System.Security.Cryptography.HashAlgorithmName,System.Int32) | 2 | 28.6% | Source Incompatible |
| T:System.Net.Http.HttpContent | 2 | 28.6% | Behavioral Change |
| T:System.Security.Cryptography.Rfc2898DeriveBytes | 2 | 28.6% | Source Incompatible |
| M:Microsoft.Extensions.DependencyInjection.OptionsConfigurationServiceCollectionExtensions.Configure''1(Microsoft.Extensions.DependencyInjection.IServiceCollection,Microsoft.Extensions.Configuration.IConfiguration) | 1 | 14.3% | Binary Incompatible |

The table above is the top 10. See [the complete list](assessment/api-issues/most-frequent-api-issues.md) for every affected API.

## Detailed Reports

- [Projects Relationship Graph](assessment/project-graph.md)
- [Aggregate NuGet packages details](assessment/nuget/aggregate-packages.md)
- [Most Frequent API Issues (complete list)](assessment/api-issues/most-frequent-api-issues.md)

### Project Details

- [Farm.Api\Farm.Api.csproj](assessment/projects/Farm.Api.md)
- [Farm.Business\Farm.Business.csproj](assessment/projects/Farm.Business.md)
- [Farm.Data.InMemory\Farm.Data.InMemory.csproj](assessment/projects/Farm.Data.InMemory.md)
- [Farm.Data\Farm.Data.csproj](assessment/projects/Farm.Data.md)
- [Farm.Tests\Farm.Tests.csproj](assessment/projects/Farm.Tests.md)


