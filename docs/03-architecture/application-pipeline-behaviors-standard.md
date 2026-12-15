# Application Pipeline Behaviors Standard

**Status:** Proposed
**Scope:** All Cohesio modules
**Dispatch Technology:** MediatR initially

---

## 1. Purpose

This document defines the shared execution pipeline for Application Use Cases.

It establishes:

- Pipeline behavior responsibilities.
- Execution order.
- Validation.
- Authorization.
- Logging and tracing.
- Performance monitoring.
- Transaction coordination.
- Result handling.
- Cancellation.
- Idempotency.
- Behavior registration.

## 2. Core Principle

Application pipeline behaviors implement cross-cutting Use Case concerns.

They must not replace business logic owned by handlers or Domain models.

The pipeline provides consistent execution behavior across modules.

Every Application Use Case must return:

- `Result`
- `Result<T>`

No Application Use Case may expose a raw domain entity or persistence model as its public result.

## 3. Pipeline Architecture

The initial implementation uses MediatR pipeline behaviors.

Domain must not depend on MediatR.

MediatR is an Application-layer dispatch mechanism and may be replaced without rewriting the Domain model.

## 4. Standard Execution Order

The logical order is:

1. Logging and tracing.
2. Validation.
3. Authorization.
4. Performance monitoring.
5. Idempotency where required.
6. Transaction and Unit of Work.
7. Application handler.
8. Domain Event coordination.
9. Outbox persistence.
10. Transaction commit.

The transaction behavior surrounds the handler and commit lifecycle.

Domain Event coordination and Outbox persistence are performed through the Unit of Work rather than duplicated in independent pipeline behaviors.

## 5. Logging and Tracing Behavior

Responsibilities:

- Record Use Case execution.
- Capture correlation context.
- Record execution duration.
- Record success or failure.
- Include safe request metadata.
- Preserve trace identifiers.

Do not log:

- Passwords.
- Access tokens.
- Refresh tokens.
- Secrets.
- Full sensitive personal information.
- Unfiltered request payloads.

Logging must be structured.

## 6. Validation Behavior

Responsibilities:

- Execute registered validators.
- Collect validation failures.
- Return standardized ValidationError results.
- Prevent invalid Use Cases from reaching handlers.

Validation behavior must not throw exceptions for ordinary validation failures.

Multiple field errors should be preserved in the Result.

Domain invariants remain enforced by the Domain layer.

Application validation does not replace Domain validation.

## 7. Authorization Behavior

Responsibilities:

- Obtain the current trusted identity context.
- Evaluate required permissions.
- Resolve applicable scope.
- Invoke resource authorization where required.
- Return Unauthorized or Forbidden Results for expected denials.

Authentication middleware handles missing or invalid authentication before the Application pipeline.

The authorization behavior must not trust client-supplied scope identifiers as proof of access.

Resource authorization may require loading resource ownership through an Application-owned abstraction.

Domain must not depend on ASP.NET Core authorization services.

## 8. Performance Behavior

Responsibilities:

- Measure Use Case duration.
- Identify unusually slow operations.
- Emit structured diagnostics.
- Support configurable thresholds.

Performance monitoring must not change business behavior.

Slow operations should be observable without logging sensitive payloads.

## 9. Idempotency Behavior

Idempotency is applied only to operations that require it.

Examples:

- Payment-related operations.
- External retried commands.
- Important creation workflows.
- Operations where client retries may otherwise duplicate effects.

The idempotency abstraction must define:

- Key scope.
- Request identity.
- Result persistence.
- In-progress behavior.
- Completed behavior.
- Conflict behavior.
- Retention policy.

An idempotency key must not allow different requests to reuse the same identity with different payloads silently.

Idempotency records and business changes must follow the required transaction model.

Do not apply idempotency indiscriminately to every query or command.

## 10. Transaction Behavior

The transaction behavior establishes the write Use Case execution boundary.

Responsibilities:

- Begin the local transaction.
- Invoke the handler.
- Inspect its Result.
- Commit through Unit of Work when successful.
- Roll back on expected failure or exception.
- Preserve cancellation behavior.

It must not independently implement Domain Event dispatch or Outbox logic.

Those responsibilities belong to the Unit of Work lifecycle.

Queries are excluded from write transaction behavior by default.

## 11. Handler Responsibilities

Application handlers coordinate one Use Case.

They may:

- Load aggregates through module-owned repositories.
- Invoke Domain behavior.
- Coordinate explicit external module contracts.
- Return Result or Result<T>.
- Stage changes through the current Unit of Work.

They must not:

- Commit independently.
- Directly publish integration messages.
- Access another module's repositories.
- Return EF Core entities.
- Convert unexpected technical failures into arbitrary business errors.

## 12. Cancellation

CancellationToken must flow through:

- Pipeline behaviors.
- Application handlers.
- Repositories.
- Unit of Work.
- Database operations.
- External contract operations where supported.

Cancellation must not be treated as a successful business result.

If cancellation occurs before commit, the transaction must not be committed.

Once a transaction has committed, a later cancellation must not be reported as if the committed operation had been rolled back.

## 13. Result Consistency

Every Use Case must return the shared Result contract.

Pipeline behaviors must preserve the expected Result type.

Expected outcomes include:

- Validation.
- Unauthorized.
- Forbidden.
- NotFound.
- Conflict.
- Failure.

Unexpected exceptions remain exceptions and are handled by the shared exception infrastructure.

## 14. Behavior Registration

Pipeline behaviors must be registered centrally through BuildingBlocks.Application or the shared composition infrastructure.

Modules must not independently register duplicate global behaviors.

Module-specific behaviors may be registered explicitly when they represent genuine module concerns.

Registration order must be tested.

## 15. Queries

Query handlers follow the same Result contract.

They use:

- Read-only repository abstractions.
- Projection DTOs.
- Pagination contracts.
- CancellationToken.

Queries must not modify aggregate state or create Domain Events.

If a read operation requires a consistent snapshot, that requirement must be explicit.

## 16. Testing Requirements

Test:

- Behavior ordering.
- Validation short-circuiting.
- Authorization denial.
- Resource authorization.
- Logging and tracing.
- Performance measurement.
- Idempotency.
- Transaction commit.
- Transaction rollback.
- Cancellation.
- Result propagation.
- Exception propagation.

## 17. Final Rules

1. All Application Use Cases return Result or Result<T>.
2. Pipeline behaviors own shared execution concerns.
3. Validation runs before handlers.
4. Authorization runs before business execution.
5. Transaction behavior coordinates Unit of Work.
6. Domain Event and Outbox coordination remain in Unit of Work.
7. Queries are read-only by default.
8. CancellationToken flows through the entire operation.
9. Unexpected exceptions are not converted into arbitrary business failures.
10. Pipeline registration is centralized and tested.
