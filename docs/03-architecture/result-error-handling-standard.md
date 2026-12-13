# Shared Result & Error Handling Standard

**Document ID:** COH-ARCH-RESULT-ERROR  
**Version:** 0.1  
**Status:** Approved Design Baseline  
**Scope:** All Cohesio Modules  
**System:** Cohesio

---

## 1. Purpose

This document establishes the shared application result and error-handling standards for Cohesio.

It defines:

- Result and Result<T>.
- Error representation.
- Error classification.
- Stable error codes.
- Validation error contracts.
- Pagination result contracts.
- Expected failure handling.
- Exception handling.
- Custom exception hierarchy.
- Centralized HTTP error mapping.

All modules must use these standards to provide consistent application behavior without introducing unnecessary coupling between domain, application, infrastructure, and presentation layers.

---

## 2. Core Principles

1. Every Application use case returns Result or Result<T>.
2. Expected business and operational failures are represented as Results.
3. Unexpected technical failures remain Exceptions.
4. Results are immutable.
5. Result creation uses explicit factory methods.
6. Null is never used as an implicit failure signal.
7. Errors have stable machine-readable codes.
8. Module-specific business error codes belong to their owning modules.
9. HTTP status codes are determined in Presentation, not Domain or Application.
10. Pagination metadata is represented independently from Result.
11. Error messages are not used as programmatic identifiers.
12. Internal exception details must never leak into public API responses.

---

## 3. Result Hierarchy

### 3.1 Result

Result represents the outcome of an Application operation that does not return a data value.

Conceptual contract:

```csharp
public class Result
{
    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public IReadOnlyCollection<Error> Errors { get; }

    protected Result(
        bool isSuccess,
        IReadOnlyCollection<Error> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public static Result Success();

    public static Result Failure(Error error);

    public static Result Failure(
        IEnumerable<Error> errors);
}
```

The actual implementation must enforce:

- A successful Result has no errors.
- A failed Result has at least one error.
- The Errors collection cannot be modified externally.
- A Result cannot represent both success and failure.
- Factory methods validate their inputs.

### 3.2 Result<T>

Result<T> extends Result and carries a strongly typed value.

Conceptual contract:

```csharp
public sealed class Result<T> : Result
{
    public T Value { get; }

    public static Result<T> Success(T value);

    public static new Result<T> Failure(Error error);

    public static new Result<T> Failure(
        IEnumerable<Error> errors);
}
```

The implementation must define a safe value-access policy.

A failed Result<T> must not expose a valid business value.

Failure must never be represented by returning null from a successful Result.

### 3.3 Inheritance

Result<T> inherits from Result.

This allows shared handling of success and failure outcomes while preserving the typed value for successful operations.

### 3.4 Explicit Construction

Callers must use explicit factory methods.

Implicit conversions between:

- T and Result<T>.
- Error and Result.
- Exception and Result.

are prohibited.

The implementation should not make failure handling invisible.

### 3.5 Immutability

Result instances are immutable after construction.

Errors must be stored in an immutable or defensively copied collection.

No public setter may allow consumers to alter the result state.

---

## 4. Error Contract

### 4.1 Error

BuildingBlocks.Domain or the approved shared foundational project defines the minimal Error contract.

Conceptual structure:

```csharp
public sealed record Error(
    string Code,
    string Message,
    ErrorType Type);
```

The exact namespace may follow the established BuildingBlocks organization.

### 4.2 Error Code

Error.Code is a stable machine-readable identifier.

Examples:

```text
catalog.course.not_found
catalog.course.already_archived
catalog.course_version.invalid_state
catalog.course_version.concurrent_update
people.person.not_found
academy.permission.denied
```

Error codes must:

- Be unique within the agreed naming convention.
- Remain stable across wording changes.
- Be suitable for client-side handling.
- Be documented.
- Avoid embedding sensitive data.
- Avoid depending on localized message text.

### 4.3 Error Message

Error.Message is a human-readable description.

It may be localized at the presentation boundary in the future.

It must not be used as the basis for application branching.

### 4.4 Module Ownership

Each module owns its business error codes.

BuildingBlocks provides the common contract and error classification, not a centralized list of every module's business errors.

---

## 5. Error Types

The initial shared ErrorType taxonomy is:

