# BuildingBlocks Implementation & Dependency Standard

**Status:** Proposed
**Scope:** Entire Cohesio solution

---

## 1. Purpose

This document defines the shared BuildingBlocks project structure and implementation responsibilities.

It establishes:

- Project ownership.
- Dependency direction.
- Shared abstractions.
- Shared implementations.
- Cross-cutting component placement.
- Module integration rules.
- Restrictions against shared-library misuse.
- Testing and evolution.

## 2. Architectural Decision

Cohesio will initially use ordinary projects inside the solution.

BuildingBlocks will not be distributed as separate NuGet packages during the initial implementation.

Direct project references provide:

- Simple local development.
- Easier debugging.
- One coordinated release lifecycle.
- No unnecessary package publishing.
- Clear dependency visibility.

Extraction into NuGet packages may be considered later if independent distribution or release cycles become necessary.

## 3. Project Structure

Recommended projects:

```text
src/
├── BuildingBlocks/
│   ├── Cohesio.BuildingBlocks.Domain/
│   ├── Cohesio.BuildingBlocks.Application/
│   ├── Cohesio.BuildingBlocks.Infrastructure/
│   └── Cohesio.BuildingBlocks.Presentation/
│
└── Modules/
    ├── Catalog/
    │   ├── Cohesio.Modules.Catalog.Domain/
    │   ├── Cohesio.Modules.Catalog.Application/
    │   ├── Cohesio.Modules.Catalog.Infrastructure/
    │   └── Cohesio.Modules.Catalog.Presentation/
    │
    ├── CourseOfferings/
    ├── Enrollment/
    ├── People/
    └── Tenancy/
```

Exact project names may follow the final solution naming convention.

## 4. Dependency Rules

Allowed dependencies:

```text
BuildingBlocks.Domain
    └── BCL / minimal abstractions

BuildingBlocks.Application
    └── BuildingBlocks.Domain

BuildingBlocks.Infrastructure
    ├── BuildingBlocks.Domain
    └── BuildingBlocks.Application

BuildingBlocks.Presentation
    └── BuildingBlocks.Application
```

Module dependencies:

```text
Module.Domain
    └── BuildingBlocks.Domain

Module.Application
    ├── Module.Domain
    └── BuildingBlocks.Application

Module.Infrastructure
    ├── Module.Domain
    ├── Module.Application
    └── BuildingBlocks.Infrastructure

Module.Presentation
    ├── Module.Application
    └── BuildingBlocks.Presentation
```

API Host composes module Presentation projects and required infrastructure registrations.

BuildingBlocks must never reference business modules.

A module must not reference another module's Domain or Infrastructure project.

Cross-module communication uses explicit Application contracts and Integration Events.

## 5. BuildingBlocks.Domain

Owns technology-independent shared domain abstractions.

Responsibilities include:

- Entity<TId>.
- BaseEntity<TId>.
- AggregateRoot<TId>.
- IStronglyTypedId.
- IDomainEvent.
- Shared ActorReference abstractions where genuinely domain-neutral.
- Shared domain primitives when used consistently across modules.

Must not contain:

- EF Core.
- MediatR.
- ASP.NET Core.
- Database repositories.
- HTTP contracts.
- Message broker implementations.
- Business entities owned by modules.

### 5.1 Entity<TId>

Provides:

- Strongly typed identity.
- Identity-based equality.
- Consistent entity equality semantics.

### 5.2 BaseEntity<TId>

Adds standardized audit metadata:

- CreatedAtUtc.
- CreatedBy.
- ModifiedAtUtc.
- ModifiedBy.

It must not force every entity to implement unrelated features such as soft deletion or tenancy ownership.

### 5.3 AggregateRoot<TId>

Extends BaseEntity and owns Domain Event collection.

Child entities must not independently become Aggregate Roots.

### 5.4 Strongly typed IDs

Use Guid-backed readonly record structs where meaningful.

Examples:

- PersonId.
- CourseId.
- CourseVersionId.
- AcademyId.
- CourseOfferingId.
- CohortId.

The shared interface must support consistent EF Core mapping without exposing raw Guid values throughout the Domain.

## 6. BuildingBlocks.Application

Owns shared Application abstractions and orchestration contracts.

Responsibilities include:

- Result.
- Result<T>.
- Error.
- ErrorType.
- ValidationError.
- PagedResult<T>.
- Repository contracts where genuinely shared.
- IUnitOfWork.
- ICurrentActor.
- IClock.
- Domain Event dispatch contracts.
- Integration Event translation abstractions.
- Idempotency abstractions.
- Application pipeline behaviors.
- Shared pagination contracts.

It may depend on MediatR initially for Application dispatch and pipeline behaviors.

Domain must not depend on MediatR.

BuildingBlocks.Application must not reference business modules.

## 7. BuildingBlocks.Infrastructure

Owns shared technical implementations.

Responsibilities include:

- EF Core base configurations.
- Strongly typed ID conversions.
- Audit interceptors.
- Concurrency infrastructure.
- Unit of Work implementation.
- Transaction management.
- Domain Event dispatcher implementation.
- Outbox persistence and dispatch infrastructure.
- Inbox persistence.
- Message serialization.
- Idempotency persistence where shared.
- Clock implementation.
- Current actor implementation adapters.
- Shared persistence helpers.

It may depend on:

- EF Core.
- Npgsql.
- MediatR integration where required.
- Approved messaging abstractions.
- Logging and observability libraries.

It must not reference business modules.

## 8. BuildingBlocks.Presentation

Owns shared HTTP-facing Application integration.

Responsibilities include:

- Result-to-HTTP mapping.
- Public response envelope.
- Validation response mapping.
- Problem Details integration.
- Endpoint conventions.
- Shared HTTP abstractions.
- Presentation-level authorization adapters where appropriate.

