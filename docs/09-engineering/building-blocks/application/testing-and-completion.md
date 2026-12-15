# Application Testing and Completion

**Document ID:** COH-ENG-BB-APPLICATION-TESTING  
**Version:** 1.0  
**Status:** Testing Plan

## 1. Purpose

This document defines the testing requirements for
Cohesio.BuildingBlocks.Application.

The project must be verified independently of
Infrastructure and external services wherever possible.

## 2. Results Tests

### Result

Verify:

- Successful result creation.
- Failed result creation.
- Error.None behavior.
- Invalid success/failure combinations.
- Null error handling.
- IsSuccess and IsFailure consistency.

### Result<TValue>

Verify:

- Successful value access.
- Failure error access.
- Value access on failure throws.
- Null successful values are rejected where required.
- Value types are supported.
- Error.None cannot represent a failure.

### Error

Verify:

- Error factories.
- Correct ErrorType classification.
- Error.None.
- Null and invalid error codes.
- Invalid messages.
- Equality behavior.

## 3. Pagination Tests

### PaginationRequest

Verify:

- Positive page number.
- Positive page size.
- Zero page number rejection.
- Negative page number rejection.
- Zero page size rejection.
- Negative page size rejection.
- Immutability.

### PagedResult<T>

Verify:

- Correct metadata.
- TotalPages calculation.
- Empty datasets.
- HasPrevious.
- HasNext.
- Invalid page metadata.
- Defensive collection copying.
- Failure results.
- Invalid failure errors.

### IPagedQuery

Verify that representative paginated query contracts
expose the expected PaginationRequest.

## 4. Abstraction Tests

Verify the contracts and implementations of:

- IClock.
- ICurrentActor.
- IUnitOfWork.
- Domain event dispatch contracts.
- Integration event translation contracts.

Test actual implementations where behavior exists.
Interfaces alone generally require architectural or
contract-level verification rather than isolated unit tests.

## 5. Messaging Tests

Verify:

- Command contract response types.
- Query contract response types.
- Generic command handlers.
- Non-generic command handlers.
- Query handlers.
- Domain event handler contracts.

Ensure the contracts match the selected messaging library.

## 6. Pipeline Behavior Tests

### ValidationBehavior

Verify:

- Validators execute.
- Invalid requests do not reach handlers.
- Multiple validation failures are handled.
- Cancellation is propagated.
- No-validator requests proceed.

### LoggingBehavior

Verify:

- Successful execution is logged.
- Expected failure is logged.
- Unexpected exceptions are logged and rethrown.
- Structured logging properties are supplied.
- Sensitive request values are not logged.

### PerformanceBehavior

Verify:

- Execution duration is measured.
- Slow requests are identified.
- Default threshold works.
- Query threshold works.
- Command threshold works.
- Request-specific threshold overrides work.
- Cancellation is propagated.

## 7. Idempotency Tests

Verify:

- Request identity validation.
- Scope and ScopeId invariants.
- Request fingerprint presence.
- Hash algorithm validation.
- Valid acquisition outcomes.
- Invalid acquisition result combinations.
- Record lifecycle transitions.
- Completed response storage.
- Failure recording.
- Invalid state transitions.

Infrastructure tests must additionally verify:

- Concurrent acquisition.
- Database uniqueness.
- Transaction consistency.
- Recovery of abandoned operations.
- Safe retries.
- Duplicate response replay.

## 8. Dependency Injection Tests

After DependencyInjection.cs is implemented, verify:

- Required services are registered.
- Pipeline behaviors are registered.
- Validators are discoverable.
- Options are configured.
- No Infrastructure implementation is registered
  accidentally in the Application registration method.
- Services can be resolved.

## 9. Architecture Tests

Verify:

- Domain does not depend on Application.
- Domain does not depend on Infrastructure.
- Application does not depend on Infrastructure.
- Application does not reference database providers.
- Application does not reference HTTP-specific implementations.
- Infrastructure implements Application contracts
  without reversing dependency direction.

## 10. Completion Criteria

The Application layer is complete when:

1. Agreed contracts are implemented.
2. Existing implementations are reviewed.
3. Messaging library compatibility is verified.
4. Pipeline behaviors are completed.
5. Dependency injection is implemented.
6. Unit tests pass.
7. Architecture tests pass.
8. The project builds successfully.
9. Documentation matches the actual implementation.

Do not mark a component complete merely because its
interface or class has been created.