```csharp
public enum ErrorType
{
    Validation = 1,
    Unauthorized = 2,
    Forbidden = 3,
    NotFound = 4,
    Conflict = 5,
    Failure = 6
}
```

### 5.1 Validation

Represents invalid input or failed validation rules.

Examples:

- Missing required values.
- Invalid field format.
- Invalid request structure.
- Domain input constraints.

Default HTTP mapping: 400 Bad Request.

### 5.2 Unauthorized

Represents an operation attempted without a valid authenticated identity when the failure is produced within an Application operation.

Default HTTP mapping: 401 Unauthorized.

Authentication middleware remains responsible for rejecting unauthenticated requests before Application execution when appropriate.

### 5.3 Forbidden

Represents an authenticated actor who does not have permission to perform the requested operation.

Default HTTP mapping: 403 Forbidden.

### 5.4 NotFound

Represents a requested resource or entity that does not exist within the authorized context.

Default HTTP mapping: 404 Not Found.

The implementation must avoid disclosing cross-Academy resource existence where doing so would violate the security model.

### 5.5 Conflict

Represents an operation that conflicts with the current resource or system state.

Examples:

- Duplicate resource identifiers.
- Invalid lifecycle transitions.
- Concurrent modification.
- Unique constraint conflicts representing expected business conflicts.

Default HTTP mapping: 409 Conflict.

### 5.6 Failure

Represents a known operational failure that does not fit the other categories.

Default HTTP mapping: 500 Internal Server Error when exposed through HTTP.

Unexpected technical exceptions should normally remain Exceptions rather than being silently converted into generic Failure Results.

---

## 6. Validation Errors

### 6.1 Multiple Errors

Validation must support multiple errors from a single operation.

A failed validation Result may contain multiple Error entries.

### 6.2 ValidationError

Where structured field-level details are required, use a dedicated validation error representation.

Conceptual structure:

```csharp
public sealed record ValidationError(
    string Code,
    string Message,
    string? PropertyName);
```

A validation failure may contain multiple ValidationError values.

### 6.3 Validation Ownership

- Domain owns domain invariants.
- Application owns use-case input validation and orchestration validation.
- Presentation owns HTTP request shape and transport-specific validation.
- Infrastructure validates technical configuration and persistence constraints.

The same invariant must not be implemented inconsistently across multiple layers.

### 6.4 FluentValidation

FluentValidation may be used in Application pipeline behaviors.

Its dependency belongs to the Application implementation.

The shared Result contract must not depend on FluentValidation types.

Validation failures are translated into the shared Result error representation.

---

## 7. Result Usage in Application

Every Application command and query returns Result or Result<T>.

Examples:

```csharp
Task<Result> Handle(
    ArchiveCourseCommand command,
    CancellationToken cancellationToken);

Task<Result<CourseDetailsDto>> Handle(
    GetCourseDetailsQuery query,
    CancellationToken cancellationToken);

Task<Result<PagedResult<CourseSummaryDto>>> Handle(
    SearchCoursesQuery query,
    CancellationToken cancellationToken);
```

### 7.1 Commands

Commands that do not return a value return Result.

Commands that return a created or modified resource representation return Result<T>.

### 7.2 Queries

Queries return Result<T>.

A query returning a collection returns a typed collection payload.

A paginated query returns Result<PagedResult<T>>.

### 7.3 No Null Failure

A missing entity must produce an explicit NotFound error.

A failed operation must not return:

- Null as a failure indicator.
- An empty object as a hidden failure.
- A default value that cannot be distinguished from valid data.

### 7.4 Successful Empty Results

An empty collection may be a successful query result when it is a valid business outcome.

It must not be confused with an error.

---

## 8. Pagination

### 8.1 PagedResult<T>

PagedResult<T> represents pagination metadata and the returned page of data.

Conceptual structure:

```csharp
public sealed class PagedResult<T>
{
    public IReadOnlyCollection<T> Items { get; }

    public int PageNumber { get; }

    public int PageSize { get; }

    public long TotalCount { get; }

    public long TotalPages { get; }

    public bool HasNextPage { get; }

    public bool HasPreviousPage { get; }
}
```

### 8.2 Pagination Rules

