# Idempotency

**Document ID:** COH-ENG-BB-APPLICATION-IDEMPOTENCY  
**Version:** 1.0  
**Status:** Design and Contract Implementation In Progress

## 1. Purpose

Idempotency prevents the same logical command from being
executed multiple times when clients retry requests.

A typical example is a student submitting an enrollment
request and retrying it because the original HTTP response
was lost.

The retry must not create a second enrollment.

## 2. Architectural Responsibilities

### Application

Application is responsible for:

- Identifying commands that require idempotency.
- Creating the idempotency request.
- Coordinating acquisition.
- Deciding whether command execution can proceed.
- Replaying a previously completed result.
- Applying retry policy.
- Coordinating completion and failure.

### IIdempotencyStore

The store defines persistence operations.

It must not:

- Execute commands.
- Generate request fingerprints.
- Decide retry eligibility.
- Serialize application results as an application policy.
- Physically delete records.
- Own business transaction logic.

### Infrastructure

Infrastructure is responsible for:

- Database persistence.
- Atomic acquisition.
- Unique constraints.
- Concurrent request handling.
- EF Core mappings.
- Database transaction coordination.
- Persistent response storage.

## 3. Idempotency Identity

An idempotency identity consists of:

- Scope
- ScopeId
- OperationName
- Key

The request fingerprint is used to detect reuse of the same
identity with different request data.

### Scope

Supported scopes:

- Platform
- Tenant
- Academy

Platform scope has no ScopeId.

Tenant and Academy scopes require a valid ScopeId.

## 4. IdempotencyRequest

IdempotencyRequest describes the operation the Application
layer wants to acquire.

It is not the original HTTP request or CQRS command.

It contains the information needed by the store to identify
and compare an operation.

Conceptually:

```csharp
public sealed record IdempotencyRequest
{
    public string Key { get; }
    public IdempotencyScope Scope { get; }
    public Guid? ScopeId { get; }
    public string OperationName { get; }
    public string RequestHash { get; }
}
```

The actual implementation may contain additional metadata,
including the selected hash algorithm.

## 5. IdempotencyRecord

IdempotencyRecord represents the persisted lifecycle of
an acquired operation.

It is distinct from IdempotencyRequest.

The record tracks:

- Record identifier.
- Idempotency identity.
- Request fingerprint.
- Hash algorithm.
- Current status.
- Stored response.
- Creation timestamp.
- Completion timestamp.
- Expiration timestamp.
- Failure code.

The record must protect its lifecycle through controlled
state transitions.

## 6. Acquisition Outcomes

IdempotencyAcquisitionStatus describes the outcome of
an acquisition attempt.

| Status | Meaning |
|---|---|
| Acquired | A new operation was acquired |
| AlreadyCompleted | The operation has already completed |
| AlreadyProcessing | An operation is currently processing |
| Conflict | The same key was used with a different request hash |
| Failed | A previous operation failed |

IdempotencyAcquisitionResult carries the status and
the associated record.

A failed record is not automatically retryable.

Retry eligibility belongs to a separate Application policy.

## 7. Store Contract

IIdempotencyStore defines persistence coordination.

The current proposed operations are:

```csharp
public interface IIdempotencyStore
{
    Task<IdempotencyAcquisitionResult> TryAcquireAsync(
        IdempotencyRequest request,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(
        Guid recordId,
        string response,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);

    Task FailAsync(
        Guid recordId,
        string failureCode,
        CancellationToken cancellationToken = default);
}
```

The final contract must be reviewed against the record
lifecycle and transaction requirements before implementation.

## 8. Lifecycle

The current states are:

- Processing
- Completed
- Failed

Expected transitions:

    Processing -> Completed
    Processing -> Failed

A future retry workflow may permit:

    Failed -> Processing

That transition must be explicitly coordinated and
must not allow concurrent duplicate execution.

## 9. Acquisition Workflow

1. Application receives an idempotent command.
2. Application creates IdempotencyRequest.
3. The request fingerprint is calculated by the
   appropriate fingerprint service.
4. Application calls TryAcquireAsync.
5. The store atomically checks the operation identity.
6. Application handles the returned acquisition status.
7. If acquired, the command may execute.
8. On success, Application coordinates completion.
9. On failure, Application coordinates failure recording.

## 10. Acquisition Requirements

Acquisition must be atomic.

A simple SELECT followed by INSERT is insufficient
because concurrent requests may both observe that
no record exists.

The database must enforce uniqueness over:

- Scope
- ScopeId
- OperationName
- Key

RequestHash must be compared when an existing identity
is found.

The Infrastructure implementation will determine the
appropriate PostgreSQL atomic insertion strategy.

## 11. Response Replay

A completed operation must be capable of returning
its original application result.

The stored response is serialized data.

It is not a new Result type.

Application is responsible for reconstructing the
appropriate Result<TValue>.

The serialization representation and type/version
metadata must be finalized before Infrastructure
implementation.

## 12. Transaction Boundary

The idempotency record and business operation must
belong to the same database boundary.

Examples:

| Scope | Database |
|---|---|
| Platform | Control Plane database |
| Tenant | Relevant Tenant database |
| Academy | Relevant Academy database |

Successful business changes and the Completed state
must be committed consistently.

Acquisition and processing leases may require a
separately committed claim so concurrent requests
can observe Processing.

The exact transaction sequence must be established
during Infrastructure design.

## 13. Failure and Retry

Failed records are retained.

Failure state and retry eligibility are separate concepts.

Retry policy determines whether another attempt is permitted.

The store is responsible for safe persistence and atomic
state changes, not business retry decisions.

## 14. Retention

Physical deletion is not part of the current design.

Retention and cleanup require a separately defined lifecycle,
including audit, retry, and recovery requirements.

## 15. Outstanding Work

- Finalize the IdempotencyRequest contract.
- Review IdempotencyRecord invariants.
- Finalize acquisition result invariants.
- Define processing lease and recovery behavior.
- Define attempt tracking if required.
- Finalize response serialization metadata.
- Finalize retry coordination.
- Finalize transaction boundaries.
- Implement the Infrastructure store.
- Add concurrency and transaction tests.
