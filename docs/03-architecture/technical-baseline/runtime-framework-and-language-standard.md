# Runtime, Framework and Language Standard

**Status:** Accepted baseline  
**Applies to:** All Cohesio services, modules, workers and supporting applications.

## 1. Purpose

Define the supported runtime and language baseline for Cohesio. All projects must use compatible, supported versions and must not independently select framework versions.

## 2. Runtime baseline

| Component | Standard |
|---|---|
| .NET | .NET 10 LTS |
| Target Framework | `net10.0` |
| C# | C# 14 |
| ASP.NET Core | ASP.NET Core 10 |
| Entity Framework Core | EF Core 10 |
| Database | PostgreSQL 18 |
| PostgreSQL provider | Npgsql EF Core provider 10.x |

.NET 10 is selected as the LTS baseline. The project must remain on supported servicing patches. Major runtime upgrades require a planned compatibility review.

PostgreSQL patch releases may be updated routinely. PostgreSQL major-version upgrades require migration, compatibility and recovery planning.

## 3. SDK selection

The repository must contain a `global.json` file pinning the approved .NET SDK feature band.

SDK selection must:
- Be consistent across developer machines and CI.
- Use a supported .NET 10 SDK.
- Permit approved servicing updates within the selected feature band.
- Be updated through a reviewed repository change.

Do not pin an obsolete patch indefinitely.

## 4. Language rules

Use modern C# features where they improve correctness and clarity.

Preferred practices:
- Nullable reference types enabled.
- Implicit usings enabled where appropriate.
- File-scoped namespaces.
- Readonly record structs for strongly typed Guid IDs.
- Records for immutable data contracts and value-oriented models.
- Pattern matching where it improves readability.
- Async APIs for I/O-bound operations.
- CancellationToken propagation through asynchronous application and infrastructure operations.
- Explicit UTC timestamps using DateTimeOffset.
- No `async void` except framework-required event handlers.

Avoid:
- Unnecessary reflection.
- Unbounded static mutable state.
- Hidden service-locator patterns.
- Business rules inside controllers or endpoint definitions.
- Framework dependencies in Domain projects.
- Broad catch-and-ignore exception handling.

## 5. Nullable reference types

Nullable reference types must be enabled for all production projects.

Warnings should be treated as errors in CI after the initial baseline is clean.

Do not suppress warnings globally. Any suppression must be local and justified.

## 6. Project target consistency

All Cohesio production projects target `net10.0`.

Projects must not silently mix runtime targets. Tooling projects may use a different target only when a documented compatibility requirement exists.

## 7. Framework upgrade policy

For every major upgrade:
1. Review the official support lifecycle.
2. Review framework and provider compatibility.
3. Review third-party package compatibility and licenses.
4. Run the full test suite.
5. Validate migrations and database compatibility.
6. Update Docker images and CI SDK configuration.
7. Document breaking changes and rollback considerations.

Monthly servicing updates should be applied promptly after CI and compatibility checks.

## 8. Architecture compatibility

The runtime baseline does not change Cohesio's modular monolith architecture.

- One API Host initially.
- Modules retain their own Domain, Application, Infrastructure and Presentation projects.
- BuildingBlocks remain ordinary solution projects.
- Background workers initially execute in the API Host.
- Separate worker deployment remains a future operational option.

## 9. Enforcement

CI must verify:
- SDK availability.
- Target framework consistency.
- Restore success.
- Build success.
- Nullable analysis.
- Formatting and analyzer rules.

## 10. Related standards

- Dependency and Package Management Standard
- Database and EF Core Persistence Standard
- BuildingBlocks Implementation and Dependency Standard
- CI/CD Build and Quality Gates Standard
