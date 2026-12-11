# Cohesio Architecture Overview

- Status: Draft
- Version: 0.1
- Date: 2026-12-11

## 1. Architectural Style

Cohesio uses a Modular Monolith.

Each module has an explicit business responsibility and owns
its internal implementation.

Clean Architecture is applied within each module.

Vertical Slice Architecture organizes application use cases
where appropriate.

CQRS is applied selectively rather than imposed on every feature.

## 2. Initial Solution Structure

Each module is organized into four projects:

| Project | Responsibility |
|---|---|
| Domain | Entities, value objects, domain rules, domain events |
| Application | Use cases, application contracts, orchestration |
| Infrastructure | Persistence and external technical implementations |
| Presentation | HTTP endpoints and API contracts |

The solution also contains:

- API Host
- BuildingBlocks
- Architecture tests
- Module-specific tests

## 3. API Host

There is initially one deployable API Host.

It composes module Presentation projects and configures
application-wide middleware and services.

It does not own module business logic.

## 4. Module Boundaries

Each module owns its domain model and persistence context.

Modules must not directly manipulate another module's tables
or depend on another module's internal entities.

Communication between modules uses explicit contracts.

Cross-module integration may use in-process mechanisms initially.
Reliable asynchronous integration events and an Outbox pattern
will be introduced where business requirements justify them.

## 5. Data Ownership

The initial database strategy is one PostgreSQL database
with separate schemas and DbContexts per module.

Each module owns its schema and migrations.

Cross-module relationships are represented through identifiers
and explicit contracts rather than EF Core navigation
between module internals.

Cross-module foreign keys are evaluated case by case.

## 6. Tenant Isolation

Tenant context is resolved server-side.

Tenant isolation must be enforced in application authorization
and data access.

EF Core global query filters may provide additional protection,
but they are not the sole security boundary.

PostgreSQL Row-Level Security remains subject to evaluation.

## 7. Deployment

The initial deployment unit is the API Host and its composed modules.

Independent module deployment is a possible future evolution,
not an initial requirement.

## 8. Architecture Governance

Significant architectural decisions are recorded as ADRs.

Architecture tests enforce project dependency boundaries.

Changes to module ownership or dependency rules require
documented architectural review.

## 9. Related Decisions

- ADR-0001: Module-Owned Presentation Projects

## 10. Open Decisions

The following details require further specification:

- Exact module catalog and boundaries.
- Module registration contracts.
- Shared BuildingBlocks boundaries.
- Cross-module transaction strategy.
- Domain and integration event conventions.
- Database migration orchestration.
- Authentication and authorization integration.
- API versioning and OpenAPI strategy.
- Tenant isolation enforcement details.
- Independent deployment extraction criteria.

## SaaS Operating Model

Cohesio follows an Academy-isolated SaaS architecture.

The detailed operating model, including Control Plane, Academy Data
Plane, central user directory projections, and background processing,
is documented in [SaaS Operating Model](saas-operating-model.md).

The governing architectural decision is
[ADR-0002](../04-architecture-decisions/ADR-0002-academy-isolated-saas-architecture.md).

## Identity and Access Management

Cohesio maintains separate Platform and Academy IAM modules. Their boundaries, ownership, persistence, and integration with Tenancy are defined in [IAM Module Boundaries](iam-module-boundaries.md).

The decision is recorded in [ADR-0003](../04-architecture-decisions/ADR-0003-separated-platform-and-academy-iam.md).

## Authorization Model

Cohesio uses contextual permission-based authorization with organizational scope and resource-level policies. See [Authorization Model](authorization-model.md) and [ADR-0004](../04-architecture-decisions/ADR-0004-authorization-foundation.md).
