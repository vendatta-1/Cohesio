# Shared Building Blocks Architecture

**Document ID:** COH-ARCH-SHARED-BUILDING-BLOCKS  
**Version:** 0.1  
**Status:** Architecture Baseline  
**System:** Cohesio  
**Scope:** All Cohesio modules and the API Host

---

## 1. Purpose

This document defines the shared technical and architectural foundations used across Cohesio.

Its purpose is to establish consistent engineering conventions without coupling independent business modules or creating a centralized business domain.

The shared building blocks provide reusable abstractions and implementations for:

- Entity identity and aggregate modeling.
- Entity auditing and actor identification.
- Domain events and event dispatching.
- Application result contracts.
- Error handling and exception foundations.
- Cross-cutting application behaviors.
- Persistence and infrastructure interceptors.
- HTTP error handling and presentation concerns.

These building blocks are solution-level projects initially. They are not independent business modules.

---

## 2. Architectural Principles

The following principles govern the design.

### 2.1 Reuse Without Business Coupling

Shared building blocks contain genuinely reusable technical abstractions.

They must not contain business rules belonging to individual modules.

Examples:

- `BaseEntity<TId>` belongs in shared Domain building blocks.
- `Result<T>` belongs in shared Application building blocks.
- EF Core auditing interceptors belong in shared Infrastructure building blocks.
- `CourseNotPublishedException` belongs to Catalog.
- Enrollment-specific errors belong to the module that owns enrollment.

### 2.2 Dependency Direction

Dependencies must point inward toward abstractions and domain concepts.

Shared building blocks must never reference business modules.

### 2.3 Explicit Contracts

Cross-module communication must use explicit contracts.

Modules must not directly access another module's internal entities, repositories, or domain-event collections.

### 2.4 Consistency Without Forced Uniformity

Common technical concerns should follow shared conventions.

However, business modules retain ownership of their domain models, business rules, error codes, and lifecycle decisions.

---

## 3. Solution Structure

The initial solution structure is:

```text
Cohesio.sln
│
├── src/
│   ├── BuildingBlocks/
│   │   ├── Cohesio.BuildingBlocks.Domain/
│   │   ├── Cohesio.BuildingBlocks.Application/
│   │   ├── Cohesio.BuildingBlocks.Infrastructure/
│   │   └── Cohesio.BuildingBlocks.Presentation/
│   │
│   ├── Modules/
│   │   ├── PlatformIAM/
│   │   ├── TenantIAM/
│   │   ├── AcademyIAM/
│   │   ├── People/
│   │   ├── Catalog/
│   │   ├── Offerings/
│   │   └── ...
│   │
│   └── Host/
│       └── Cohesio.Api/
│
└── tests/
    ├── BuildingBlocks/
    └── Modules/
```

Each module maintains its own Domain, Application, Infrastructure, and Presentation projects where applicable.

### 3.1 Project Distribution

| Project | Responsibilities |
|---|---|
| BuildingBlocks.Domain | Entities, aggregate roots, domain-event abstractions, shared domain primitives |
| BuildingBlocks.Application | Results, errors, application abstractions, pipeline behaviors |
| BuildingBlocks.Infrastructure | Persistence interceptors, auditing implementation, infrastructure integrations |
| BuildingBlocks.Presentation | HTTP error mapping, exception handling, endpoint and presentation abstractions |

### 3.2 Dependency Rules

- BuildingBlocks.Domain depends only on the BCL and minimal required abstractions.
- BuildingBlocks.Application may depend on BuildingBlocks.Domain.
- BuildingBlocks.Infrastructure may depend on BuildingBlocks.Domain and BuildingBlocks.Application.
- BuildingBlocks.Presentation may depend on BuildingBlocks.Application and required ASP.NET Core abstractions.
- Module.Domain depends on BuildingBlocks.Domain.
- Module.Application depends on its Domain and BuildingBlocks.Application.
- Module.Infrastructure depends on its Application, Domain, and BuildingBlocks.Infrastructure.
- Module.Presentation depends on its Application and BuildingBlocks.Presentation.
- API Host composes module Presentation projects and application infrastructure.

BuildingBlocks must never depend on a module.

### 3.3 Packaging Strategy

Initially, all BuildingBlocks projects are ordinary projects referenced directly inside Cohesio.sln.

