# Domain Events & Dispatch Standard

**Status:** Proposed
**Scope:** All Cohesio modules
**Owner:** Shared Engineering Architecture

---

## 1. Purpose

This document establishes the standard for defining, collecting, dispatching, and translating Domain Events throughout Cohesio.

It defines:

- Domain Event ownership.
- Aggregate event collection.
- Domain Event handlers.
- Dispatch lifecycle.
- Event ordering and recursion control.
- Integration Event translation.
- Transaction coordination.
- Failure behavior.
- Module boundaries.

The objective is to provide consistent event handling without coupling the Domain layer to infrastructure or messaging technologies.

## 2. Event Categories

Cohesio distinguishes three event categories.

### 2.1 Domain Events

Domain Events represent meaningful business facts that have occurred within a module's domain.

Examples:

- CoursePublished.
- CourseOfferingActivated.
- EnrollmentApproved.
- PersonArchived.
- AcademySuspended.

Characteristics:

- Immutable.
- Defined in the Domain layer.
- Raised by domain behavior.
- Collected by Aggregate Roots.
- Dispatched within the owning module.
- Independent of MediatR, EF Core, ASP.NET Core, and message brokers.

### 2.2 Integration Events

Integration Events communicate relevant facts across module or external-system boundaries.

Examples:

- CoursePublishedIntegrationEvent.
- CourseOfferingCancelledIntegrationEvent.
- AcademySuspendedIntegrationEvent.

Characteristics:

- Explicit integration contracts.
- Versioned.
- Serialized into Outbox messages.
- Published asynchronously.
- Consumed through Inbox/idempotency mechanisms.
- Never automatically generated from every Domain Event.

### 2.3 Application Notifications

Application Notifications represent application-level coordination or notifications.

They do not automatically represent business facts.

Examples:

- Request processing notifications.
- Internal workflow notifications.
- Application execution signals.

They must not be used as a substitute for Domain Events when a genuine domain fact exists.

## 3. Domain Event Contract

Domain Events implement a technology-independent interface.

Conceptual contract:

```csharp
public interface IDomainEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredAtUtc { get; }
}
```

A shared base record may provide the common metadata.

Example:

```csharp
public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTimeOffset OccurredAtUtc { get; } =
        DateTimeOffset.UtcNow;
}
```

Production implementation should use the shared clock abstraction rather than directly depending on system time.

Domain Events MUST:

- Be immutable.
- Contain the information required to understand the fact.
- Use strongly typed identifiers where appropriate.
- Avoid references to EF Core entities or tracked objects.
- Avoid storing mutable aggregate references.
- Avoid carrying credentials, tokens, or unnecessary personal data.

Example:

```csharp
public sealed record CourseOfferingPublishedDomainEvent(
    CourseOfferingId OfferingId,
    CourseId CourseId,
    CourseVersionId CourseVersionId
) : DomainEvent;
```

## 4. Aggregate Root Responsibilities

`AggregateRoot<TId>` owns its Domain Event collection.

It provides controlled operations:

- AddDomainEvent.
- GetDomainEvents.
- ClearDomainEvents.

Only Aggregate Roots own event collections.

Child entities may participate in aggregate behavior but do not independently dispatch events.

Conceptual implementation:

```csharp
public abstract class AggregateRoot<TId> : BaseEntity<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents =>
        _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _domainEvents.Add(domainEvent);
    }

    internal IReadOnlyList<IDomainEvent> GetDomainEvents()
        => _domainEvents.ToArray();

    internal void ClearDomainEvents()
        => _domainEvents.Clear();
}
```

The actual implementation must respect the accessibility and assembly boundaries established by BuildingBlocks.Domain.

Domain Event collection must not be publicly mutable.

## 5. Domain Event Ownership

A Domain Event belongs to the module whose domain raised it.

Examples:

| Event | Owner |
|---|---|
| CoursePublished | Catalog |
| CourseOfferingActivated | Course Offerings |
| EnrollmentApproved | Enrollment |
| PersonArchived | People |
| AcademySuspended | Tenancy |

A module may define multiple handlers for its events.

Another module must not directly register itself as an internal handler for a different module's Domain Event.

Cross-module communication uses Integration Events or explicit Application contracts.

## 6. Domain Event Handlers

Handlers are implemented in the Application layer.

They may:

- Execute internal business coordination.
- Load aggregates through repositories owned by the module.
- Modify additional aggregates in the same module.
- Raise additional Domain Events.
- Produce explicit Integration Event intents.
- Participate in the current Unit of Work.

They must not:

- Access another module's repositories or entities.
- Send emails or SMS directly.
- Call external HTTP services.
- Publish directly to a message broker.
- Perform untracked database operations.
- Commit an independent transaction.

