# BuildingBlocks.Application

**Document ID:** COH-ENG-BB-APPLICATION-README  
**Version:** 1.0  
**Status:** Implementation Documentation

## 1. Purpose

Cohesio.BuildingBlocks.Application provides shared application-layer
contracts, abstractions, result handling, and application behaviors.

It establishes consistent conventions for application use cases
across Cohesio modules.

The project provides technical application building blocks.
It does not contain business-specific module functionality.

## 2. Responsibilities

The Application layer is responsible for:

- Defining command and query contracts.
- Defining application result and error contracts.
- Coordinating application use cases.
- Defining application-facing abstractions.
- Defining domain and integration event handling contracts.
- Defining pagination contracts.
- Implementing application pipeline behaviors.
- Coordinating idempotent command execution.

It does not implement database persistence, external messaging
transport, HTTP endpoints, or infrastructure integrations.

## 3. Project Position

Application depends on Domain.

Infrastructure implements Application abstractions where
infrastructure-specific behavior is required.

The API Host composes the application and infrastructure services.

Dependency direction:

    API Host
       |
       v
    Application
       |
       v
     Domain

    Infrastructure
       |
       +----> Application
       |
       +----> Domain

Domain must never depend on Application or Infrastructure.

## 4. Main Components

| Area | Responsibility |
|---|---|
| Results | Standard operation outcomes |
| Exceptions | Application-level exceptional conditions |
| Messaging | Command, query, and handler contracts |
| Pagination | Shared pagination input and output |
| Behaviors | Validation, logging, and performance |
| Actor | Current executing actor abstraction |
| Time | Clock abstraction |
| Unit of Work | Persistence coordination contract |
| Domain Events | Local domain-event dispatch contracts |
| Integration Events | Cross-boundary event contracts |
| Idempotency | Duplicate command execution coordination |

## 5. Documentation

- application-responsibilities.md
- results-and-pagination.md
- messaging-and-behaviors.md
- application-abstractions.md
- idempotency.md
- testing-and-completion.md

## 6. Implementation Status

### Implemented or previously completed

- Result and Result<TValue>.
- Error and ErrorType.
- IErrorCode.
- PagedResult<T>.
- PaginationRequest.
- IPagedQuery.
- Application messaging contracts.
- ICurrentActor.
- IClock.
- IUnitOfWork.
- Domain event contracts.
- Integration event contracts.
- Application pipeline behavior implementations.

These components still require a consolidated review and test verification.

### In progress

- Idempotency contracts and lifecycle.
- Final pipeline behavior review.
- Pagination contract review.

### Not yet finalized

- Application dependency injection registration.
- Complete Application test suite.
- Final architecture and build verification.

## 7. Completion Criteria

The Application project is considered complete when:

1. All agreed contracts are implemented and reviewed.
2. Dependencies respect architectural boundaries.
3. Pipeline behaviors are registered correctly.
4. Dependency injection is implemented.
5. Unit tests cover the implemented components.
6. Tests pass.
7. The project builds successfully.
8. Architecture tests verify dependency direction.