They will not be distributed as NuGet packages in the initial implementation.

Future extraction into versioned NuGet packages is permitted if independent distribution, reuse across solutions, or independent release cycles justify it.

Project boundaries must remain clean enough to support future extraction.

---

## 4. Entity Foundation

### 4.1 BaseEntity

Every persisted domain entity must inherit from the shared `BaseEntity<TId>` foundation.

The base entity provides:

- Entity identity.
- Creation timestamp.
- Creation actor reference.
- Last modification timestamp.
- Last modification actor reference.

Conceptual structure:

```csharp
public abstract class BaseEntity<TId>
{
    public TId Id { get; protected set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public ActorReference? CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAtUtc { get; private set; }

    public ActorReference? ModifiedBy { get; private set; }
}
```

The exact constructors, ID generation strategy, equality semantics, and EF Core mapping conventions will be defined in the implementation standards.

### 4.2 AggregateRoot

An aggregate root inherits from `BaseEntity<TId>`.

It represents the consistency boundary of an aggregate and owns its domain-event collection.

```csharp
public abstract class AggregateRoot<TId> : BaseEntity<TId>
{
    // Owns and manages domain events.
}
```

Aggregate roots are responsible for:

- Enforcing aggregate invariants.
- Controlling modifications to their internal state.
- Protecting consistency within their aggregate boundary.
- Raising domain events when meaningful domain facts occur.

### 4.3 Child Entities

Child entities may inherit from `BaseEntity<TId>` to receive identity and auditing support.

They do not independently own aggregate event collections.

Changes to child entities must respect the owning aggregate's invariants.

### 4.4 Value Objects

Value Objects:

- Do not inherit from BaseEntity.
- Have no independent entity identity.
- Represent domain concepts through their values.
- Should be immutable whenever practical.

### 4.5 Excluded Concerns

The following properties do not belong universally in BaseEntity:

- `IsDeleted`: deletion and archival policies vary by entity.
- `TenantId` or `AcademyId`: ownership is domain-specific.
- `RowVersion`: concurrency strategy varies by persistence provider and entity.

These concerns must be modeled where appropriate.

---

## 5. Actor Reference and Auditing

### 5.1 Actor Reference

Cohesio has three independent identity contexts:

1. Platform IAM.
2. Tenant Administration IAM.
3. Academy IAM.

A bare user ID is insufficient to identify an actor reliably across these contexts.

The shared foundation therefore defines an immutable Actor Reference.

Conceptual structure:

```csharp
public sealed record ActorReference(
    Guid ActorId,
    ActorType ActorType,
    IdentityContext IdentityContext,
    Guid? ContextId
);
```

### 5.2 Actor Types

The initial actor types are:

- Human
- System
- Service

System-generated operations must be identifiable as system activity rather than being attributed to a human user.

### 5.3 Identity Contexts

The initial identity contexts are:

- Platform
- Tenant
- Academy

`ContextId` identifies the relevant Tenant or Academy when applicable.

For Platform actors, ContextId is null.

For Tenant and Academy actors, the corresponding context identifier must be provided.

### 5.4 Audit Metadata

Every persisted entity carries:

- `CreatedAtUtc`
- `CreatedBy`
- `ModifiedAtUtc`
- `ModifiedBy`

Timestamps use `DateTimeOffset` and UTC.

Creation metadata must be preserved when an existing entity is modified.

Modification metadata is updated whenever a persisted entity is changed.

The actor references may be nullable to support legacy data and controlled migration/import scenarios.

Normal application-created records must have an identifiable actor, including background and system operations.

### 5.5 Audit Implementation

The Domain layer must not depend on:

- ASP.NET Core HttpContext.
- EF Core.
- Authentication middleware.
- MediatR.

An application-level actor abstraction supplies the current actor context.

Infrastructure implements the persistence auditing mechanism through an EF Core `SaveChangesInterceptor` or an equivalent centralized persistence component.

The interceptor must:

1. Identify newly added entities.
2. Populate creation metadata.
3. Identify modified entities.
4. Preserve original creation metadata.
5. Populate modification metadata.
6. Use the current actor abstraction.
7. Reject or explicitly handle missing actor context according to the operation's execution policy.

### 5.6 Audit Trail Versus Audit Metadata