Handlers must be deterministic where practical and safe to execute inside a local transaction.

## 7. Dispatch Architecture

The Domain layer defines events and collects them.

The Application layer defines event-handler contracts and coordinates dispatch.

BuildingBlocks.Infrastructure provides the implementation and integration with persistence.

MediatR may be used as the dispatch mechanism in Application, but Domain must not reference MediatR.

Replacing MediatR must not require rewriting Domain Events or Aggregate Roots.

## 8. Dispatch Lifecycle

The standard lifecycle is:

1. A Use Case executes and modifies aggregates.
2. Aggregates collect Domain Events.
3. The Unit of Work begins a local transaction.
4. Initial aggregate changes are persisted inside the uncommitted transaction.
5. Pending Domain Events are collected.
6. Internal handlers execute sequentially.
7. Events raised by handlers are collected and dispatched in subsequent batches.
8. Approved Domain Events are translated into Integration Event intents.
9. Final aggregate changes and Outbox messages are persisted.
10. The local transaction commits.
11. Dispatched Domain Events are cleared after successful commit.

The initial persistence operation does not commit the transaction.

It exists to establish the persistence state required by the transaction and event handlers.

All saves remain inside the same transaction.

## 9. Event Ordering

Dispatch must be deterministic.

Rules:

- Events are processed sequentially.
- Events within a collected batch preserve their collection order.
- Newly raised events are processed in subsequent batches.
- Handlers execute in a documented and deterministic order.
- Handler registration order must not be relied upon unless explicitly configured.
- Parallel dispatch is prohibited by default.

A handler must not assume that another handler has already run unless an explicit ordering contract exists.

When ordering matters, use an explicit orchestrator or a single handler that coordinates the required sequence.

## 10. Recursive Dispatch Protection

Handlers may raise new Domain Events.

The dispatcher must support this controlled behavior.

However, uncontrolled recursive dispatch is prohibited.

Requirements:

- Use a queue or batch-based dispatcher.
- Track event identities during one dispatch operation.
- Prevent the same event instance from being dispatched repeatedly.
- Detect dispatch cycles or excessive event generation.
- Apply a configurable safety limit to event processing.
- Fail the current transaction if the safety limit is exceeded.

The safety limit is an operational protection, not a business rule.

Do not silently discard events when the limit is reached.

## 11. Integration Event Translation

Domain Events do not automatically become Integration Events.

Each module explicitly defines which domain facts are externally relevant.

Translation may occur through:

- Dedicated translators.
- Application-level event handlers.
- An explicit integration-event mapping abstraction.

Integration Event contracts must:

- Have stable identifiers.
- Include schema versions.
- Use strongly typed identifiers where practical.
- Avoid exposing internal entities.
- Avoid exposing implementation-specific persistence structures.
- Contain only the data required by consumers.

The translation process produces Outbox messages.

It does not publish directly to external infrastructure.

## 12. Transaction and Failure Behavior

Domain Event dispatch occurs within the current Unit of Work transaction.

If any required internal handler fails:

- The transaction rolls back.
- Aggregate changes are not committed.
- Outbox messages are not committed.
- The operation fails.

Unexpected failures propagate through the shared exception infrastructure.

Expected business outcomes use Result contracts.

Domain Events must not be cleared before a successful commit.

After rollback, the failed DbContext or Unit of Work must not be reused as if it were a clean successful execution.

A fresh execution context is required for a retry.

## 13. Cross-Module Restrictions

The following are prohibited:

- Cross-module Domain Event handler registration.
- Direct cross-module aggregate modification.
- Direct cross-module repository access.
- Direct message-broker publication from Domain handlers.
- Automatic serialization of internal Domain Events.

Cross-module communication must use explicit contracts.

## 14. Observability

Event processing must support:

- EventId.
- Aggregate identifier.
- Module name.
- CorrelationId.
- CausationId.
- Handler identity.
- Processing duration.
- Failure information.

Logs must not expose sensitive information.

## 15. Testing Requirements

Tests must verify:

- Domain Event generation.
- Event immutability.
- Aggregate event collection.
- Sequential dispatch.
- Deterministic handler ordering.
- Events raised by handlers.
- Recursive dispatch protection.
- Handler failure rollback.
- Integration Event translation.
- Outbox persistence.
- Event clearing after successful commit only.

## 16. Final Rules

1. Domain Events belong to the Domain layer.
2. Aggregate Roots collect their events.
3. Domain has no MediatR dependency.
4. Handlers belong to Application.
5. Dispatch is sequential and deterministic.
6. Handlers operate within the owning module.
7. Integration Events are explicitly translated.
8. External publication occurs through Outbox.
9. All dispatch work participates in the local transaction.
10. Events are cleared only after successful commit.
