# Outbox & Inbox Implementation Standard

**Status:** Proposed
**Scope:** All Cohesio modules

---

## 1. Purpose

This document defines reliable asynchronous communication between Cohesio modules and external systems.

It establishes:

- Outbox ownership.
- Inbox ownership.
- Message contracts.
- Atomic persistence.
- Dispatch lifecycle.
- Consumer idempotency.
- Retry and dead-letter behavior.
- Concurrency between workers.
- Reconciliation.
- Observability.

## 2. Core Delivery Model

Cohesio assumes at-least-once message delivery.

Exactly-once delivery across independent databases and message brokers is not assumed.

Correctness is achieved through:

- Atomic local persistence.
- Stable message identifiers.
- Outbox dispatch.
- Inbox deduplication.
- Idempotent handlers.
- Retry.
- Reconciliation.

## 3. Outbox Pattern

The Outbox stores outgoing Integration Events in the same database transaction as the business changes that produced them.

The module owns its Outbox.

Examples:

- Catalog owns Catalog Outbox records.
- Enrollment owns Enrollment Outbox records.
- Course Offerings owns Offerings Outbox records.

Modules must not share ownership of another module's Outbox table.

## 4. Outbox Message Contract

Conceptual message structure:

```csharp
public sealed record OutboxMessage
{
    public Guid Id { get; init; }

    public string MessageType { get; init; } = default!;

    public int SchemaVersion { get; init; }

    public string Payload { get; init; } = default!;

    public DateTimeOffset OccurredAtUtc { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public Guid? CorrelationId { get; init; }

    public Guid? CausationId { get; init; }

    public OutboxMessageStatus Status { get; init; }
}
```

The actual implementation may use a JSONB payload and additional dispatch metadata.

## 5. Outbox Lifecycle

Recommended states:

- Pending.
- Processing.
- Dispatched.
- DeadLettered.

A message begins Pending.

A dispatcher claims it and moves it to Processing.

After successful broker publication, it becomes Dispatched.

If retry limits or permanent failure conditions are reached, it becomes DeadLettered.

The exact transition rules must be implemented centrally.

## 6. Atomicity

The following must commit together:

- Aggregate changes.
- Audit changes.
- Outbox messages.

If the transaction rolls back, the Outbox message must not become visible as a committed publishable message.

The broker must never receive an event representing a transaction that did not commit.

## 7. Dispatcher Architecture

The Outbox dispatcher is an Infrastructure/background-processing component.

It must:

1. Find eligible Pending messages.
2. Claim messages safely.
3. Prevent competing workers from claiming the same message simultaneously.
4. Publish messages through the configured transport abstraction.
5. Mark successful messages Dispatched.
6. Schedule retry for transient failures.
7. Move permanently failing messages to DeadLettered.
8. Record operational diagnostics.

The dispatcher must not execute domain business workflows.

## 8. Concurrent Dispatchers

Multiple dispatcher instances may operate simultaneously.

Use PostgreSQL-supported concurrency mechanisms such as:

- Row-level locking.
- `FOR UPDATE SKIP LOCKED`.
- Explicit lease/claim metadata.

The implementation must avoid holding database transactions open while waiting for slow external broker operations.

A practical design is:

1. Claim a batch and assign a lease.
2. Commit the claim.
3. Publish outside the database transaction.
4. Update message status after publication.
5. Recover expired claims.

A crash after publication but before marking the message Dispatched may cause duplicate publication.

This is expected and must be handled by consumer idempotency.

## 9. Retry Strategy

Retry transient failures using configurable exponential backoff with jitter.

Retry metadata should include:

- AttemptCount.
- NextAttemptAtUtc.
- LastAttemptAtUtc.
- LastError.
- Lease information.

Do not retry indefinitely without operational visibility.

Permanent failures must remain observable and recoverable through administrative or automated reconciliation procedures.

## 10. Dead-Letter Handling

DeadLettered messages must:

- Remain inspectable.
- Preserve their original message identifier.
- Preserve their payload and contract metadata.
- Record the failure reason.
- Support controlled replay where safe.

Replay must not create a new logical message identity unless the operation explicitly represents a new event.

A replay must respect consumer idempotency.

## 11. Inbox Pattern

Each consuming module owns its Inbox.

The Inbox records message receipt and processing state.

Conceptual fields:

- Id.
- ConsumerName.
- MessageId.
- MessageType.
- SchemaVersion.
- ReceivedAtUtc.
- ProcessedAtUtc.
- Status.
- Error.

Required uniqueness:

