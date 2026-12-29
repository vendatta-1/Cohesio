# Cohesio BuildingBlocks Changelog

**Document ID:** COH-ENG-BUILDINGBLOCKS-CHANGELOG  
**Maintained Under:** [Documentation Governance](../../00-governance/documentation-governance.md)

This changelog tracks technical changes made to `src/BuildingBlocks/Cohesio.BuildingBlocks.*`, explaining **what changed, why it changed, and how it was implemented**.

---

## v1.1 — 2026-12-29

- **Status:** Under Review
- **Triggered By:** IAM Module v1.0 Implementation & End-to-End Persistence Verification
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **159 passed, 0 failed**

### Fixed — EF Core Owned-Entity Reference Sharing in `BaseEntity<TId>` (`Domain`)
- **What:** Cloned `ActorReference` instances (`createdBy with { }` and `modifiedBy with { }`) inside `BaseEntity<TId>.SetCreatedAudit` and `SetModifiedAudit`.
- **Why:** When a single `ActorReference` object instance was passed to both `Create(..., actor)` and a subsequent state transition such as `Activate(..., actor)` within one EF Core unit of work, EF Core's `OwnsOne` change tracker threw `InvalidOperationException` because it tracks owned entity instances by CLR reference identity.
- **How:** Used C# record `with { }` non-destructive mutation in `src/BuildingBlocks/Cohesio.BuildingBlocks.Domain/Entities/BaseEntity.cs` to guarantee distinct CLR instances with identical value equality.

### Changed — Standard UTC Auditing Alignment & Domain Events Contract (`Domain`)
- **What:** Standardized `BaseEntity<TId>` and `IAuditableEntity` to `CreatedAtUtc` / `CreatedBy` / `ModifiedAtUtc` / `ModifiedBy`, removed implicit soft-delete properties from `BaseEntity<TId>`, and added `IHasDomainEvents` implemented by `AggregateRoot<TId>`.
- **Why:** Align with [Entity, Aggregate Root & Auditing Standard](../../03-architecture/entity-aggregate-auditing-standard.md) and enable generic non-typed domain-event collection in `UnitOfWork` without reflection hacks.
- **How:** Updated `BaseEntity.cs`, `AggregateRoot.cs`, `IAuditableEntity.cs`, and added `IHasDomainEvents.cs`.

### Added — Non-Generic Command Validation Behavior (`Application`)
- **What:** Added `ValidationBehavior<TRequest>` (`ValidationBehaviorOfResult.cs`) for `ICommand` requests returning non-generic `Result`.
- **Why:** The existing generic `ValidationBehavior<TRequest, TResponse>` only covered `ICommand<TResponse>` / `Result<TResponse>`, leaving void-style `ICommand` handlers without pipeline validation.
- **How:** Added `src/BuildingBlocks/Cohesio.BuildingBlocks.Application/Behaviors/ValidationBehaviorOfResult.cs`.

### Fixed — Infrastructure Auditing, Event Dispatch, `CurrentActor` & DI (`Infrastructure`)
- **What:** Hardened `DomainEventDispatcher`, `AuditingSaveChangesInterceptor`, `CurrentActor`, `UnitOfWork`, `AuditingModelBuilderExtensions`, and `DependencyInjection`.
- **Why:** Prevent runtime double-set crashes during `SaveChangesAsync`, ensure domain events dispatch by concrete runtime type, respect explicit actor scopes before HTTP claims, and avoid unkeyed DI resolution errors for `IClock`.
- **How:**
  - `DomainEventDispatcher`: Cached generic invokers keyed by `domainEvent.GetType()`.
  - `CurrentActor`: Checks `IActorContextAccessor.Actor` first, falling back to authenticated `HttpContext.User` claims (`ActorClaimTypes`).
  - `AuditingSaveChangesInterceptor`: Preserves existing `CreatedAtUtc`/`CreatedBy` set by Domain factories and removed implicit soft-delete hijacking.
  - `UnitOfWork`: Dispatches collected `IHasDomainEvents` transactionally with a max-depth re-entrancy guard.
  - `DependencyInjection`: Registered unkeyed `IClock` and `IDomainEventDispatcher`.

### Added — Centralized `Result` to RFC 7807 HTTP Mapper (`Presentation`)
- **What:** Added `<FrameworkReference Include="Microsoft.AspNetCore.App" />` and `ResultHttpMapper` (`ToOkOrProblem`, `ToCreatedOrProblem`, `ToNoContentOrProblem`).
- **Why:** Standardize HTTP status codes (`200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`, `500`) and RFC 7807 `ProblemDetails` payloads across all module Minimal API endpoints.
- **How:** Created `src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/Results/ResultHttpMapper.cs` and verified it in `Cohesio.BuildingBlocks.Presentation.Tests`.

---

## v1.0 — 2026-12-16

- **Status:** Initial Implementation Baseline
- Established `Cohesio.BuildingBlocks.{Domain,Application,Infrastructure,Presentation}` and initial engineering documentation under `docs/09-engineering/building-blocks/`.