Entity audit metadata is not a complete audit trail.

Security-sensitive and business-critical actions require dedicated audit records.

Examples include:

- Permission and role assignment changes.
- Account suspension and reactivation.
- Academy suspension.
- Course publication and withdrawal.
- Financial transactions.
- Administrative and privileged operations.

Dedicated audit records must preserve the relevant actor, operation, target, timestamp, and appropriate contextual information.

---

## 6. Application Result Contract

Every Application use case must return a shared Result contract.

This applies to:

- Commands.
- Queries.
- Read operations.
- Write operations.
- Operations returning data.
- Operations without returned data.

No Application use case may bypass this convention by returning a raw DTO, entity, or primitive value.

### 6.1 Core Types

The initial shared types are:

```text
Result
Result<T>
Error
ErrorType
PagedResult<T>
```

### 6.2 Result Inheritance

`Result<T>` inherits from `Result`.

Both types share the same success/failure semantics.

```csharp
Task<Result> Handle(...);

Task<Result<T>> Handle(...);
```

The generic Result contains the successful operation payload.

### 6.3 Usage Examples

Operation without returned data:

```csharp
Task<Result> PublishCourseCommand(...);
```

Operation returning data:

```csharp
Task<Result<Guid>> CreateCourseCommand(...);
```

Query:

```csharp
Task<Result<CourseDetailsDto>> GetCourseDetailsQuery(...);
```

Paginated query:

```csharp
Task<Result<PagedResult<CourseDto>>> GetCoursesQuery(...);
```

### 6.4 Result Rules

- Results are immutable.
- Success and failure are created through explicit factory methods.
- Implicit conversions are prohibited.
- Null must not be used as a failure signal.
- Expected business failures use Results.
- Expected validation failures use Results.
- Unexpected technical failures remain exceptions.
- Result contracts must not expose internal domain entities.
- All errors have stable machine-readable codes.
- Pagination metadata is part of the successful payload.

### 6.5 Error Ownership

Shared Application building blocks provide the common Error abstraction and error classification mechanism.

Individual modules own their specific error codes and descriptions.

Examples:

```text
People.PersonNotFound
People.InvalidEmail
Catalog.CourseNotPublished
Catalog.CourseAlreadyPublished
Offerings.EnrollmentClosed
```

Module error codes must remain stable contracts.

### 6.6 HTTP Mapping

Application results must not depend on HTTP status codes.

Presentation owns centralized mapping between application errors and HTTP responses.

The API Host must provide consistent HTTP error handling across module endpoints.

The exact ErrorType taxonomy and HTTP mapping table will be finalized in the application result and error-handling standards.

---

## 7. Exception Architecture

Exceptions and Results serve different purposes.

### 7.1 Expected Outcomes

Expected operational and business outcomes should use Result contracts.

Examples:

- Validation failure.
- Entity not found.
- Duplicate operation.
- Business rule conflict.
- Unauthorized or forbidden operation.

### 7.2 Exceptional Conditions

Unexpected failures remain exceptions.

Examples:

- Database connectivity failures.
- Unexpected infrastructure failures.
- Serialization failures.
- Programming defects.
- Unrecoverable integration failures.

### 7.3 Exception Ownership

BuildingBlocks may provide shared exception abstractions and common technical exceptions.

Business-specific exceptions belong to their owning modules.

Modules must not place unrelated business exceptions into a shared global exception collection.

### 7.4 Exception Handling

The API Host and shared Presentation components provide centralized exception handling.

Unexpected exceptions must not expose internal implementation details or sensitive information to clients.

Errors must be logged with appropriate correlation and diagnostic information.

---

## 8. Domain Events

### 8.1 Definition

A domain event represents a meaningful fact that has already occurred inside a domain.

Examples:

- `CourseCreatedDomainEvent`
- `CoursePublishedDomainEvent`
- `StudentEnrolledDomainEvent`
- `InstructorAssignedDomainEvent`

### 8.2 Ownership

Only aggregate roots own domain-event collections.

An aggregate root provides controlled operations to:

- Add domain events.
- Retrieve pending domain events.
- Clear dispatched domain events.

Child entities must not independently publish events.

A child entity may participate in a domain operation that causes its aggregate root to raise an event.

### 8.3 Independence

Domain-event abstractions must not depend on:

- MediatR.
- EF Core.
- ASP.NET Core.
- Message brokers.
- External infrastructure services.

The Domain layer remains independent of event-dispatch implementation details.

---

## 9. Domain Events and Integration Events

These are separate concepts and must not be treated as interchangeable.

| Domain Events | Integration Events |
|---|---|
| Represent internal domain facts | Represent facts communicated outside the owning module |
| Owned by the originating domain | Defined as explicit integration contracts |
| Handled internally | Consumed by other modules or external systems |
| Not necessarily externally visible | Designed for reliable delivery |

### 9.1 Domain Event Handling

Domain events are dispatched to internal handlers within the owning module.

Internal handlers must not directly publish integration messages to brokers or perform external side effects.

### 9.2 Integration Event Creation

When a domain event requires cross-module communication, the owning module translates it into an integration event.

Other modules consume the integration contract without accessing the originating module's internal domain model.

### 9.3 Examples

A course publication may produce:

```text
CoursePublishedDomainEvent
             │
             ▼
Internal domain handlers
             │
             ▼
CoursePublishedIntegrationEvent
             │
             ▼
Outbox
             │
             ▼
Other module consumers
```

Not every domain event must become an integration event.

The owning module decides which facts are relevant outside its boundary.

---

## 10. Transactional Event Dispatch

### 10.1 Agreed Dispatch Model

Internal domain events are dispatched before the database transaction commits.

Integration events are persisted through the Outbox in the same transaction as the originating aggregate changes.

The agreed lifecycle is:

```text
Application Use Case
        │
        ▼
Aggregate Behavior
        │
        ▼
Domain Events Collected
        │
        ▼
Unit of Work / SaveChanges
        │
        ▼
Begin Database Transaction
        │
        ▼
Collect Pending Domain Events
        │
        ▼
Dispatch Internal Domain Handlers
        │
        ▼
Translate Relevant Events
        │
        ▼
Persist Aggregate Changes
        │
        ▼
Persist Outbox Messages
        │
        ▼
Commit Transaction
        │
        ▼
Background Outbox Dispatcher
        │
        ▼
Integration Event Consumers
```

### 10.2 Transaction Guarantees

The originating aggregate changes and corresponding Outbox messages must commit atomically.

If an internal domain handler fails, the transaction must not commit partially.

If the transaction fails, the aggregate changes and Outbox messages must roll back together.

### 10.3 Internal Handler Restrictions

Internal domain-event handlers:

- Must not send emails directly.
- Must not call external HTTP services.
- Must not publish directly to message brokers.
- Must participate in the intended Unit of Work.
- Must not create uncontrolled recursive event-dispatch chains.

Handlers that modify additional aggregates must participate in the same transaction and Unit of Work where required by the operation.

Event-dispatch loop prevention and handler ordering must be explicitly addressed in implementation standards.

### 10.4 Unit of Work

The persistence and Unit of Work implementation is responsible for coordinating:

- Aggregate persistence.
- Domain-event collection.
- Internal domain-event dispatch.
- Integration-event translation.
- Outbox persistence.
- Transaction commit or rollback.

The precise implementation may use EF Core interception and explicit application-level abstractions.

---

## 11. Outbox and Inbox

### 11.1 Outbox

The Outbox guarantees reliable integration-event delivery after a successful database transaction.

It must support:

- Durable message persistence.
- Background dispatch.
- Retry policies.
- Delivery status tracking.
- Duplicate-safe processing.
- Failure handling.
- Dead-letter handling.
- Operational reconciliation.

The Outbox dispatcher must not run as an uncoordinated part of the originating business operation.

### 11.2 Inbox

Consumers must use Inbox or equivalent idempotency mechanisms where duplicate delivery is possible.

The consumer must be able to identify an already-processed message and avoid repeating its business effect.

### 11.3 Delivery Semantics

The architecture assumes at-least-once message delivery.

Consumers must not assume exactly-once delivery.

Idempotency is required at the appropriate consumer boundary.

---

## 12. Cross-Cutting Components

Cross-cutting concerns must be implemented using the mechanism appropriate to their execution scope.

