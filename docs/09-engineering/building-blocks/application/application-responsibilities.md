# Application Layer Responsibilities

**Document ID:** COH-ENG-BB-APPLICATION-RESPONSIBILITIES  
**Version:** 1.0  
**Status:** Implementation Standard

## 1. Purpose

This document defines the responsibilities and boundaries of
Cohesio.BuildingBlocks.Application.

The Application layer coordinates use cases without depending
on infrastructure implementation details.

## 2. Dependency Rules

Application may depend on:

- Cohesio.BuildingBlocks.Domain.
- Required application-level libraries.
- Required framework abstractions.

Application must not depend on:

- EF Core implementations.
- PostgreSQL-specific APIs.
- ASP.NET Core HTTP context.
- Database providers.
- External messaging transports.
- Concrete infrastructure services.

Infrastructure implements application-facing contracts.

## 3. Application Responsibilities

### 3.1 Use Case Contracts

Application defines:

- Commands.
- Queries.
- Command handlers.
- Query handlers.

Commands represent operations that may change state.

Queries represent operations that retrieve information.

### 3.2 Operation Results

Application uses Result and Result<TValue> to represent
expected operation outcomes.

Expected failures should not require exceptions.

### 3.3 Validation

Application validates incoming use-case requests before
executing their handlers.

FluentValidation is used through application pipeline behaviors.

### 3.4 Current Actor

ICurrentActor provides information about the actor executing
the current operation.

Application use cases must not depend directly on HTTP context
or authentication implementation details.

### 3.5 Time

IClock provides the current UTC time.

Time-dependent application logic should use this abstraction
instead of directly reading the system clock.

Persisted timestamps use DateTimeOffset.

### 3.6 Unit of Work

IUnitOfWork defines an application-facing persistence
coordination contract.

Its implementation belongs to Infrastructure.

The transaction boundary must be coordinated with the
persistence implementation.

### 3.7 Domain Events

Application defines the contracts required to dispatch
and handle domain events.

Domain entities and aggregate roots collect domain events.

The dispatcher coordinates their delivery to handlers.

### 3.8 Integration Events

Application defines contracts for translating domain events
into integration events and handling integration events.

Transport, Outbox, Inbox, and persistence implementations
belong to Infrastructure.

### 3.9 Idempotency

Application coordinates idempotent command execution.

IIdempotencyStore defines the persistence boundary.

Infrastructure provides atomic storage and concurrency handling.

## 4. Responsibilities That Do Not Belong Here

Application must not:

- Implement database repositories.
- Configure EF Core entity mappings.
- Manage database migrations.
- Publish messages through a concrete broker.
- Implement HTTP controllers.
- Contain module-specific business rules.
- Depend on concrete Infrastructure implementations.

## 5. Design Principles

### Explicit Contracts

Use explicit interfaces for capabilities that cross architectural
boundaries.

### Single Responsibility

Each abstraction should own one clear responsibility.

### No Speculative Abstractions

Do not introduce generic frameworks or additional layers without
an actual requirement.

### Dependency Inversion

Application defines the contracts it requires.
Infrastructure implements infrastructure-dependent contracts.

### Testability

Application logic should be testable without requiring a real
database, HTTP server, or external message broker.
