# Exception Handling & Error Infrastructure Standard

**Status:** Proposed
**Scope:** All Cohesio modules

---

## 1. Purpose

This document defines the shared error and exception infrastructure.

It establishes:

- Result-based expected failures.
- Exception classification.
- Shared exception hierarchy.
- Module-specific exceptions.
- HTTP exception handling.
- Logging and diagnostics.
- Error-code conventions.
- Security requirements.

The objective is to distinguish expected business outcomes from unexpected technical failures.

## 2. Result Versus Exception

Expected application outcomes must use Result contracts.

Examples:

- Validation failure.
- Unauthorized.
- Forbidden.
- NotFound.
- Conflict.
- Business rule rejection.

Exceptions represent unexpected or exceptional execution failures.

Examples:

- Database unavailable.
- Invalid infrastructure configuration.
- External service failure that cannot be represented as an expected business result.
- Unexpected programming defect.
- Unhandled persistence failure.

Do not use exceptions as normal control flow.

Do not return success with null data to represent failure.

## 3. Result Contract

The shared contract consists of:

- `Result`
- `Result<T>`
- `Error`
- `ValidationError`
- `ErrorType`
- `PagedResult<T>`

`Result<T>` inherits from `Result`.

Results must be immutable from the consumer's perspective.

Construction must use explicit factory methods.

Do not introduce implicit conversions between values and Results.

Do not serialize internal Result objects directly as the public API contract.

## 4. Error Taxonomy

The shared ErrorType taxonomy is:

| ErrorType | Meaning | HTTP Mapping |
|---|---|---|
| Validation | Invalid input or validation failure | 400 |
| Unauthorized | Authentication is required or invalid | 401 |
| Forbidden | Authenticated identity lacks permission | 403 |
| NotFound | Requested resource does not exist | 404 |
| Conflict | Operation conflicts with current state | 409 |
| Failure | Unexpected or unclassified failure | 500 |

The Application layer uses the taxonomy independently of HTTP.

HTTP mapping belongs to Presentation.

## 5. Error Codes

Every expected application error must have a stable machine-readable code.

Examples:

- `catalog.course.not_found`
- `catalog.course.already_archived`
- `offerings.branch_course.not_available`
- `offerings.capacity.exceeded`
- `offerings.offering.invalid_transition`
- `people.instructor.not_eligible`
- `enrollment.capacity.reservation_conflict`

Rules:

- Codes are stable.
- Codes are not user-facing messages.
- Codes are owned by the relevant module.
- Codes must not depend on exception class names.
- Codes must not be generated randomly.
- Consumers should branch on codes rather than messages.

## 6. Error Messages

Messages are descriptive text.

They may be localized or replaced without changing the error code.

Do not expose:

- Database connection strings.
- SQL statements.
- Stack traces.
- Internal class names.
- Secrets.
- Internal network details.
- Sensitive information.

Validation errors should identify the affected field where appropriate.

## 7. ValidationError

ValidationError supports multiple field-level errors.

Conceptual structure:

```csharp
public sealed record ValidationError(
    string Code,
    string Message,
    string? PropertyName);
```

The Result contract may contain multiple validation errors.

The API representation should preserve field-level detail.

## 8. Exception Hierarchy

Shared exception hierarchy:

```text
CohesioException
├── InfrastructureException
├── ExternalServiceException
├── ConcurrencyException
└── ConfigurationException
```

### 8.1 CohesioException

Base type for deliberately defined shared exceptions.

It may contain:

- Stable diagnostic code.
- Safe contextual metadata.
- Inner exception.

It must not automatically imply a particular HTTP status.

### 8.2 InfrastructureException

Represents unexpected failures in infrastructure components.

Examples:

- Persistence infrastructure failure.
- Internal storage failure.
- Unexpected infrastructure integration failure.

### 8.3 ExternalServiceException

Represents failures communicating with external systems.

It may include:

- External service identifier.
- Retryability classification.
- Correlation metadata.

Do not expose external response bodies blindly.

