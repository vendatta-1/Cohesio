# ADR-0010: Explicit IAM–People Integration and Eventual Consistency

**Status:** Proposed
**Date:** 2026-12-11
**Decision Owners:** Cohesio Architecture

## Context

Academy IAM and People are separate modules with independent data ownership.

IAM owns authentication accounts, credentials, account lifecycle, roles, permissions, and invitations.

People owns Person records, specialized profiles, and Person–Account associations.

Registration and invitation workflows require both modules to cooperate.

A shared database or distributed ACID transaction would weaken module boundaries and make future deployment independence more difficult.

## Decision

IAM and People will communicate through explicit module contracts and integration events.

The initial deployment remains a modular monolith.

In-process application contracts are permitted for operations requiring an immediate response.

Integration events communicate committed business facts.

Reliable event publication will use a Transactional Outbox.

Consumers must be idempotent.

The design will not assume a distributed transaction between IAM and People.

Cross-module workflows will tolerate partial completion and provide retry and reconciliation mechanisms.

## Ownership Rules

1. IAM remains authoritative for Academy accounts and authorization.
2. People remains authoritative for Person and specialized profile records.
3. Neither module directly accesses the other's database.
4. Contracts expose business operations and stable integration data, not internal entities or persistence models.
5. Account lifecycle events do not transfer account ownership to People.

## Consequences

### Positive

- Preserves modular boundaries.
- Supports reliable cross-module workflows.
- Allows future extraction of background workers or services.
- Prevents shared database ownership.
- Supports independent failure recovery.
- Keeps authentication data outside People.

### Trade-offs

- Cross-module workflows may be eventually consistent.
- Consumers require idempotency.
- Outbox and Inbox or equivalent processing records are required.
- Operational monitoring and reconciliation are necessary.

## Alternatives Considered

### Shared Database Access

Rejected because it allows modules to bypass ownership boundaries.

### Distributed ACID Transactions

Rejected because the architecture must not depend on distributed transactional guarantees.

### Direct Calls Into Another Module's Infrastructure

Rejected because it couples modules to implementation details and persistence.

### Immediate Microservice Extraction

Rejected because the initial product does not justify distributed deployment complexity.

## Initial Implementation Direction

- Explicit module application contracts.
- Versioned integration event contracts.
- Transactional Outbox.
- Idempotent event consumers.
- Hosted background publisher and consumer processes where appropriate.
- Retry and dead-letter handling.
- Correlation and reconciliation.

A separate message broker is not mandatory for the initial release.

## Security Requirements

- Academy context must be validated.
- Cross-module requests must preserve actor and authorization context.
- Events must contain only necessary data.
- Authentication secrets must never be published.
- Consumers must reject invalid or unauthorized Academy context.

## Related Decisions

- ADR-0001: Module-Owned Presentation.
- ADR-0003: Separated Platform and Academy IAM.
- ADR-0006: Three Identity Contexts.
- ADR-0007: Scoped Role Assignments.
- ADR-0008: Person–Account Association and Lifecycle Ownership.
