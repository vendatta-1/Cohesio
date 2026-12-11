# ADR-0015: Separate Commercial and Organizational Lifecycles

| Property | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Related | ADR-0011, ADR-0014, Subscription and Tenancy Integration |

## Context

Subscription expiration, payment failure, and administrative
suspension may affect whether an organization can operate.

However, subscription state and organizational lifecycle describe
different business concepts.

## Decision

Subscription and Billing owns commercial subscription lifecycle.

Tenancy owns Tenant, Academy, and Branch lifecycle.

Subscription and Billing publishes availability information.

Tenancy evaluates effective organizational availability using
its own lifecycle states and the subscription availability
projection.

Subscription and Billing must never directly modify organizational
lifecycle records.

Reactivation of a subscription does not automatically reactivate
an independently suspended, deactivated, or archived organization.

## Consequences

- Commercial and organizational history remain independent.
- Subscription integration is explicit and auditable.
- Organizational state is not overwritten by payment processing.
- Effective availability must be calculated using both domains.

## Alternatives Rejected

### Subscription Directly Suspends Academies

Rejected because it violates Tenancy ownership boundaries.

### One Shared Lifecycle for Subscription and Academy

Rejected because commercial and organizational state have
different meanings, actors, and transition rules.

## Status

Accepted.