- PageNumber is one-based.
- PageSize must be greater than zero.
- PageSize must have an application-defined maximum.
- TotalCount represents the total matching records before pagination.
- TotalPages is derived from TotalCount and PageSize.
- Empty pages are valid when the requested page has no matching records.
- Ordering must be deterministic.

### 8.3 Separation from Result

PagedResult<T> is a successful data payload.

It does not represent failure.

Use:

```csharp
Result<PagedResult<CourseSummaryDto>>
```

Do not make PagedResult<T> inherit from Result.

---

## 9. Expected Failures and Exceptions

### 9.1 Expected Failures

Expected outcomes belong in Result.

Examples:

- Validation failures.
- Resource not found.
- Unauthorized operation.
- Forbidden operation.
- Business rule violation.
- Invalid lifecycle transition.
- Duplicate operation.
- Concurrency conflict.
- Expected external business rejection.

### 9.2 Unexpected Failures

Unexpected failures remain Exceptions.

Examples:

- Database connection failure.
- Unexpected database provider exception.
- Programming defects.
- Null reference defects.
- Broken infrastructure configuration.
- Unexpected external service failure.
- Unrecoverable internal state corruption.

### 9.3 No Exception-Based Normal Control Flow

Exceptions must not be used as the ordinary mechanism for handling expected business conditions.

Avoid throwing an exception simply because a Course is already archived or a resource does not exist.

Return the appropriate Result instead.

### 9.4 Domain Operations

Domain methods should enforce invariants.

Depending on the operation, they may:

- Return a domain-specific operation result.
- Return a shared Result where dependency direction and domain semantics justify it.
- Use a domain exception for exceptional invariant violations.

The shared Result standard must not force every internal domain method to return an Application-level Result.

Application use cases remain responsible for returning Result or Result<T>.

---

## 10. Custom Exception Hierarchy

BuildingBlocks provides a small technical exception foundation.

Conceptual hierarchy:

```text
CohesioException
├── InfrastructureException
├── ExternalServiceException
├── ConcurrencyException
└── ConfigurationException
```

### 10.1 CohesioException

The shared base for explicitly modeled Cohesio exceptions.

It may carry:

- Stable exception code.
- Safe diagnostic metadata.
- Inner exception.

It must not expose internal implementation details to API consumers.

### 10.2 InfrastructureException

Represents unexpected technical failures in infrastructure operations.

### 10.3 ExternalServiceException

Represents unexpected failures when interacting with an external service.

Expected business rejections from an external system should be represented as Results when appropriate.

### 10.4 ConcurrencyException

Represents persistence or execution concurrency failures that cannot be handled as an expected conflict at the immediate point of failure.

The Application boundary may translate recognized concurrency failures into Conflict Results.

### 10.5 ConfigurationException

Represents invalid or missing technical configuration that prevents an operation or application component from functioning correctly.

### 10.6 Module-Specific Exceptions

Modules may define additional exceptions where genuinely necessary.

Shared BuildingBlocks must not contain:

- CourseNotFoundException.
- PersonAlreadyExistsException.
- EnrollmentNotAllowedException.
- Other module-specific business exceptions.

Expected business outcomes should normally use module-owned Error codes.

---

## 11. Exception Handling Pipeline

Unexpected exceptions must be handled centrally.

### 11.1 Application Boundary

The Application execution pipeline may translate explicitly recognized infrastructure concurrency conditions into the corresponding Result when the operation can safely handle them.

Unexpected exceptions must propagate to centralized exception handling.

### 11.2 Presentation Boundary

ASP.NET Core exception handling middleware maps unhandled exceptions to standardized Problem Details responses.

### 11.3 Logging

Unexpected exceptions must be logged with appropriate diagnostic context.

Logs should include:

- Correlation identifier.
- Trace identifier.
- Operation or endpoint.
- Module context.
- Exception type.
- Relevant non-sensitive identifiers.

### 11.4 Information Disclosure

Production responses must not include:

- Stack traces.
- Database connection strings.
- SQL statements containing sensitive values.
- Internal file paths.
- Secret configuration.
- Raw exception details.

Detailed diagnostics belong in protected observability systems.

---

## 12. HTTP Mapping

HTTP mapping belongs exclusively to Presentation.

The initial default mapping is:

| ErrorType | HTTP Status |
|---|---:|
| Validation | 400 |
| Unauthorized | 401 |
| Forbidden | 403 |
| NotFound | 404 |
| Conflict | 409 |
| Failure | 500 |

