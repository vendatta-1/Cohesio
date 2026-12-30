# Cohesio BuildingBlocks Changelog

**Document ID:** COH-ENG-BUILDINGBLOCKS-CHANGELOG  
**Maintained Under:** [Documentation Governance](../../00-governance/documentation-governance.md)

This changelog tracks technical changes made to `src/BuildingBlocks/Cohesio.BuildingBlocks.*`, explaining **what changed, why it changed, and how it was implemented**.

---

## v1.5 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Full Standalone 4-Layer Business Modules (`Tenancy`, `Billing`, `People`, `Catalog`, `Offerings`, `Learning`) & Per-Academy Data Plane Routing

### Added — Lean `AuditableGuidEntity` Base Class & EF Core Audit Overload (`Domain` + `Infrastructure`)
- **What:** Added `AuditableGuidEntity` (`Guid`-keyed entity implementing `IAuditableEntity` and `IHasDomainEvents` with cloned `ActorReference` audit metadata) and `AuditingModelBuilderExtensions.ConfigureAuditMetadata<TEntity>()` overload.
- **Why:** Allow mid-complexity business modules to inherit standard UTC auditing, actor tracking, and transactional domain-event collection without boilerplate strongly typed ID wrapper structs.

### Added — Per-Academy Data Plane Resolver & Cross-Module Read Contracts (`Application`)
- **What:** Added `IAcademyDatabaseResolver` under `Abstractions/Tenancy/` and `ITenantEntitlementChecker`, `IPeopleInstructorChecker`, `ICatalogVersionReader`, `IOfferingCohortReader`, and `EnrollableCohortSnapshot` under `Abstractions/Modules/`.
- **Why:** Keep all 6 business modules strictly decoupled with zero direct cross-module Infrastructure or Domain references while enforcing real cross-module invariants (entitlement limits, active instructor verification, published version immutability, and enrollable cohort capacity).

---

## v1.4 — 2026-12-30

- **Status:** Under Review
- **Triggered By:** Outbox & Inbox Standard Implementation, HTTP Idempotency Filter & Transactional Email Transport
- **Related Standard:** [Outbox & Inbox Implementation Standard](../../03-architecture/outbox-and-inbox-implementation-standard.md)
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **175 passed, 0 failed, 0 skipped**

### Added — Transactional Outbox & Inbox Infrastructure (`Application` + `Infrastructure`)
- **What:** Added `OutboxMessage`, `OutboxMessageStatus`, `IOutboxWriter`, `IOutboxMessageProcessor`, `OutboxDispatchOptions`, `InboxMessage`, `InboxMessageStatus`, `InboxAcquisitionStatus`, and `IInboxStore` in `Cohesio.BuildingBlocks.Application`, plus `OutboxMessageConfiguration`, `EfOutboxWriter<TContext>`, `OutboxProcessorService<TContext>`, `OutboxBackgroundWorker<TContext>`, `InboxMessageConfiguration`, `EfInboxStore<TContext>`, `MessagingModelBuilderExtensions.ConfigureOutboxAndInbox(schema)`, and `AddOutboxAndInbox<TContext>(...)` in `Cohesio.BuildingBlocks.Infrastructure`.
- **Why:** Provide every Cohesio module with atomic local persistence, lease-based batch claiming outside open DB transactions, exponential backoff retry with jitter, expired-lease crash recovery, dead-lettering, and `UNIQUE (consumer_name, message_id)` Inbox deduplication.
- **How:** Implemented strictly one type per file across `Abstractions/{Outbox,Inbox}/` and `Infrastructure/{Outbox,Inbox,Persistence}/`, verified by `OutboxAndInboxTests`.

### Added — Keyed Multi-Context Idempotency Store & Minimal API `IdempotencyEndpointFilter` (`Infrastructure` + `Presentation`)
- **What:** Added `AddKeyedIdempotencyStore<TContext>(IdempotencyScope)` in `Cohesio.BuildingBlocks.Infrastructure` and `IdempotencyEndpointFilter`, `StoredIdempotentHttpResponse`, `ReplayedIdempotentResult`, and `.WithIdempotency(...)` in `Cohesio.BuildingBlocks.Presentation`.
- **Why:** Allow multi-context hosts (Platform, Tenant, Academy) to route `Idempotency-Key` records to each context's isolated `DbContext`, replay completed `2xx` responses (`Idempotency-Replayed: true`), and reject payload mismatches with `409 Conflict` (`Idempotency.KeyConflict`).
- **How:** Verified by `IdempotencyEndpointFilterTests`.

### Added — Transactional SMTP Email Service (`Application` + `Infrastructure`)
- **What:** Added `EmailMessage`, `IEmailSender`, `SmtpEmailOptions`, `SmtpEmailSender`, and `AddSmtpEmailSender(...)`.
- **Why:** Provide a zero-external-dependency transactional email transport supporting both unauthenticated local Mailpit (`localhost:1025`) and authenticated TLS production SMTP gateways with multipart HTML + plain-text bodies.

---

## v1.3 — 2026-12-29

- **Status:** Under Review
- **Triggered By:** Full BuildingBlocks Completeness Audit & Real-Database Verification

### Added — DDD `ValueObject` Base Class & Fixed `Entity<TId>` Hashing (`Domain`)
- **What:** Added `ValueObject` abstract base class (`GetEqualityComponents()`, structural `Equals`, `GetHashCode`, `==`, `!=`), fixed `Entity<TId>.GetHashCode()` to include `Id` for persisted entities (`HashCode.Combine(GetType(), Id)`), and added `==` / `!=` operators on `Entity<TId>`.
- **Why:** Fulfill the documented Domain Value Object foundation (`building-blocks/README.md §3.1`) and eliminate O(n) hash collisions when storing distinct entities in sets or dictionaries.
- **How:** Created `Cohesio.BuildingBlocks.Domain/ValueObjects/ValueObject.cs` and updated `Entities/Entity.cs`.

