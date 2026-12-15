# Application Abstractions

**Document ID:** COH-ENG-BB-APPLICATION-ABSTRACTIONS  
**Version:** 1.0  
**Status:** Implementation Documentation

## 1. Purpose

Application abstractions define capabilities required by
application use cases without exposing infrastructure
implementation details.

## 2. IClock

IClock provides access to the current UTC time.

Use it when application logic needs the current time.

Example:

```csharp
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
```

Use the actual interface member defined by the project.

Timestamp properties should use DateTimeOffset, not IClock.

The concrete clock implementation belongs to Infrastructure
or the appropriate composition layer.

## 3. ICurrentActor

ICurrentActor provides information about the actor executing
the current application operation.

It prevents application use cases from depending directly
on HTTP context or authentication implementation details.

The actor information should be consistent with the Domain
ActorReference contract.

Authentication and authorization remain separate concerns.

## 4. IUnitOfWork

IUnitOfWork defines an application-facing persistence
coordination contract.

It allows use cases to coordinate persistence without
depending on a specific database provider.

Its implementation belongs to Infrastructure.

Transaction boundaries must be explicit and coordinated
with database operations.

## 5. Domain Event Contracts

IDomainEventHandler<TDomainEvent> defines the contract
for handling domain events.

IDomainEventDispatcher coordinates dispatching events
collected by domain entities and aggregate roots.

Responsibilities must remain separate:

- Domain entities collect domain events.
- Application defines dispatch and handler contracts.
- Infrastructure or the selected execution mechanism
  provides the required handler resolution and dispatching.
- Unit of Work coordinates persistence and transaction
  boundaries.

Domain events are not integration events.

## 6. Integration Event Contracts

IIntegrationEvent identifies an event intended for
communication across module or system boundaries.

IIntegrationEventHandler<TIntegrationEvent> defines
the handling contract.

IIntegrationEventTranslator<TDomainEvent> translates
domain events into integration events.

Translation does not imply delivery.

Outbox, Inbox, message transport, retries, and persistent
delivery belong to Infrastructure.

## 7. Idempotency Contracts

Idempotency contracts are defined in the Application layer.

Their purpose is to coordinate duplicate command execution.

The principal contracts are:

- IdempotencyRequest
- IdempotencyRecord
- IdempotencyAcquisitionStatus
- IdempotencyAcquisitionResult
- IIdempotencyStore

Application coordinates the workflow.

Infrastructure implements persistence and atomic acquisition.

See idempotency.md for the current design and outstanding work.

## 8. Responsibility Boundaries

| Abstraction | Responsibility |
|---|---|
| IClock | Current UTC time |
| ICurrentActor | Current executing actor |
| IUnitOfWork | Persistence coordination contract |
| IDomainEventDispatcher | Domain event dispatch contract |
| IDomainEventHandler<T> | Domain event handling contract |
| IIntegrationEvent | Integration event marker |
| IIntegrationEventHandler<T> | Integration event handling contract |
| IIntegrationEventTranslator<T> | Domain-to-integration event translation |
| IIdempotencyStore | Idempotency persistence contract |

## 9. Dependency Rules

Application defines abstractions.

Infrastructure implements infrastructure-dependent abstractions.

Domain remains independent of Application and Infrastructure.

Do not introduce database, HTTP, or message broker implementation
types into these contracts.
