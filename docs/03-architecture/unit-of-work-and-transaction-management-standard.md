# Unit of Work & Transaction Management Standard

**Status:** Proposed
**Scope:** All Cohesio modules

---

## 1. Purpose

This document defines the standard for coordinating persistence, transactions, aggregate changes, Domain Events, and Outbox messages.

It establishes:

- Unit of Work ownership.
- Transaction boundaries.
- Save and commit semantics.
- Domain Event coordination.
- Transaction behavior for commands and queries.
- Concurrency handling.
- Nested operations.
- Failure and rollback behavior.

## 2. Core Principles

1. One Application Use Case represents one logical execution boundary.
2. A write Use Case normally executes inside one local transaction.
3. Queries do not start write transactions by default.
4. Modules own their transactions and persistence.
5. Cross-module workflows do not use distributed ACID transactions.
6. Aggregate changes and Outbox records commit atomically.
7. Domain Event handlers participate in the current transaction.
8. Infrastructure owns transaction mechanics.
9. Application owns workflow orchestration.
10. Domain remains independent of persistence technology.

## 3. Unit of Work

The Unit of Work coordinates changes made during one logical Application operation.

Responsibilities:

- Track and persist aggregate changes.
- Coordinate local transactions.
- Dispatch pending Domain Events.
- Coordinate Integration Event creation.
- Persist Outbox messages.
- Commit or roll back the transaction.
- Preserve consistent failure behavior.

Conceptual interface:

```csharp
public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<Result> CommitAsync(
        CancellationToken cancellationToken = default);
}
```

Exact method signatures may be refined during implementation, but the public abstraction must not expose EF Core types or provider-specific transaction objects.

Expected business failures use Result contracts.

Unexpected infrastructure failures remain exceptions.

## 4. Transaction Ownership

The transaction is owned by the Unit of Work implementation.

Application handlers must not independently open and commit database transactions during normal Use Case execution.

The transaction pipeline behavior establishes the execution boundary.

The Use Case handler performs business operations and stages changes.

The Unit of Work coordinates persistence and commit.

Repositories must not independently commit changes.

## 5. Command and Query Behavior

### 5.1 Commands

Commands normally execute inside a local transaction.

The transaction must include:

- Aggregate modifications.
- Child entity changes.
- Audit updates.
- Required internal Domain Event handling.
- Integration Event translation.
- Outbox persistence.

### 5.2 Queries

Queries are read-only by default.

They do not open a write transaction unless a specific consistency requirement justifies a read transaction or snapshot.

Queries must not produce hidden domain mutations.

### 5.3 Explicit exceptions

Some operations may require specialized transaction behavior, such as:

- Long-running workflows.
- Bulk operations.
- Streaming queries.
- External coordination.
- Background processing.

Such operations must explicitly define their consistency model.

They must not silently bypass shared transaction rules.

## 6. Standard Commit Lifecycle

A successful write operation follows this sequence:

1. Begin the local transaction.
2. Execute the Application handler.
3. Validate expected business outcomes.
4. Persist initial aggregate changes inside the transaction.
5. Collect pending Domain Events.
6. Dispatch internal Domain Event handlers.
7. Collect additional changes and newly raised events.
8. Repeat dispatch until no pending events remain.
9. Translate approved events into Integration Event messages.
10. Persist final aggregate changes and Outbox records.
11. Commit the transaction.
12. Clear dispatched Domain Events.
13. Return the successful Result.

All database saves occur inside the same transaction.

No external message publication occurs before commit.

## 7. Result Handling

Expected failures may occur before or during the operation.

Examples:

- Validation failure.
- NotFound.
- Forbidden.
- Conflict.
- Invalid lifecycle transition.

If an expected failure occurs before any changes are committed, the transaction is rolled back or safely disposed without commit.

If an operation has already staged changes, those changes must not be committed when the operation returns failure.

The Unit of Work must never commit merely because the handler returned normally.

The transaction behavior must inspect the Result outcome.

## 8. Domain Event Coordination

Domain Event coordination belongs to the Unit of Work commit lifecycle.

The Unit of Work must ensure:

- Events are collected from tracked aggregates.
- Handlers execute before commit.
- Handler changes are persisted.
- Newly raised events are processed.
- Integration Event messages are staged.
- Events are cleared only after successful commit.

Domain Event dispatch must not open independent transactions.

## 9. Transaction Scope

The default transaction scope is one module-owned database operation.

A module may modify multiple aggregates within its own persistence boundary when the business workflow requires it.

A transaction must not span independent module databases.

Cross-module workflows use:

- Explicit Application contracts.
- Integration Events.
- Outbox and Inbox.
- Idempotency.
- Compensation or reconciliation where necessary.

## 10. Nested Operations

Nested Use Cases must not silently create nested independent transactions.

If one Application workflow invokes another internal workflow:

- It must join the existing execution boundary when appropriate.
- It must not independently commit.
- It must preserve the original transaction's failure semantics.

Prefer extracting shared Application orchestration into a dedicated service rather than invoking one public command handler from another.

Independent Use Case execution should establish its own transaction.

## 11. Multiple Save Operations

Multiple EF Core SaveChanges operations may occur within one explicit transaction.

This is acceptable when needed for:

- Establishing generated persistence state.
- Dispatching Domain Events.
- Persisting handler modifications.
- Persisting Outbox messages.

A SaveChanges operation is not equivalent to a transaction commit.

Only the Unit of Work may finalize the transaction.

## 12. Isolation and Concurrency

PostgreSQL is the initial relational database.

Use the database's transaction isolation features deliberately.

Default isolation may be Read Committed unless a workflow requires stronger guarantees.

Optimistic concurrency is the default aggregate concurrency mechanism.

Pessimistic locking may be used for narrowly defined operations that require serialized decisions.

Examples:

- Capacity configuration.
- Sequence allocation.
- Critical aggregate coordination.

Locking must:

- Have an explicit business reason.
- Use consistent lock ordering.
- Keep transactions short.
- Avoid holding locks while calling external systems.
- Be covered by concurrency tests.

Do not use Serializable isolation indiscriminately.

## 13. Cross-Module Transactions

No distributed ACID transaction is assumed.

If an operation involves multiple modules:

1. Execute the local operation.
2. Persist its Integration Event in the local Outbox.
3. Commit the local transaction.
4. Allow the next module to process the message.
5. Use Inbox/idempotency to prevent duplicate effects.
6. Use explicit workflow state and reconciliation when completion spans multiple modules.

Each module owns its local transaction.

## 14. Rollback Behavior

On failure:

- Roll back the current transaction.
- Do not publish uncommitted messages.
- Do not clear Domain Events prematurely.
- Do not report success.
- Dispose or reset failed persistence state.
- Preserve sufficient diagnostics.

A failed transaction must not leave partially committed aggregate and Outbox state.

## 15. Retry Behavior

Retries are allowed only when the operation is safe to repeat.

Requirements:

- Use idempotency keys for externally retried operations where necessary.
- Detect concurrency conflicts.
- Retry transient database errors only under controlled policies.
- Do not blindly retry business validation failures.
- Do not automatically retry non-idempotent external effects.
- Use a fresh persistence execution context when retrying a failed transaction.

## 16. Background Operations

Background workers use the same transaction and Unit of Work principles.

Each message or job execution should have a clearly defined local transaction boundary.

A worker must not share a DbContext across unrelated concurrent jobs.

## 17. Testing Requirements

Test:

- Transaction commit.
- Transaction rollback.
- Multiple SaveChanges within one transaction.
- Domain Event handler failure.
- Outbox atomicity.
- Concurrency conflicts.
- Nested operation behavior.
- Idempotent retries.
- Cross-module workflow failure and recovery.

## 18. Final Rules

1. Unit of Work owns local commit.
2. Write Use Cases normally run inside one local transaction.
3. Queries are read-only by default.
4. Repositories do not commit independently.
5. Domain Event handlers participate in the existing transaction.
6. Outbox records commit atomically with aggregate changes.
7. Cross-module workflows never assume distributed ACID.
8. Retries must be safe and controlled.
