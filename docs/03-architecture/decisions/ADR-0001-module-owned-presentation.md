# ADR-0001: Module-Owned Presentation Projects

- Status: Accepted
- Date: 2026-12-11
- Decision type: Architecture

## Context

Cohesio is designed as a modular monolith.

Each business module must have clear ownership of its domain,
application behavior, infrastructure, and HTTP presentation.

A single API host must not become a place where all module-specific
HTTP implementation is accumulated.

At the same time, deploying every module as an independent service
would introduce unnecessary operational complexity at this stage.

## Decision

Every Cohesio module that exposes HTTP endpoints will own a
separate Presentation project.

The initial solution will contain one API Host that composes
the module presentation components.

Each module follows this structure:

- Domain
- Application
- Infrastructure
- Presentation

The API Host is responsible for application composition, startup,
shared middleware, authentication integration, routing composition,
and host-level configuration.

Module Presentation projects own their HTTP endpoints,
HTTP request and response contracts, endpoint-specific validation,
and API documentation metadata.

## Dependency Rules

1. Presentation depends on its own Application layer.
2. Presentation must not access another module's internal implementation.
3. Application must not depend on Presentation or API Host.
4. Domain must remain independent of HTTP concerns.
5. Infrastructure implements the module's persistence and external
   technical integrations.
6. API Host composes modules but does not own their business behavior.
7. Cross-module communication must use explicit contracts.

## API Composition

The API Host registers each module's presentation services
and maps its endpoints.

A module's endpoints remain owned by that module even though
they execute inside the same application process.

## Deployment Strategy

Initially, all modules execute inside one deployable application.

An API Gateway and independently deployed module APIs are not
part of the initial architecture.

YARP or another gateway technology may be evaluated if independent
service deployment becomes a justified requirement.

## Consequences

### Positive

- Clear ownership of HTTP APIs.
- Independent development and testing of module presentation.
- Reduced coupling between module HTTP implementations.
- Easier future extraction of modules.
- One initial deployment and simpler operations.

### Trade-offs

- More projects in the solution.
- Requires explicit endpoint registration and composition.
- Requires consistent shared HTTP conventions.
- Separate Presentation projects do not provide runtime isolation.

## Alternatives Considered

### One shared API project

Rejected because all module presentation implementations would
accumulate in one project.

### Independent API service per module

Deferred because the initial system does not require independent
deployment or network isolation.

### API Gateway from the beginning

Deferred because a gateway does not provide meaningful service
separation while all modules execute in one process.
EOF