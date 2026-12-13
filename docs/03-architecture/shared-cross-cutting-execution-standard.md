# Shared Cross-Cutting Execution Standard

**Document ID:** COH-ARCH-CROSS-CUTTING  
**Version:** 0.1  
**Status:** Approved Design Baseline  
**Scope:** All Cohesio Modules  
**System:** Cohesio

---

## 1. Purpose

This document establishes the shared execution standards for cross-cutting concerns across Cohesio.

Its objectives are to:

- Standardize how Application use cases execute and return outcomes.
- Standardize public API response contracts.
- Define the responsibilities of middleware, pipeline behaviors, filters, and interceptors.
- Establish consistent exception handling.
- Define the execution order of Application pipeline behaviors.
- Prevent duplicated cross-cutting implementations.
- Keep shared infrastructure reusable across modules.
- Preserve clear separation between Domain, Application, Infrastructure, Presentation, and API Host responsibilities.

This standard complements the existing Result and Error Handling Standard.

It does not replace previously approved architecture decisions or modify existing module-specific requirements.

---

## 2. Architectural Principles

All cross-cutting implementations must follow these principles.

### 2.1 One Responsibility, One Primary Boundary

Every cross-cutting concern must have one clearly defined primary execution boundary.

Examples:

- HTTP request concerns belong to Middleware.
- Application use-case concerns belong to Pipeline Behaviors.
- Persistence concerns belong to Infrastructure and EF Core Interceptors.
- HTTP endpoint-specific concerns belong to Presentation.
- Business reactions to state changes belong to Domain Events and their handlers.

A concern must not be implemented independently in multiple layers without an explicit architectural reason.

### 2.2 Consistent Contracts

Cohesio uses standardized contracts at its architectural boundaries.

The two most important contracts are:

1. Application Result Contract.
2. Public API Response Contract.

Every module must follow these contracts.

### 2.3 Framework Independence

Domain must not depend on:

- ASP.NET Core.
- MediatR.
- Entity Framework Core.
- HTTP request or response types.
- Infrastructure implementations.

Application may depend on approved Application abstractions but must not depend on HTTP-specific response types.

### 2.4 Reusability

Shared components belong in the appropriate BuildingBlocks project.

Module-specific business behavior remains owned by its module.

BuildingBlocks must not become a dependency container for unrelated business logic.

### 2.5 Explicit Execution

Cross-cutting behavior must have predictable execution order.

No behavior should execute implicitly in an unexpected layer.

---

## 3. Standardized Return Contracts

### 3.1 Application Contract

Every Application use case must return one of:

- `Result`
- `Result<T>`

This applies to:

- Commands.
- Queries.
- Application operations.
- Read operations.
- Write operations.
- Administrative operations.
- Module workflows.
- Use cases invoked by API endpoints.
- Use cases invoked by background processes.

Examples:

```csharp
Task<Result> ArchiveCourseAsync(
    ArchiveCourseCommand command,
    CancellationToken cancellationToken);

Task<Result<CourseDetailsDto>> GetCourseAsync(
    GetCourseQuery query,
    CancellationToken cancellationToken);

Task<Result<PagedResult<CourseSummaryDto>>> SearchCoursesAsync(
    SearchCoursesQuery query,
    CancellationToken cancellationToken);
```

Application use cases must not expose inconsistent return conventions such as:

- Returning an entity directly.
- Returning a DTO directly.
- Returning null to indicate failure.
- Returning an exception for an expected business outcome.
- Returning different custom response types for equivalent operations.

The shared Result contract is mandatory at the Application use-case boundary.

### 3.2 Public API Contract

All public API endpoints must expose a consistent response structure.

The API must not expose different response envelopes simply because endpoints belong to different modules or were implemented by different developers.

The Presentation layer maps Application Results into the standardized API response contract.

### 3.3 Application Result Is Not an HTTP Response

The shared Result type and ASP.NET Core HTTP result abstractions serve different purposes.

- `Result<T>` represents the outcome of an Application operation.
- ASP.NET Core `IResult`, `ActionResult<T>`, or typed HTTP results represent HTTP responses.

The API Host and module Presentation projects may use ASP.NET Core response abstractions.

They must not force these abstractions into Application or Domain.

### 3.4 Internal Methods

