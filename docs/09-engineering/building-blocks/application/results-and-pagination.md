# Results and Pagination

**Document ID:** COH-ENG-BB-APPLICATION-RESULTS-PAGINATION  
**Version:** 1.0  
**Status:** Implementation Documentation

## 1. Purpose

This document describes the shared result and pagination contracts
provided by Cohesio.BuildingBlocks.Application.

## 2. Result

Result represents the outcome of an application operation
that does not return a value.

It provides:

- IsSuccess
- IsFailure
- Error

Example:

```csharp
public async Task<Result> DeleteCourseAsync(
    Guid courseId,
    CancellationToken cancellationToken)
{
    // Execute the operation.

    return Result.Success();
}
```

Use Result for operations such as deleting a resource or
changing a status when no response value is required.

## 3. Result<TValue>

Result<TValue> represents an operation outcome that includes
a returned value.

It inherits the non-generic Result contract.

Example:

```csharp
public async Task<Result<CourseDto>> GetCourseAsync(
    Guid courseId,
    CancellationToken cancellationToken)
{
    var course = await repository.GetAsync(
        courseId,
        cancellationToken);

    if (course is null)
    {
        return Result.Failure<CourseDto>(
            Error.NotFound(
                CourseErrorCodes.NotFound,
                "Course was not found."));
    }

    return Result.Success(course);
}
```

A failed generic result must not expose a successful value.

A successful generic result must contain a valid value.

## 4. Error

Error represents an expected application error.

It contains:

- Code
- Message
- ErrorType

Error.None represents the absence of an error.

Error uses IErrorCode for strongly defined error codes.

## 5. ErrorType

The shared error classifications are:

| Type | Meaning |
|---|---|
| Failure | General application failure |
| Validation | Invalid application input |
| Unauthorized | Authentication is required |
| Forbidden | Operation is not permitted |
| NotFound | Requested resource does not exist |
| Conflict | Operation conflicts with existing state |

These classifications are application-level concepts.
The Presentation layer maps them to appropriate HTTP responses.

## 6. IErrorCode

IErrorCode provides a shared contract for application error codes.

Example:

```csharp
public interface IErrorCode
{
    string Value { get; }
}
```

Modules can define their own error-code values while using
the shared Error contract.

## 7. PagedResult<T>

PagedResult<T> represents the output of a paginated operation.

It contains:

- Items
- TotalCount
- PageNumber
- PageSize
- TotalPages
- HasPrevious
- HasNext

Example:

```csharp
var result = PagedResult<CourseDto>.Success(
    items,
    totalCount,
    pageNumber,
    pageSize);
```

TotalPages is calculated from TotalCount and PageSize.

The result should protect its collection from unintended
external modification.

## 8. PaginationRequest

PaginationRequest represents pagination input.

It contains:

- PageNumber
- PageSize

Example:

```csharp
var pagination = new PaginationRequest(
    pageNumber: 1,
    pageSize: 20);
```

The constructor enforces:

- PageNumber must be greater than zero.
- PageSize must be greater than zero.

These are structural invariants of the request.

No arbitrary maximum page size is imposed by this contract.
Additional limits should only be introduced when an actual
application requirement defines them.

## 9. IPagedQuery

IPagedQuery identifies a query that supports pagination.

```csharp
public interface IPagedQuery
{
    PaginationRequest Pagination { get; }
}
```

Example:

```csharp
public sealed record GetCoursesQuery(
    PaginationRequest Pagination)
    : IQuery<PagedResult<CourseDto>>, IPagedQuery;
```

The query defines its result type through IQuery.
IPagedQuery only identifies and exposes pagination input.

## 10. Responsibilities

| Component | Responsibility |
|---|---|
| Result | Operation outcome without data |
| Result<TValue> | Operation outcome with data |
| Error | Error information |
| ErrorType | Error classification |
| IErrorCode | Error code contract |
| PagedResult<T> | Paginated output |
| PaginationRequest | Paginated input |
| IPagedQuery | Identifies paginated queries |

## 11. Presentation Boundary

Result types are not HTTP response models.

The Presentation layer maps application results to HTTP
status codes and response representations.

Application code must not return IActionResult or HTTP-specific
response types.