It may depend on ASP.NET Core.

It must not contain business endpoint implementations or module-specific authorization rules.

## 9. Cross-Cutting Component Placement

| Component | Owner |
|---|---|
| Entity and AggregateRoot | BuildingBlocks.Domain |
| BaseEntity and audit abstractions | BuildingBlocks.Domain |
| Domain Event contract | BuildingBlocks.Domain |
| Result and Error | BuildingBlocks.Application |
| IUnitOfWork | BuildingBlocks.Application |
| Pipeline behaviors | BuildingBlocks.Application |
| EF Core audit interceptor | BuildingBlocks.Infrastructure |
| Unit of Work implementation | BuildingBlocks.Infrastructure |
| Domain Event dispatcher | BuildingBlocks.Infrastructure |
| Outbox/Inbox implementation | BuildingBlocks.Infrastructure |
| HTTP response envelope | BuildingBlocks.Presentation |
| Result-to-HTTP mapping | BuildingBlocks.Presentation |
| Global exception handler | API Host / Presentation infrastructure |
| Business permissions | Owning module |
| Business entities | Owning module |
| Business errors | Owning module |
| Business repositories | Owning module |
| Business integration contracts | Owning module or explicit contract project |

## 10. Shared Versus Module-Specific Responsibility

BuildingBlocks must not become a dumping ground.

A component belongs in BuildingBlocks only when it is genuinely reusable across multiple modules and has a stable shared meaning.

Examples of appropriate shared components:

- Result.
- BaseEntity.
- AggregateRoot.
- IUnitOfWork.
- Audit interceptor.
- Outbox implementation.
- Common pagination model.

Examples that remain module-owned:

- Course.
- Enrollment.
- InstructorProfile.
- CourseOffering.
- Academy.
- Course-specific validation.
- Module-specific authorization policies.
- Business lifecycle rules.
- Business error catalogs.

Do not move a component into BuildingBlocks merely because multiple projects can technically reference it.

## 11. Shared Kernel and BuildingBlocks

These concepts are related but distinct.

### Shared Kernel

A Shared Kernel contains genuinely shared domain concepts and abstractions.

Example:

- Entity identity semantics.
- Aggregate Root abstraction.
- Strongly typed ID contract.

### BuildingBlocks

BuildingBlocks contains reusable technical and application infrastructure.

Example:

- Result handling.
- Unit of Work.
- Persistence interceptors.
- Outbox implementation.
- Pipeline behaviors.

A shared technical utility does not automatically become part of the Shared Kernel.

## 12. Dependency Injection

Each BuildingBlocks project should expose explicit service-registration methods where appropriate.

Examples:

- AddBuildingBlocksApplication.
- AddBuildingBlocksInfrastructure.
- AddBuildingBlocksPresentation.

Module projects expose their own registration methods.

The API Host composes them.

Do not use unrestricted assembly scanning that accidentally registers unrelated module components.

Registration must be deterministic and testable.

## 13. Configuration

Shared infrastructure must use validated configuration options.

Requirements:

- Fail fast for required missing configuration.
- Avoid hard-coded secrets.
- Support environment-specific configuration.
- Avoid module-specific configuration assumptions in generic infrastructure.
- Use explicit options types.
- Validate important configuration during startup.

## 14. Logging and Observability

Shared components should use common logging and tracing abstractions.

They must support:

- CorrelationId.
- TraceId.
- Module identity.
- Operation identity.
- Message identity where applicable.

They must not impose business-specific logging semantics on modules.

Sensitive data must be redacted.

## 15. Testing

Each BuildingBlocks project must have corresponding tests.

Recommended structure:

```text
tests/
└── BuildingBlocks/
    ├── Cohesio.BuildingBlocks.Domain.Tests/
    ├── Cohesio.BuildingBlocks.Application.Tests/
    ├── Cohesio.BuildingBlocks.Infrastructure.Tests/
    └── Cohesio.BuildingBlocks.Presentation.Tests/
```

Tests must verify:

- Entity equality.
- Strongly typed IDs.
- Audit behavior.
- Result contracts.
- Pipeline behavior.
- Unit of Work semantics.
- Domain Event dispatch.
- Outbox/Inbox correctness.
- Exception mapping.
- HTTP response consistency.
- Dependency boundaries.

## 16. Architecture Enforcement

Architecture tests must enforce:

- BuildingBlocks never references business modules.
- Domain does not reference Infrastructure.
- Domain does not reference ASP.NET Core.
- Domain does not reference MediatR.
- Application does not reference Infrastructure.
- Module Domain projects do not reference other module projects.
- Module Application projects use explicit external contracts.
- Presentation does not own business logic.
- API Host is the composition root.

Dependency violations must fail automated architecture tests.

## 17. Versioning and Future Extraction

BuildingBlocks initially evolves with the Cohesio solution.

Separate NuGet packaging may be introduced when:

- Independent release cycles are necessary.
- Multiple independent products consume the same components.
- Package versioning provides a meaningful operational benefit.
- Shared components have stable contracts.

Do not introduce package distribution solely for appearance or theoretical future flexibility.

## 18. Final Rules

1. BuildingBlocks consists of four ordinary solution projects initially.
2. BuildingBlocks.Domain contains shared domain abstractions.
3. BuildingBlocks.Application contains shared Application contracts and behaviors.
4. BuildingBlocks.Infrastructure contains technical implementations.
5. BuildingBlocks.Presentation contains reusable HTTP integration.
6. BuildingBlocks never depends on business modules.
7. Business rules remain in owning modules.
8. Cross-module communication uses explicit contracts.
9. Dependency direction is enforced automatically.
10. NuGet extraction is deferred until independently justified.