This standard does not require every method in the entire codebase to return Result.

The following are not automatically required to return Result:

- Constructors.
- Property getters.
- Private helper methods.
- Value object operations.
- Collection operations.
- Pure calculations.
- Low-level infrastructure methods.
- Internal framework callbacks.

Result standardization applies to defined Application use-case boundaries and their public API contracts.

This distinction preserves consistency without introducing unnecessary complexity.

---

## 4. Standard API Response Envelope

### 4.1 Purpose

The API response envelope provides one predictable structure for successful and failed HTTP operations.

It is a transport contract owned by BuildingBlocks.Presentation.

Conceptual success response:

```json
{
  "success": true,
  "data": {
    "id": "course-id",
    "title": "Introduction to Programming"
  },
  "errors": [],
  "traceId": "request-trace-id"
}
```

Conceptual failure response:

```json
{
  "success": false,
  "data": null,
  "errors": [
    {
      "code": "catalog.course.not_found",
      "message": "The requested course was not found.",
      "type": "NotFound"
    }
  ],
  "traceId": "request-trace-id"
}
```

### 4.2 Conceptual Contract

The shared presentation contract should follow this structure:

```csharp
public sealed record ApiResponse<T>(
    bool Success,
    T? Data,
    IReadOnlyCollection<ApiError> Errors,
    string? TraceId);
```

```csharp
public sealed record ApiError(
    string Code,
    string Message,
    string Type);
```

The actual implementation may introduce separate success and failure representations if that provides stronger type safety.

However, the serialized public response structure must remain consistent.

### 4.3 Successful Operations

Successful operations return:

- `success = true`
- A data value when the operation returns data.
- An empty errors collection.
- A trace identifier when available.

For commands that return no data, the API may return a standardized success response without a meaningful data payload.

### 4.4 Failed Operations

Failed operations return:

- `success = false`
- `data = null`
- One or more structured errors.
- A trace identifier when available.

The API must preserve stable Application error codes.

### 4.5 Pagination

Paginated responses use the same envelope.

Pagination metadata remains part of the data payload through `PagedResult<T>`.

Example:

```json
{
  "success": true,
  "data": {
    "items": [],
    "pageNumber": 1,
    "pageSize": 20,
    "totalCount": 0,
    "totalPages": 0,
    "hasNextPage": false,
    "hasPreviousPage": false
  },
  "errors": [],
  "traceId": "request-trace-id"
}
```

### 4.6 HTTP Status Codes

The response envelope does not replace HTTP semantics.

The API must still return the appropriate HTTP status code.

The initial mapping follows the Result and Error Handling Standard:

| Error Type | HTTP Status |
|---|---:|
| Validation | 400 |
| Unauthorized | 401 |
| Forbidden | 403 |
| NotFound | 404 |
| Conflict | 409 |
| Failure | 500 |

Successful operations use the appropriate success status:

- 200 OK.
- 201 Created.
- 202 Accepted.
- 204 No Content.

The selected status must reflect the actual HTTP operation.

### 4.7 Consistency Across Modules

Every module must use the shared API response mapping.

A module must not independently introduce:

- Different error envelope structures.
- Different property names for equivalent fields.
- Different error-code conventions.
- Different pagination response structures.
- Custom success wrappers for ordinary operations.

A documented API contract exception requires architectural review.

---

## 5. Cross-Cutting Execution Boundaries

Each mechanism has a defined responsibility.

| Mechanism | Primary Responsibility | Layer |
|---|---|---|
| Middleware | HTTP request-wide concerns | API Host |
| Pipeline Behaviors | Application use-case concerns | BuildingBlocks.Application |
| Endpoint Filters | Minimal API endpoint-specific concerns | Presentation |
| MVC Filters | MVC-specific concerns | Presentation |
| EF Core Interceptors | Persistence-related concerns | Infrastructure |
| Domain Events | Internal business reactions | Domain/Application |
| Integration Event Dispatcher | Reliable external communication | Infrastructure |
| Background Workers | Asynchronous and scheduled processing | Infrastructure |

These mechanisms are complementary, not interchangeable.

---

## 6. ASP.NET Core Middleware

### 6.1 Ownership

The API Host owns the global HTTP middleware pipeline.