### 12.1 Mapping Rules

Presentation maps Result errors to the appropriate HTTP response.

Domain and Application must not depend on:

- HttpStatusCode.
- IActionResult.
- IResult from ASP.NET Core.
- ProblemDetails.
- HttpContext.

### 12.2 Multiple Errors

When a Result contains multiple validation errors, the API response should preserve all relevant errors.

The response must remain consistent with the public API error contract.

### 12.3 Problem Details

Unexpected exceptions should use the standardized Problem Details response format.

Expected Result failures may use a consistent API error response contract, optionally integrated with Problem Details conventions.

### 12.4 Context-Sensitive Mapping

The default ErrorType mapping is the baseline.

Presentation may use more specific mapping when an explicit public API contract requires it.

Such exceptions must be documented and must not create inconsistent behavior between endpoints.

---

## 13. Error Code Ownership

### 13.1 Module Error Catalogs

Each module owns its own error definitions.

Examples:

```text
catalog.course.not_found
catalog.course.already_archived
catalog.course.invalid_visibility
catalog.course_version.invalid_state
catalog.course_version.publication_validation_failed
catalog.course_version.concurrent_update

people.person.not_found
people.person.already_archived

offerings.branch_course.unavailable
offerings.course_offering.conflict
```

### 13.2 Shared Error Codes

BuildingBlocks may define genuinely shared technical or application errors.

It must not centralize every business error.

### 13.3 Stability

Changing an error message must not require changing the error code.

Removing or changing an error code requires review of dependent clients and contracts.

---

## 14. Observability

Result failures and exceptions must be observable without logging sensitive data.

### 14.1 Expected Failures

Expected failures may be recorded using structured logs or metrics when operationally useful.

They should not automatically be logged as unexpected application errors.

### 14.2 Unexpected Exceptions

Unexpected exceptions must be logged with diagnostic information and correlation identifiers.

### 14.3 Metrics

Useful metrics may include:

- Validation failure counts.
- Authorization denial counts.
- Not-found rates.
- Conflict rates.
- Unexpected exception counts.
- External service failure rates.

Metrics must avoid high-cardinality labels containing arbitrary user data.

---

## 15. Testing Requirements

### 15.1 Result Tests

Verify:

- Success state.
- Failure state.
- Error collection immutability.
- Successful Result has no errors.
- Failed Result has at least one error.
- Result<T> value access behavior.
- Explicit factory methods.
- No implicit conversion behavior.

### 15.2 Error Tests

Verify:

- Stable codes.
- Error type classification.
- Multiple validation errors.
- Module error ownership.
- Safe public messages.

### 15.3 Pagination Tests

Verify:

- TotalPages calculation.
- Empty pages.
- First and last page behavior.
- Invalid page number.
- Invalid page size.
- Maximum page size.
- Deterministic ordering.

### 15.4 Exception Tests

Verify:

- Recognized concurrency translation.
- Unexpected exception propagation.
- Centralized exception handling.
- Problem Details output.
- Sensitive data is not exposed.
- Correct diagnostic logging.

### 15.5 HTTP Mapping Tests

Verify the default ErrorType-to-status mapping and all documented context-specific exceptions.

---

## 16. Architectural Constraints

1. Every Application use case returns Result or Result<T>.
2. Result<T> inherits from Result.
3. Results are immutable.
4. Explicit factory methods are mandatory.
5. Null is not a failure signal.
6. Expected failures use Results.
7. Unexpected technical failures use Exceptions.
8. Error codes are stable and machine-readable.
9. ErrorType is shared across modules.
10. Business error codes belong to their owning modules.
11. PagedResult<T> is separate from Result.
12. HTTP mapping belongs to Presentation.
13. Authentication middleware handles authentication before Application execution where appropriate.
14. Application authorization may return Unauthorized or Forbidden Results.
15. Unexpected exceptions are handled centrally.
16. Public responses never expose internal exception details.

---

## 17. Outcome

This standard provides a consistent contract for Application outcomes across Cohesio.

Expected business failures are explicit and predictable.

Unexpected technical failures remain visible through the exception and observability pipeline.

Modules retain ownership of their business errors while sharing the same Result, Error, pagination, and exception-handling foundations.
