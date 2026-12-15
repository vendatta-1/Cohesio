# Messaging and Application Behaviors

**Document ID:** COH-ENG-BB-APPLICATION-MESSAGING  
**Version:** 1.0  
**Status:** Implementation Documentation

## 1. Purpose

This document describes the application messaging contracts
and pipeline behaviors.

## 2. Commands

Commands represent requests to perform operations that may
change application state.

Two command contracts are supported:

- ICommand: returns Result.
- ICommand<TValue>: returns Result<TValue>.

Example:

```csharp
public sealed record DeleteCourseCommand(Guid CourseId)
    : ICommand;
```

A command with a returned value:

```csharp
public sealed record CreateCourseCommand(string Name)
    : ICommand<Guid>;
```

## 3. Queries

Queries represent requests to retrieve information.

IQuery<TValue> returns Result<TValue>.

Example:

```csharp
public sealed record GetCourseQuery(Guid CourseId)
    : IQuery<CourseDto>;
```

Paginated queries can additionally implement IPagedQuery.

## 4. Handler Contracts

Command and query handler contracts standardize the
application handler response types.

Command handlers return Result or Result<TValue> according
to their command contract.

Query handlers return Result<TValue>.

The handler contract must match the actual messaging library
selected by the solution.

Do not mix APIs from different mediator libraries.

## 5. Domain Event Handlers

IDomainEventHandler<TDomainEvent> defines the application
contract for handling domain events.

IDomainEventDispatcher coordinates dispatching collected
domain events to their handlers.

Domain events are facts that have already occurred inside
the domain model.

The dispatcher is not responsible for translating them
into integration events.

## 6. Integration Event Contracts

IIntegrationEvent marks events intended for communication
across module or system boundaries.

IIntegrationEventHandler<TIntegrationEvent> defines the
contract for handling integration events.

IIntegrationEventTranslator<TDomainEvent> translates
domain events into integration events.

Translation and delivery are separate responsibilities.

Outbox, Inbox, transport, retries, and persistence belong
to Infrastructure.

## 7. Pipeline Behaviors

Pipeline behaviors execute around request handlers.

### 7.1 ValidationBehavior

Responsibilities:

- Resolve validators for the incoming request.
- Execute validation before the handler.
- Prevent invalid requests from reaching the handler.
- Return an appropriate validation failure.

Validation must not be bypassed by directly invoking handlers
from an HTTP endpoint.

### 7.2 LoggingBehavior

Responsibilities:

- Log request execution.
- Record successful completion.
- Record expected failures.
- Record unexpected exceptions.
- Preserve the original exception behavior.

Use structured logging.

Do not log sensitive request payloads.

### 7.3 PerformanceBehavior

Responsibilities:

- Measure request execution duration.
- Compare duration with the applicable threshold.
- Log slow requests.

Threshold selection supports:

- Request-specific threshold.
- Query threshold.
- Command threshold.
- Default threshold.

Configuration should be validated during application startup.

## 8. Behavior Ordering

Behavior registration order affects execution order.

The final registration must be explicit and tested.

Validation should execute before the command or query handler.

Logging and performance monitoring should surround execution
so that they can observe the complete operation.

## 9. Dependency Boundaries

Application behaviors depend on application contracts and
framework abstractions.

They must not depend directly on Serilog sinks, Seq,
database providers, or HTTP infrastructure.

The API Host configures the actual logging provider and sinks.

## 10. Implementation Verification

Before considering messaging complete, verify:

- The actual mediator package and version.
- Generic and non-generic response compatibility.
- Pipeline behavior registration.
- Cancellation propagation.
- Validator registration.
- Logging of success, failure, and exceptions.
- Performance threshold selection.