Middleware is responsible for concerns that apply to HTTP requests independently of individual Application use cases.

### 6.2 Responsibilities

The initial middleware responsibilities include:

- Global exception handling.
- Authentication.
- Request correlation and tracing.
- Request logging.
- Rate limiting.
- CORS.
- Standard HTTP security headers where applicable.

### 6.3 Authentication

Authentication middleware establishes the authenticated request identity.

It validates credentials or tokens using the configured authentication mechanism.

Missing or invalid authentication is rejected at the HTTP boundary when required.

Authentication middleware must not implement module-specific business authorization.

### 6.4 Exception Handling

A single centralized exception-handling mechanism must translate unexpected exceptions into standardized Problem Details responses.

It must:

- Log unexpected exceptions.
- Preserve correlation and trace identifiers.
- Avoid exposing sensitive internal details.
- Return consistent error responses.
- Avoid swallowing unexpected exceptions silently.

Expected Application failures are not exceptions and must be mapped through the Result response mapper.

### 6.5 Request Correlation

Every request should have a correlation or trace identifier.

The identifier must be available to:

- Request logs.
- Application execution diagnostics.
- Exception handling.
- Relevant background processing.
- API response metadata where appropriate.

Correlation identifiers are diagnostic metadata, not authorization evidence.

### 6.6 Middleware Restrictions

Middleware must not:

- Access module repositories to implement business rules.
- Duplicate Application authorization logic.
- Execute module-specific workflows.
- Convert every exception into a successful HTTP response.
- Implement persistence auditing that belongs to EF Core Infrastructure.

---

## 7. Application Pipeline Behaviors

### 7.1 Ownership

Shared Application pipeline behaviors belong in:

`Cohesio.BuildingBlocks.Application`

They apply to Application requests executed through the shared mediator pipeline.

### 7.2 Initial Behavior Set

The standard behavior set includes:

1. Logging and tracing.
2. Validation.
3. Authorization.
4. Transaction and Unit of Work coordination.
5. Performance monitoring.

Domain event dispatch coordination is part of transaction and Unit of Work processing.

Not every behavior must be enabled for every request.

### 7.3 Logging and Tracing Behavior

Responsible for:

- Identifying the executing request.
- Recording execution duration.
- Recording relevant operation metadata.
- Propagating trace context.
- Recording successful and failed outcomes where appropriate.

It must not log passwords, tokens, secrets, or sensitive payloads.

### 7.4 Validation Behavior

Responsible for executing registered Application validators before the use case handler.

It must:

- Collect validation failures.
- Convert them into shared Result errors.
- Support multiple validation errors.
- Stop handler execution when validation fails.

Validation behavior must not depend on HTTP request types.

### 7.5 Authorization Behavior

Responsible for enforcing Application-level authorization policies before executing the use case handler.

It must:

- Resolve the current actor through an Application abstraction.
- Evaluate the required permissions and scopes.
- Enforce contextual authorization.
- Return Forbidden or Unauthorized Results where appropriate.
- Fail closed when authorization cannot be established.

Module-specific authorization requirements remain owned by their modules.

The shared behavior provides execution infrastructure, not a universal business permission catalog.

Authentication middleware remains responsible for authentication at the HTTP boundary.

### 7.6 Transaction and Unit of Work Behavior

Responsible for coordinating transactional Application operations.

It must:

- Begin transactions where required.
- Execute the Application operation.
- Coordinate domain event dispatch.
- Coordinate Outbox persistence.
- Commit only when the operation succeeds.
- Roll back when execution fails.

The exact transaction and domain event lifecycle must follow the approved Unit of Work and Outbox standards.

Queries must not automatically open write transactions.

The behavior must support operations that explicitly do not require a database transaction.

### 7.7 Performance Behavior

Responsible for monitoring Application request execution duration.

It may:

- Measure execution time.
- Record slow operations.
- Emit metrics.
- Include operation and trace identifiers.

It must not become a second logging implementation with duplicated responsibilities.

### 7.8 Behavior Reuse

Shared behaviors belong in BuildingBlocks.Application when their logic is genuinely reusable.

A module may define additional behaviors when they represent module-specific application concerns.

A module-specific behavior must not be moved into BuildingBlocks merely to make it appear globally reusable.

---

## 8. Pipeline Execution Order

