# Dependency and Package Management Standard

**Status:** Accepted baseline

## 1. Purpose

Define approved infrastructure libraries, package-management practices, dependency ownership and deferred technologies.

The goal is a maintainable modular monolith with a controlled dependency surface.

## 2. Core package baseline

| Concern | Technology | Decision |
|---|---|---|
| Runtime | .NET 10 | Required |
| ORM | EF Core 10 | Required |
| PostgreSQL provider | Npgsql EF Core 10 | Required |
| CQRS mediator | Mediator | Selected |
| Validation | FluentValidation | Selected |
| Authentication accounts | ASP.NET Core Identity | Selected |
| OAuth2/OIDC server | OpenIddict | Selected |
| API OpenAPI | Microsoft.AspNetCore.OpenApi | Selected |
| API documentation UI | Scalar | Selected |
| Logging abstraction | Microsoft.Extensions.Logging | Required |
| Observability | OpenTelemetry | Selected |
| Testing | xUnit v3 | Selected |
| Database integration tests | Testcontainers PostgreSQL | Selected |
| Containers | Docker Compose | Selected |

Package versions must be centrally managed through `Directory.Packages.props`.

## 3. Mediator selection

Use the source-generator-based `Mediator` library rather than introducing a new MediatR dependency.

Reasons:
- Source-generated dispatch.
- Pipeline behavior support.
- Similar request/handler programming model.
- MIT-licensed distribution.
- Avoids adopting a new commercial-license dependency for this baseline.

This decision clarifies the earlier generic reference to MediatR in the cross-cutting execution standard. The selected implementation technology is Mediator.

Domain projects must not reference Mediator or any other dispatch framework.

Application handlers and pipeline behaviors may use the selected library.

## 4. Validation

Use FluentValidation for Application request validation.

Rules:
- Validators belong with the relevant Application feature or module.
- Validation failures become standardized `Result` validation errors.
- Validation must not replace Domain invariants.
- Validation must not replace authorization.
- Validators must not perform external side effects.
- Asynchronous validation must honor cancellation.

## 5. Mapping

Manual mapping is the default.

Do not introduce AutoMapper or Mapster as mandatory dependencies.

Mapping code should be explicit and located close to the Application feature or dedicated mapping component.

A mapping library may be proposed later if repetitive mapping becomes a demonstrated maintenance problem. Any proposal must include licensing, performance, debugging and source-generation considerations.

## 6. Authentication and security packages

Use:
- ASP.NET Core Identity and its EF Core integration.
- OpenIddict server and validation components as required by the selected deployment model.
- ASP.NET Core authentication and authorization middleware.
- ASP.NET Core Data Protection.
- ASP.NET Core rate-limiting middleware.

Google and GitHub external login handlers are included in the security design. Their provider-specific packages and configuration must be reviewed during implementation.

Do not implement a custom OAuth2/OIDC protocol server or custom password hashing.

## 7. Data access

EF Core is the default data-access technology.

Dapper is deferred. It may be introduced for a measured, query-specific performance requirement.

Repositories and Unit of Work must respect module boundaries. A module must not access another module's internal tables through its own DbContext.

## 8. Outbox, Inbox and messaging

Use PostgreSQL-backed Outbox and Inbox persistence.

Use hosted BackgroundService workers initially for:
- Outbox dispatch.
- Inbox processing where asynchronous processing is required.
- Retry scheduling and recovery scans.
- Operational reconciliation tasks.

Do not introduce RabbitMQ or MassTransit in the initial baseline.

The Outbox/Inbox design remains transport-independent so a broker can be added later without changing Domain contracts.

## 9. Background scheduling decision

Do not add Quartz.NET or Hangfire initially.

Use `BackgroundService` for continuous polling and simple operational workers.

Introduce Quartz.NET if Cohesio needs:
- Persistent recurring schedules.
- Calendar-based schedules.
- Misfire handling.
- Complex trigger management.

Consider Hangfire if Cohesio needs:
- Persistent application job management.
- Operational job dashboard.
- User-visible job administration.
- A general-purpose durable job execution model.

Quartz and Hangfire are alternatives for different scheduling needs. Do not install both by default.

Neither replaces the application-owned Outbox or Inbox.

## 10. Caching and distributed infrastructure

Redis is deferred.

Introduce Redis only for a documented use case such as:
- Distributed cache.
- Cross-instance rate-limit coordination.
- Distributed coordination or locks where justified.
- High-throughput ephemeral data.

Do not use Redis as the source of truth for identity, authorization assignments, enrollment, or Outbox records.

RabbitMQ is deferred until asynchronous broker-based distribution or independent consumer scaling is required.

## 11. Logging and observability

Use Microsoft.Extensions.Logging with structured log properties.

Use OpenTelemetry for traces, metrics and log integration where supported.

Seq may be used as an optional development or operational backend. It is not a mandatory application dependency.

Avoid logging secrets, passwords, tokens, provider authorization codes or sensitive personal data.

## 12. API documentation

Use ASP.NET Core OpenAPI generation.

Use Scalar for interactive API documentation where appropriate.

OpenAPI descriptions must not expose internal implementation types or sensitive operational endpoints.

## 13. Testing dependencies

Use:
- xUnit v3.
- Microsoft.AspNetCore.Mvc.Testing.
- Testcontainers PostgreSQL.
- Appropriate test assertion libraries where justified.
- WireMock.Net or equivalent only when external HTTP dependency simulation is needed.

Use real PostgreSQL for persistence integration tests. Do not rely exclusively on EF Core InMemory for relational behavior.

## 14. Deferred dependency register

| Technology | Status | Reconsider when |
|---|---|---|
| Redis | Deferred | Shared cache or distributed coordination needed |
| RabbitMQ | Deferred | Broker-based integration required |
| MassTransit | Deferred | Broker abstraction and consumer infrastructure required |
| Quartz.NET | Deferred | Complex persistent scheduling required |
| Hangfire | Deferred | Persistent job dashboard/management required |
| Dapper | Deferred | Profiling demonstrates a query bottleneck |
| AutoMapper / Mapster | Deferred | Mapping complexity justifies it |
| Serilog | Optional | Built-in logging needs additional sinks or enrichers |
| Separate Worker Host | Deferred | Worker scaling or isolation requires it |

## 15. Package governance

Every dependency must have:
- A documented purpose.
- A maintained and supported release.
- A reviewed license.
- A known transitive dependency impact.
- A security vulnerability monitoring path.

Use:
- `Directory.Packages.props` for central package versions.
- `Directory.Build.props` for shared compiler and build settings.
- `global.json` for SDK selection.
- NuGet lock files where deterministic restore is required.
- Dependabot or an equivalent reviewed update process.

Do not update all packages blindly. Updates must pass restore, build and test gates.

## 16. Licensing and supply-chain security

Before production:
- Review direct and transitive package licenses.
- Generate a Software Bill of Materials (SBOM).
- Scan for known vulnerable packages.
- Review package provenance where available.
- Avoid abandoned or unmaintained packages.
- Record exceptions to approved package policy.

## 17. Related standards

- Runtime, Framework and Language Standard
- BuildingBlocks Implementation and Dependency Standard
- Outbox and Inbox Implementation Standard
- API Authentication and Security Standard
- Testing Infrastructure and Quality Standard