### 8.4 ConcurrencyException

Represents an unexpected or explicitly surfaced persistence concurrency failure.

Expected stale-state conflicts should normally be translated into Result Conflict responses at the Application boundary.

### 8.5 ConfigurationException

Represents invalid or missing required application configuration.

It should normally be detected during startup validation where possible.

## 9. Module-Specific Exceptions

Modules may define specialized exceptions when they represent meaningful technical conditions.

However:

- Business validation normally uses Results.
- Invalid lifecycle transitions normally use controlled domain behavior and Result translation.
- Exceptions must not duplicate the entire module error catalog.
- Shared infrastructure must not depend on business-module exception types.

A module-specific exception must have a clear purpose and documented handling behavior.

## 10. Exception Handling Ownership

### 10.1 Domain

Domain defines business rules and domain abstractions.

It does not depend on HTTP or ASP.NET Core exception handling.

### 10.2 Application

Application returns expected failures through Results.

It may allow unexpected exceptions to propagate.

### 10.3 Infrastructure

Infrastructure throws meaningful technical exceptions when required.

It preserves inner exceptions and diagnostic context.

### 10.4 Presentation/API Host

The API Host owns global exception handling.

It converts unexpected exceptions into safe HTTP error responses.

## 11. HTTP Error Mapping

Expected Result failures are mapped centrally by Presentation.

Unexpected exceptions are handled by the global exception handler and represented using safe Problem Details responses.

The API must not expose internal Result or exception implementations.

The standardized public response contract must remain consistent with the shared API response standard.

HTTP status mapping:

- Validation → 400
- Unauthorized → 401
- Forbidden → 403
- NotFound → 404
- Conflict → 409
- Failure → 500

A server-side failure must not be returned as HTTP 200 merely because the Application returned a Result object.

## 12. Logging

Exceptions must be logged with appropriate severity.

Guidelines:

- Expected validation failures should not be logged as unexpected errors.
- Authorization denials should be logged according to security policy.
- Concurrency conflicts should be observable.
- Unexpected technical failures should include trace and correlation information.
- Stack traces belong in protected diagnostics, not API responses.
- Sensitive information must be redacted.

Avoid logging the same exception repeatedly at every layer.

The global exception boundary should own final unexpected-exception logging.

## 13. Correlation and Diagnostics

Error diagnostics should include:

- TraceId.
- CorrelationId.
- Module.
- Use Case or endpoint identity.
- Error code.
- Exception category.
- Relevant non-sensitive identifiers.

These values support troubleshooting across module boundaries.

## 14. Retry Classification

Retries must be deliberate.

A failure may be:

- Non-retryable.
- Retryable.
- Retryable only after reconciliation.
- Unknown outcome requiring investigation.

Do not infer retryability solely from the exception class name.

External side effects must use idempotency or explicit compensation.

## 15. Authentication and Authorization

Missing or invalid authentication is handled by authentication middleware.

Expected authorization denial inside Application workflows returns Unauthorized or Forbidden Results.

Do not use exceptions for ordinary permission denial.

Do not expose whether a protected resource exists when security policy requires indistinguishable responses.

## 16. Testing Requirements

Test:

- Result factory behavior.
- Result immutability.
- Error-code stability.
- Error taxonomy mapping.
- Multiple ValidationErrors.
- HTTP mapping.
- Problem Details behavior.
- Exception logging.
- Sensitive-data redaction.
- Concurrency conflict translation.
- External service failure classification.
- No internal exception details leaked to clients.

## 17. Final Rules

1. Expected business failures use Result.
2. Unexpected technical failures use exceptions.
3. Result and Result<T> are the Application boundary contracts.
4. Error codes are stable and module-owned.
5. HTTP mapping belongs to Presentation.
6. Unexpected exceptions are handled centrally.
7. Internal details are never exposed to clients.
8. Retry behavior is explicit.
9. Unauthorized and Forbidden are Results when produced inside Application workflows.
10. Exception infrastructure must remain independent of business-module logic.