The initial logical execution order is:

```text
Application Request
       |
       v
Logging / Tracing
       |
       v
Validation
       |
       v
Authorization
       |
       v
Performance Measurement
       |
       v
Transaction / Unit of Work
       |
       v
Application Handler
       |
       v
Domain Event Coordination
       |
       v
Outbox Persistence
       |
       v
Transaction Commit
       |
       v
Result Returned
```

### 8.1 Ordering Rules

- Logging and tracing must surround the operation.
- Validation must execute before the handler.
- Authorization must execute before the handler.
- Authorization must not be bypassed by a request that skips validation.
- Transaction creation must happen only after pre-handler checks succeed.
- Domain event coordination must participate in the transaction lifecycle.
- Outbox records must be persisted atomically with their originating changes.
- Transaction commit must not occur after a failed operation.
- Unexpected exceptions must propagate to centralized exception handling.

### 8.2 Implementation Ordering

The diagram defines logical responsibility order.

Actual MediatR registration and nesting must be tested to ensure the runtime execution order matches the intended order.

A behavior must not assume it is outermost or innermost without an explicit registration contract.

### 8.3 Request-Specific Behavior

Some behaviors may be conditionally applied.

Examples:

- Read-only queries do not require write transactions.
- Public operations may not require an authenticated actor.
- Some operations may require specialized authorization policies.
- Some operations may explicitly disable transaction coordination when no transactional resource is involved.

Conditional execution must be explicit and documented.

---

## 9. Endpoint Filters and MVC Filters

### 9.1 General Rule

Endpoint Filters and MVC Filters belong to Presentation.

They are not replacements for Application pipeline behaviors.

### 9.2 Endpoint Filters

Endpoint Filters may be used for concerns specific to Minimal API endpoints.

Examples:

- Endpoint-specific input adaptation.
- HTTP-specific metadata handling.
- Specialized request or response behavior.
- Endpoint-specific instrumentation where middleware is insufficient.

They must not implement business rules that belong in Application or Domain.

### 9.3 MVC Filters

MVC Filters may be used when a module uses MVC controllers and a concern specifically belongs to the MVC action lifecycle.

They must not duplicate global middleware responsibilities.

### 9.4 Avoid Unnecessary Filters

Cohesio should not introduce filters simply because the framework provides them.

A concern should use the narrowest correct execution boundary.

For example:

- Authentication belongs to middleware.
- Use-case authorization belongs to Application.
- Request validation belongs to the Application validation pipeline where applicable.
- HTTP-specific response formatting belongs to Presentation.

---

## 10. EF Core Interceptors

### 10.1 Ownership

EF Core interceptors belong to Infrastructure.

They must not be referenced directly by Domain or Application.

### 10.2 Auditing Interceptor

The shared auditing implementation follows the Entity, Aggregate, and Auditing Standard.

It is responsible for:

- Setting CreatedAtUtc on new entities.
- Setting CreatedBy on new entities.
- Setting ModifiedAtUtc on updates.
- Setting ModifiedBy on updates.
- Preserving original creation metadata.
- Using the current actor abstraction.
- Supporting system and service actors.

### 10.3 Persistence-Level Responsibilities

Other interceptors may be introduced for genuine EF Core technical concerns.

Examples:

- Persistence diagnostics.
- Command instrumentation.
- Provider-specific persistence behavior.

### 10.4 Restrictions

Interceptors must not:

- Implement business workflows.
- Make external HTTP calls.
- Publish integration events directly.
- Replace aggregate invariant enforcement.
- Hide unexpected persistence failures.
- Create independent transactions outside the approved Unit of Work.

### 10.5 Transaction Consistency

Audit metadata, aggregate changes, and Outbox records must participate in the same appropriate persistence transaction.

---

## 11. Domain Events and Integration Events

### 11.1 Domain Events

Domain Events represent facts that occurred inside the domain.

They are owned by the Domain model and collected by Aggregate Roots.

They must not depend on:

- MediatR.
- EF Core.
- ASP.NET Core.
- Message broker libraries.

### 11.2 Internal Event Handling

Application-level infrastructure coordinates internal Domain Event handlers.

Internal handlers may:

- Coordinate local business reactions.
- Update other aggregates through approved Application abstractions.
- Produce integration events for later publication.