`UNIQUE (ConsumerName, MessageId)`

The consumer name identifies the logical handler or consumer group, not an individual process instance.

## 12. Consumer Processing Lifecycle

For a received message:

1. Validate the envelope and schema.
2. Begin a local transaction.
3. Attempt to register the message in the Inbox.
4. If already successfully processed, acknowledge it without repeating the business effect.
5. Execute the local business operation.
6. Persist resulting aggregate changes.
7. Persist any resulting Outbox messages.
8. Mark the Inbox record processed.
9. Commit the transaction.
10. Acknowledge the transport message.

The Inbox state and local business changes must commit atomically.

If processing fails, the transaction rolls back and the message remains eligible for retry.

## 13. Idempotency

Consumers must be safe under duplicate delivery.

Use stable message identifiers.

For operations where a message may cause multiple distinct business actions, use additional business-level idempotency keys.

A duplicate message must not:

- Create duplicate records.
- Repeat a payment.
- Repeat an enrollment.
- Reapply an already completed transition.
- Produce duplicate external side effects.

Idempotency must be enforced at the business persistence boundary, not only through in-memory checks.

## 14. Message Contracts

Integration Event contracts must be explicit.

They must contain:

- Stable event identity.
- Event type.
- Schema version.
- Occurrence timestamp.
- Correlation metadata.
- Required business identifiers.
- Required consumer data.

Contracts must not expose:

- EF Core entities.
- Domain aggregate implementation details.
- Internal repository structures.
- Authentication secrets.
- Unnecessary personal data.

Breaking changes require a new schema version or a compatible migration strategy.

## 15. Contract Evolution

Consumers must handle supported contract versions explicitly.

Rules:

- Additive optional fields are preferred.
- Existing field meanings must not silently change.
- Removed or renamed fields require versioning.
- Unknown message types must be handled safely.
- Incompatible versions must become observable failures.
- Contract changes must include compatibility tests.

Do not rely on silently deserializing incompatible payloads.

## 16. Ordering

The system does not assume global message ordering.

If ordering matters for one aggregate or business workflow:

- Include aggregate identity.
- Include an aggregate event sequence or revision where appropriate.
- Ensure consumers can detect stale or out-of-order messages.
- Use partitioning or serialization when the transport requires it.
- Define how consumers handle gaps and duplicates.

Ordering guarantees must be explicit and scoped.

## 17. Reconciliation

Reconciliation is a first-class operational capability.

It must identify:

- Expired Processing leases.
- Long-pending Outbox messages.
- Repeated dispatch failures.
- Dead-lettered messages.
- Inbox processing failures.
- Unresolved cross-module workflow states.
- Capacity-change reservations awaiting resolution.

Reconciliation must be idempotent and must not guess the outcome of an uncertain operation.

It must consult authoritative state and explicit workflow identifiers.

## 18. Observability

Every message should support:

- MessageId.
- MessageType.
- SchemaVersion.
- Producer module.
- Consumer name.
- CorrelationId.
- CausationId.
- Aggregate identifier where applicable.

Metrics should include:

- Pending Outbox count.
- Oldest pending message age.
- Dispatch attempts.
- Dead-letter count.
- Inbox processing failures.
- Duplicate delivery count.
- Expired lease count.
- Reconciliation failures.

Logs must not expose sensitive payload fields.

## 19. Security

Message handling must:

- Authenticate transport connections.
- Validate message origin where applicable.
- Validate message contracts.
- Apply authorization in the receiving business workflow.
- Avoid treating message identifiers or payload claims as authorization proof.
- Minimize personal data.
- Protect stored message payloads according to platform data-security policy.

## 20. Testing Requirements

Test:

- Aggregate and Outbox atomicity.
- Dispatcher claiming.
- Multiple concurrent dispatchers.
- Duplicate publication.
- Consumer idempotency.
- Inbox transaction atomicity.
- Retry behavior.
- Dead-letter behavior.
- Lease recovery.
- Contract version compatibility.
- Out-of-order messages.
- Reconciliation.
- Process interruption at each critical step.

## 21. Final Rules

1. Every module owns its Outbox and Inbox.
2. Aggregate changes and Outbox messages commit atomically.
3. Delivery is assumed at-least-once.
4. Consumers must be idempotent.
5. Inbox and business changes commit atomically.
6. Multiple dispatchers must claim messages safely.
7. Retries and dead-letter handling must be observable.
8. Contract evolution must be versioned.
9. Reconciliation must be explicit.
10. No module may bypass another module's ownership through shared persistence.
