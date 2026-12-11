# ADR-0003: Separate Platform and Academy IAM

- Status: Accepted
- Date: 2026-12-11
- Decision owners: Cohesio Architecture

## Context

Cohesio operates a central Control Plane and multiple independently isolated Academy environments.

Platform operators and Academy users belong to different security contexts. Each Academy must independently own its users, credentials, roles, permissions, and sessions.

A single global identity store would violate the required Academy isolation model.

## Decision

Cohesio will implement two independent IAM modules:

- Platform.Identity, backed by the Control Plane database.
- Academy.Identity, backed by each Academy's dedicated database.

Both may use ASP.NET Core Identity and shared technical implementation components, but their stores, configurations, authentication contexts, and authorization boundaries remain separate.

Tenancy resolves the trusted Academy context but does not own Academy identity data.

The central Academy User Directory remains a non-authoritative projection and must never be used to authenticate or authorize Academy users.

## Consequences

### Positive

- Independent Academy identity environments.
- No global Academy-user dependency.
- Clear platform and customer security boundaries.
- Independent identity lifecycle and policies.
- Shared implementation code without shared identity state.

### Trade-offs

- Identity migrations must be managed across Academy databases.
- Security configuration must remain consistent across independent contexts.
- Academy-specific identity operations require correct Academy context resolution.
- Central statistics require asynchronous projections rather than direct shared identity queries.

## Rejected Alternatives

### One global Academy identity store

Rejected because it would couple otherwise independent Academies and violate the standalone Academy identity requirement.

### One shared IAM persistence context

Rejected because Platform and Academy identities have different ownership, lifecycle, and security boundaries.