### Fixed & Completed — EF Core Idempotency Materialization, Configuration & SHA-256 Hasher (`Application` + `Infrastructure`)
- **What:** Added private parameterless constructor to `IdempotencyRecord`, added `IdempotencyRequestHasher.ComputeSha256`, and added `IdempotencyRecordConfiguration` + `IdempotencyModelBuilderExtensions.ConfigureIdempotencyRecords(schema)`.
- **Why:** EF Core could not materialize `IdempotencyRecord` without a parameterless constructor (since its public constructor requires `IClock`), and modules lacked a standard EF Core configuration enforcing the composite unique index on `(Key, Scope, ScopeId, OperationName)`.
- **How:** Updated `IdempotencyRecord.cs`, added `IdempotencyRequestHasher.cs`, `IdempotencyRecordConfiguration.cs`, `IdempotencyModelBuilderExtensions.cs`, and end-to-end `IdempotencyStoreTests`.

### Fixed — `AuditingSaveChangesInterceptor` Public/System Workflow Support (`Infrastructure`)
- **What:** Updated `AuditingSaveChangesInterceptor` to allow saving `Added`/`Modified` entities whose Domain methods already explicitly populated UTC audit metadata (such as public student self-registration or email verification using a `System` actor) even when `ICurrentActor.Actor` is `null`, while continuing to fail closed if audit metadata is missing.
- **Why:** Prevents runtime `InvalidOperationException` on legitimate unauthenticated public endpoints while preserving strict fail-closed auditing guarantees.
- **How:** Checked `CreatedAtUtc`/`CreatedBy` and `ModifiedAtUtc`/`ModifiedBy` before demanding a non-null `ICurrentActor.Actor`, verified by `IdempotencyStoreTests`.

### Enhanced — Validation Behaviors, Application DI Entry Point & Presentation Mapping (`Application` + `Presentation`)
- **What:** Added `AddBuildingBlocksApplication(...)` (`Cohesio.BuildingBlocks.Application/DependencyInjection.cs`) registering `PaginationRequestValidator`, `PerformanceOptions`, and `AddBuildingBlocksPipelineBehaviors(...)`; split `ErrorValidationCode` and `ErrorValidationCodes` into dedicated single-type files; added zero-allocation fast-path when no FluentValidation validators are registered; added `ResultHttpMapper.ToAcceptedOrProblem()` (`202 Accepted`) and standardized `"code"` alongside `"errorCode"`; and added `IdempotencyHeaders.IdempotencyKey`.
- **Why:** Enforce strict one-type-per-file conventions, remove per-request validator allocation overhead, and align `ProblemDetails` extensions with `GlobalExceptionHandler` and Cohesio API contracts.
- **How:** Updated `ValidationBehavior.cs`, `ValidationBehaviorOfResult.cs`, `ResultHttpMapper.cs`, and added `ErrorValidationCode.cs`, `ErrorValidationCodes.cs`, and `IdempotencyHeaders.cs`.

---

## v1.2 — 2026-12-29

- **Status:** Under Review
- **Triggered By:** `Cohesio.Api` Host Composition, Real Redis Caching & HTTP Pipeline Standardization

### Added — Distributed Caching Abstraction & Resilient Redis Service (`Application` + `Infrastructure`)
- **What:** Added `ICacheService` + `CacheEntryOptions` in `Cohesio.BuildingBlocks.Application/Abstractions/Caching/` and `RedisCacheService` in `Cohesio.BuildingBlocks.Infrastructure/Caching/`, automatically registered by `AddRedisCache(...)`.
- **Why:** Provide a typed, fail-open distributed caching contract backed by Redis (`redis:7.4-alpine`) for transient read caching while keeping durable auth/idempotency storage strictly in PostgreSQL.
- **How:** Wrapped `IDistributedCache` with `System.Text.Json`, `GetOrCreateAsync<T>`, and resilient catch-and-log fallback on cache outages.

### Added — Closed MediatR Pipeline Behavior Registration (`Application`)
- **What:** Added `MediatRBehaviorRegistration.AddBuildingBlocksPipelineBehaviors(params Assembly[])`.
- **Why:** BuildingBlocks behaviors target `IPipelineBehavior<TRequest, Result>` and `IPipelineBehavior<TRequest, Result<TResponse>>` (constrained closed response wrappers), which cannot be registered directly as open `IPipelineBehavior<,>` in Microsoft DI.
- **How:** Scans module assemblies for concrete `IRequest<Result>` and `IRequest<Result<T>>` types and registers closed `LoggingBehavior`, `PerformanceBehavior`, and `ValidationBehavior` pipelines in order.

### Added — Global Exception Handler, Correlation ID Middleware & Reusable Endpoint Filters (`Presentation`)
- **What:** Added `GlobalExceptionHandler` (`IExceptionHandler`), `CorrelationIdMiddleware` (`X-Correlation-Id`, `X-Request-Id`), `RequestLoggingEndpointFilter`, `TenantContextHeaderEndpointFilter`, and `AddBuildingBlocksPresentation()` / `UseBuildingBlocksPresentation()`.
- **Why:** Centralize RFC 7807 `ProblemDetails` error translation (never leaking stack traces or internal errors), end-to-end request correlation, and reusable Minimal API endpoint filters across all modules.
- **How:** Placed shared HTTP pipeline components under `src/BuildingBlocks/Cohesio.BuildingBlocks.Presentation/{Exceptions,Middleware,Filters}/` and verified with unit tests.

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