Internal handlers must not perform uncontrolled external side effects.

### 11.3 Integration Events

Integration Events represent facts intended for communication beyond the owning module or bounded context.

They must use explicit contracts.

They must not expose internal domain entities or persistence models.

### 11.4 Outbox Dispatcher

The Outbox Dispatcher runs outside the HTTP request pipeline.

It is responsible for:

- Retrieving pending Outbox messages.
- Publishing integration events.
- Recording delivery outcomes.
- Applying retry policies.
- Handling poison messages and dead-letter workflows.
- Supporting operational reconciliation.

It must assume at-least-once delivery.

### 11.5 Inbox and Idempotency

Consumers must use Inbox or equivalent idempotency mechanisms where required.

Duplicate message delivery must not produce duplicate business effects.

---

## 12. Background Workers and Scheduled Jobs

### 12.1 Ownership

Background workers and scheduled jobs belong to Infrastructure or the appropriate module execution infrastructure.

They do not run inside the HTTP middleware pipeline.

### 12.2 Responsibilities

They may execute:

- Outbox dispatch.
- Inbox processing.
- Scheduled lifecycle transitions.
- Retry and reconciliation.
- Cleanup operations.
- Scheduled module workflows.

### 12.3 Application Reuse

Background workers should invoke Application use cases rather than bypassing Application and directly manipulating domain persistence.

The same Application Result contract applies.

### 12.4 Failure Handling

Background processing must distinguish:

- Expected business rejection.
- Transient technical failure.
- Permanent technical failure.
- Retryable operation.
- Non-retryable operation.

Retry policies must not blindly retry permanent business failures.

### 12.5 Actor Context

System-initiated operations must use an explicit System or Service actor reference where auditing is required.

They must not fabricate a human actor identity.

---

## 13. Shared BuildingBlocks Placement

The initial project placement is:

### 13.1 Cohesio.BuildingBlocks.Domain

Contains:

- Shared domain abstractions.
- Base Entity and Aggregate Root abstractions.
- Domain event contracts.
- Shared domain-level primitives where genuinely appropriate.

Must not contain:

- ASP.NET Core components.
- MediatR behaviors.
- EF Core interceptors.
- HTTP response contracts.

### 13.2 Cohesio.BuildingBlocks.Application

Contains:

- Result and Result<T>.
- Error contracts.
- PagedResult<T>.
- Application abstractions.
- Current actor abstractions.
- Shared pipeline behavior implementations.
- Application-level execution contracts.
- Unit of Work abstractions where appropriate.

Must not contain:

- ASP.NET Core HTTP response types.
- EF Core implementation details.
- Database provider-specific implementations.

### 13.3 Cohesio.BuildingBlocks.Infrastructure

Contains:

- EF Core auditing interceptor implementations.
- Persistence infrastructure.
- Unit of Work implementations.
- Domain event dispatch coordination.
- Outbox and Inbox infrastructure.
- Background dispatch infrastructure.
- Technical exception implementations where appropriate.

Must not contain module-specific business workflows.

### 13.4 Cohesio.BuildingBlocks.Presentation

Contains:

- Shared API response contracts.
- Result-to-HTTP mapping.
- Presentation-level error mapping.
- Shared endpoint or MVC presentation abstractions where appropriate.
- Presentation-specific validation and response helpers.

Must not contain Application business rules.

### 13.5 API Host

The API Host owns:

- Global middleware registration.
- Authentication configuration.
- Dependency injection composition.
- Application pipeline composition.
- Module Presentation endpoint registration.
- Global exception handling.
- Application startup and configuration.

It must not become the owner of module business logic.

---

## 14. Dependency Rules

The following dependency rules are mandatory:

1. BuildingBlocks.Domain does not depend on other BuildingBlocks projects.
2. BuildingBlocks.Application may depend on BuildingBlocks.Domain.
3. BuildingBlocks.Infrastructure may depend on BuildingBlocks.Domain and BuildingBlocks.Application.
4. BuildingBlocks.Presentation may depend on BuildingBlocks.Application and ASP.NET Core abstractions.
5. Module.Domain depends on BuildingBlocks.Domain.
6. Module.Application depends on its Domain and BuildingBlocks.Application.
7. Module.Infrastructure depends on its Domain, Application, and BuildingBlocks.Infrastructure.
8. Module.Presentation depends on its Application and BuildingBlocks.Presentation.
9. API Host composes module Presentation projects and required infrastructure implementations.
10. BuildingBlocks must never depend on business modules.
11. Domain must never depend on Presentation or Infrastructure.
12. Application must never depend on HTTP response implementations.

