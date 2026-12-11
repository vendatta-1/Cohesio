# ADR-0014: Tenant-Level Subscription Ownership

| Property | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Related | ADR-0011, Subscription and Billing Domain Model |

## Context

A Tenant may operate multiple independent Academies.

Cohesio requires a clear commercial ownership boundary that
does not undermine Academy operational isolation.

## Decision

A subscription belongs to a Tenant.

A Tenant has at most one current subscription in the initial
commercial model.

Academies do not own independent subscriptions initially.

Subscription and Billing owns subscription and payment state.

Tenancy owns organizational identity and lifecycle.

Subscription availability may affect the effective availability
of all descendant Academies and Branches, but must not overwrite
their individual lifecycle states.

## Consequences

- Commercial ownership is centralized at Tenant level.
- One subscription can govern multiple Academies.
- Academy operational databases remain independent.
- Future per-Academy billing requires a new architectural decision.
- Entitlement limits must explicitly define their scope.

## Alternatives Rejected

### Independent Subscription per Academy

Rejected for the initial commercial model because the Tenant
is the customer ownership boundary.

### Subscription Owned by Tenancy

Rejected because billing and commercial lifecycle belong to
a dedicated Subscription and Billing domain.

## Status

Accepted.
