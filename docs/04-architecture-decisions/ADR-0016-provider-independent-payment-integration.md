# ADR-0016: Provider-Independent Payment Integration

| Property | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Related | Subscription and Billing Domain Model, Payment Provider Integration |

## Context

Cohesio may integrate with external payment providers.

Provider-specific APIs, SDKs, notifications, and transaction models
must not become dependencies of the subscription domain.

## Decision

Use a provider-independent payment abstraction in the application
and domain boundaries.

Implement provider-specific behavior through infrastructure adapters.

All provider outcomes must be validated and translated into
internal Payment and Refund state transitions.

Notifications must be authenticated, idempotent, and reconcilable.

Payment provider acceptance does not itself imply payment success.

Payment outcomes do not directly modify Tenant or Academy lifecycle.

## Consequences

- The domain remains independent of payment provider selection.
- Provider integrations can be replaced or extended.
- Notification handling requires explicit validation and
  reconciliation.
- The infrastructure layer owns provider-specific SDKs and contracts.

## Alternatives Rejected

### Provider SDK in the Domain

Rejected because it couples commercial rules to external infrastructure.

### Trust Provider Notifications Without Validation

Rejected because notifications can be forged, duplicated,
delayed, or delivered out of order.

## Status

Accepted.