Module-specific implementation dependencies must follow the same direction.

---

## 15. Security Requirements

Cross-cutting components must preserve the Cohesio authorization model.

- Authentication and authorization are separate responsibilities.
- HTTP authentication does not establish permission to access every module resource.
- Application authorization must evaluate the correct identity context and scope.
- Client-supplied identifiers never establish authorization.
- Cross-Academy access is denied by default.
- Authorization failures return standardized Result errors.
- Sensitive values must not be logged.
- Trace and correlation identifiers are not security credentials.
- Background operations must use explicit system or service identities.
- Public API responses must not disclose protected resource existence where prohibited by the authorization model.

---

## 16. Testing Requirements

Cross-cutting components must have independent tests and integration tests.

### 16.1 Result and API Mapping

Verify:

- Successful Result mapping.
- Failed Result mapping.
- Correct HTTP status mapping.
- Stable error codes.
- Multiple validation errors.
- Consistent response envelopes across modules.
- Pagination response structure.
- Trace identifier propagation.
- Empty command response behavior.

### 16.2 Pipeline Behaviors

Verify:

- Validation executes before the handler.
- Invalid requests do not execute handlers.
- Authorization executes before the handler.
- Unauthorized operations do not execute handlers.
- Transaction behavior wraps only applicable operations.
- Failed operations do not commit transactions.
- Exceptions propagate correctly.
- Behavior execution order matches the approved contract.

### 16.3 Middleware

Verify:

- Authentication behavior.
- Global exception handling.
- Problem Details responses.
- Correlation identifiers.
- Sensitive information is not exposed.
- Request logging does not disclose secrets.

### 16.4 Filters

Verify only the HTTP-specific behavior actually implemented.

Ensure filters do not duplicate middleware or Application responsibilities.

### 16.5 EF Core Interceptors

Verify:

- Creation audit metadata.
- Modification audit metadata.
- Original creation metadata preservation.
- System actor support.
- Transaction participation.
- No unauthorized mutation of audit metadata.

### 16.6 Background Processing

Verify:

- Retry behavior.
- Idempotency.
- Outbox dispatch.
- Inbox processing.
- System actor propagation.
- Failure classification.
- Reconciliation behavior.

### 16.7 Architecture Tests

Architecture tests should verify:

- Project dependency direction.
- Domain independence from frameworks.
- Application independence from HTTP.
- BuildingBlocks independence from modules.
- Consistent use-case return contracts.
- Shared response mapping usage.

---

## 17. Architectural Constraints

1. Every Application use case returns Result or Result<T>.
2. Every public API endpoint uses the standardized API response contract.
3. Application Result and HTTP response types remain separate.
4. Result-to-HTTP mapping is centralized.
5. Middleware owns request-wide HTTP concerns.
6. Pipeline Behaviors own Application execution concerns.
7. Endpoint and MVC Filters own only HTTP endpoint-specific concerns.
8. EF Core Interceptors own persistence-specific technical concerns.
9. Domain Events represent internal business facts.
10. Integration Events represent explicit cross-boundary communication.
11. Background workers reuse Application use cases.
12. Cross-cutting concerns must not be duplicated across boundaries.
13. Pipeline execution order must be deterministic and tested.
14. Shared components belong in the correct BuildingBlocks project.
15. Module-specific business rules remain module-owned.
16. Unexpected exceptions propagate to centralized exception handling.
17. Expected business failures use standardized Result contracts.

---

## 18. Outcome

This standard establishes a consistent execution model across Cohesio.

Application developers work with predictable Result contracts.

Presentation developers expose predictable API response contracts.

Frontend developers and API consumers interact with consistent success and error structures.

Infrastructure developers implement persistence and background concerns at their proper boundaries.

Future developers can understand where a responsibility belongs without discovering a different convention in every module.

The result is a system with consistent contracts, explicit execution boundaries, reusable infrastructure, and reduced integration complexity.
