# IAM Module — Development Baseline

## 1. Purpose

IAM is the next Cohesio module to be designed and implemented.

Its responsibilities, boundaries, data model, and use cases must
be established before implementation.

The module should use existing BuildingBlocks functionality where
appropriate and should not require speculative infrastructure.

## 2. Development Rules

- Keep IAM business logic inside IAM.
- Keep application contracts inside the appropriate Application layer.
- Keep technical implementations inside IAM Infrastructure unless
  they are genuinely reusable.
- Use the module's own DbContext and persistence configuration.
- Reuse existing BuildingBlocks implementations where applicable.
- Do not introduce additional shared abstractions without a real need.
- Do not implement Inbox or Outbox in advance.
- Do not expand BuildingBlocks simply to prepare for hypothetical
  future modules.

## 3. Development Sequence

### Phase 1 — Requirements and Boundaries

Establish:
- IAM responsibilities.
- IAM scope.
- External integrations.
- Relationships with the Control Plane and Academy modules.
- Authentication and authorization requirements.
- Ownership of identity and permission data.

### Phase 2 — Domain

Identify:
- Business entities.
- Value objects where needed.
- Business rules.
- Entity relationships.
- Lifecycle and state transitions.

### Phase 3 — Application

Define:
- Use cases.
- Commands and queries.
- Application abstractions.
- Validation requirements.
- Authorization requirements.
- Application orchestration.

### Phase 4 — Persistence

Define:
- IAM DbContext.
- Entity configurations.
- Database constraints.
- Indexes.
- Migrations.

### Phase 5 — Infrastructure

Implement only the technical integrations IAM actually requires.

Prefer existing BuildingBlocks implementations when they satisfy
the requirement.

If a new implementation is useful only to IAM, keep it inside IAM.

If a requirement is genuinely shared, evaluate moving it into
BuildingBlocks.

### Phase 6 — Testing

Test:
- Business rules.
- Application use cases.
- Persistence behavior.
- Authentication and authorization integrations.
- Relevant infrastructure behavior.
- Failure and security scenarios.

## 4. BuildingBlocks Reuse

Existing implementations available for consideration:

| Component | Possible IAM usage |
|---|---|
| Current Actor | Actor identification |
| Auditing | Audit metadata |
| Clock | Time-dependent behavior |
| Unit of Work | Persistence |
| Domain Event Dispatcher | Event dispatch |
| Redis Cache | Caching |
| Idempotency Store | Only if an IAM operation requires it |

These components should only be used when relevant to an actual IAM
use case.

## 5. Infrastructure Evolution

IAM may reveal requirements that are not currently supported.

When this happens:

1. Identify the concrete requirement.
2. Check whether existing functionality is sufficient.
3. Implement a module-local solution if it is specific to IAM.
4. Evaluate shared implementation only when reuse is demonstrated.
5. Add or change BuildingBlocks deliberately.
6. Update the relevant documentation and tests.

## 6. Starting Point

The first IAM task is to establish its responsibilities and boundaries.

Do not begin by creating entities, DbContext files, or infrastructure
classes before the module's requirements and design are clear.