| Mechanism | Responsibility |
|---|---|
| Middleware | HTTP request/response pipeline |
| Endpoint filters | Endpoint-specific request processing |
| Application pipeline behaviors | Application use-case execution |
| EF Core interceptors | Persistence lifecycle concerns |
| Domain services | Domain behavior that does not naturally belong to one entity |
| Domain-event handlers | Reactions to internal domain facts |
| Background workers | Asynchronous infrastructure processing |

These mechanisms are not interchangeable.

### 12.1 Application Pipeline Behaviors

Shared Application building blocks may provide reusable pipeline behaviors for:

- Validation.
- Logging and diagnostics.
- Performance monitoring.
- Authorization integration where appropriate.
- Transaction coordination where appropriate.

A behavior must not silently change the business semantics of a use case.

### 12.2 Filters and Middleware

Shared Presentation building blocks provide reusable HTTP concerns.

Module-specific endpoint behavior remains owned by module Presentation projects.

### 12.3 Interceptors

Shared Infrastructure provides reusable persistence interceptors.

Interceptors must not introduce business-module dependencies or bypass aggregate invariants.

---

## 13. Testing Requirements

Shared building blocks require dedicated tests because defects in these components can affect every module.

### 13.1 Domain Foundation Tests

Verify:

- Entity identity behavior.
- Aggregate root event ownership.
- Event collection and clearing.
- Audit metadata encapsulation.
- Value Object equality and immutability conventions.

### 13.2 Result Tests

Verify:

- Success and failure states.
- Generic and non-generic behavior.
- Error preservation.
- Immutability.
- Factory-method invariants.
- Pagination metadata behavior.

### 13.3 Auditing Tests

Verify:

- Creation metadata is populated.
- Modification metadata is populated.
- Creation metadata is preserved on updates.
- Actor references preserve identity context.
- System and service actors are identifiable.
- Missing actor context is handled according to policy.
- UTC timestamps are consistently stored.

### 13.4 Event and Transaction Tests

Verify:

- Domain events are collected by aggregate roots.
- Internal handlers execute before commit.
- Handler failures prevent transaction commit.
- Aggregate changes and Outbox messages are atomic.
- Outbox dispatch retries failures.
- Duplicate messages do not repeat consumer effects.
- Recursive event-dispatch scenarios are controlled.

### 13.5 Integration Tests

Verify that shared infrastructure behaves consistently across representative modules and persistence configurations.

---

## 14. Architectural Constraints

The following constraints are mandatory:

1. Shared BuildingBlocks must not contain business-module entities or business rules.
2. Shared BuildingBlocks must not reference individual modules.
3. Every persisted domain entity inherits from BaseEntity.
4. Only aggregate roots own domain-event collections.
5. Value Objects do not inherit from BaseEntity.
6. Every Application use case returns Result or Result<T>.
7. Expected business outcomes are represented by Results.
8. Unexpected technical failures remain exceptions.
9. Actor identity must preserve its identity context.
10. Entity audit metadata is not a replacement for dedicated audit records.
11. Domain events and integration events remain separate.
12. Internal domain-event handlers must not perform external side effects.
13. Outbox messages commit atomically with originating aggregate changes.
14. Cross-module communication uses explicit contracts.
15. Shared infrastructure must not bypass module-owned business rules.

---

## 15. Decisions and Future Specifications

This document establishes the architectural baseline.

The following implementation details require dedicated engineering standards or Architecture Decision Records:

- Exact Result and Error API, including ErrorType classification.
- Exact exception hierarchy and module-specific conventions.
- BaseEntity constructors, ID generation, and equality semantics.
- Actor abstraction and execution-context propagation.
- EF Core audit interceptor implementation and mapping.
- Domain-event dispatcher implementation.
- Domain-event ordering and recursive dispatch prevention.
- Unit of Work transaction implementation.
- Outbox and Inbox schemas and operational lifecycle.
- Pipeline behavior ordering and registration.
- Shared BuildingBlocks testing conventions.

These specifications must remain consistent with the decisions recorded here.

---

## 16. Architectural Outcome

Cohesio adopts a shared Building Blocks foundation implemented as ordinary solution projects.

The foundation standardizes identity, auditing, results, errors, domain events, persistence integration, and cross-cutting execution without centralizing business ownership.

Every module remains responsible for its own domain model, business invariants, lifecycle, and integration contracts.

This architecture provides consistency across the modular monolith while preserving module independence and allowing future extraction of shared components when justified.
