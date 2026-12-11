# ADR-0011: Tenant and Academy Ownership

| Property | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Decision Makers | Cohesio Architecture |
| Related | ADR-0002, Tenancy Domain Model |

## Context

Cohesio serves independent educational organizations through a
multi-tenant SaaS platform.

A customer may operate multiple Academies. Each Academy requires
independent operational data, identity, configuration, and domain
management.

The platform also needs a central organizational ownership boundary
for customer administration and subscription management.

## Decision

Adopt the following organizational hierarchy:

Tenant → Academy → Branch

### Tenant

- Represents the customer organization.
- Owns zero or more Academies.
- Is the initial subscription ownership boundary.
- May exist without an Academy.
- Does not directly own Academy operational records.

### Academy

- Belongs to exactly one Tenant.
- Represents an independently managed educational platform.
- Has its own operational database.
- Has its own Academy IAM context and operational data.
- May contain multiple Branches.
- Maintains an identity independent of its domain name.

### Branch

- Belongs to exactly one Academy.
- Represents a physical or organizational subdivision.
- Does not have an independent subscription or database initially.

## Ownership Boundaries

Tenancy owns organizational identity, hierarchy, lifecycle, and
organizational configuration.

Subscription and Billing owns commercial subscription records,
plans, payments, renewals, and billing history.

Academy modules own their respective operational records.

Tenant Administration IAM and Academy IAM remain separate identity
contexts.

## Consequences

### Positive

- Customer ownership is distinct from educational operations.
- One Tenant can operate multiple independently isolated Academies.
- Academy identity remains stable when domains change.
- Organizational hierarchy is explicit and enforceable.
- Subscription ownership does not require sharing Academy databases.

### Trade-offs

- Tenant-level operations may coordinate changes across multiple
  Academies.
- Cross-Academy reporting requires explicit integration.
- Organizational lifecycle and subscription availability must be
  evaluated together.

## Alternatives Rejected

### Tenant as the Academy

Rejected because one customer may own multiple independent Academies.

### Branch as an Independent Tenant

Rejected because Branches are organizational subdivisions, not
independent customer ownership boundaries.

### Shared Academy Operational Database

Rejected because Academies require independent operational data
and database isolation.

## Status

Accepted.
