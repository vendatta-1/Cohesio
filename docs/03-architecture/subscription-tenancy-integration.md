# Subscription and Tenancy Integration

| Property | Value |
|---|---|
| Document ID | COH-ARCH-SUB-001 |
| Status | Proposed |
| Version | 0.1 |
| Date | 2026-12-11 |

## 1. Purpose

This document defines the integration boundary between Subscription
and Billing and Tenancy.

Subscription and Billing owns commercial subscription state.

Tenancy owns organizational identity, hierarchy, and lifecycle.

Neither module may directly modify the other's authoritative records.

## 2. Ownership

### Subscription and Billing Owns

- Subscription records.
- Subscription periods.
- Paid-through dates.
- Renewal and cancellation state.
- Payment and billing records.
- Subscription entitlements.
- Commercial availability state.

### Tenancy Owns

- Tenant identity and lifecycle.
- Academy identity and lifecycle.
- Branch identity and lifecycle.
- Academy domain assignments.
- Academy database registrations.
- Effective organizational availability evaluation.

## 3. Integration Model

Subscription and Billing publishes versioned integration events
when commercially relevant subscription state changes.

Tenancy consumes these events and maintains the minimum local
projection needed to evaluate organizational availability.

The initial modular monolith may use in-process application
contracts and integration-event dispatch.

No direct cross-module database access is permitted.

No distributed ACID transaction is assumed.

## 4. Subscription Availability Contract

The integration contract must communicate:

- TenantId.
- SubscriptionId, when one exists.
- AvailabilityState.
- EffectiveAt.
- PaidThroughAt, when applicable.
- GracePeriodEndsAt, when applicable.
- CancellationEffectiveAt, when applicable.
- PlanVersionId, when applicable.
- Entitlement version or reference where required.
- EventId.
- EventVersion.
- OccurredAt.
- CorrelationId.
- CausationId.

The contract must distinguish:

- NoSubscription.
- PendingActivation.
- Active.
- GracePeriod.
- Suspended.
- Expired.
- CancelledButPaidThrough.

The exact mapping from internal subscription lifecycle states
to availability states is owned by Subscription and Billing.

## 5. Tenancy Evaluation

Tenancy calculates effective organizational availability using:

1. Tenant lifecycle status.
2. Tenant subscription availability.
3. Academy lifecycle status.
4. Branch lifecycle status.

Subscription and Billing does not directly suspend or reactivate
organizational records.

An unavailable subscription may make descendant Academies
operationally unavailable without overwriting their stored lifecycle.

Reactivation of a subscription does not reactivate an Academy
or Branch that is independently suspended, deactivated, or archived.

## 6. Paid-Through Date

Subscription and Billing is the authoritative source of the
Tenant paid-through date.

Tenancy consumes this information for its domain reservation policy.

The six-month reservation countdown begins from the authoritative
paid-through expiration date according to the approved commercial
and domain policy.

Temporary suspension before that date does not independently
start the countdown.

## 7. Entitlement Integration

Subscription and Billing owns commercial entitlement definitions
and subscription entitlement evaluation.

Tenancy may consume entitlements relevant to organizational
provisioning and limits, such as maximum Academy count.

Tenancy remains responsible for enforcing organizational
invariants and provisioning operations.

Entitlements are not authorization permissions.

## 8. Reliability

The integration must support:

- Transactional Outbox.
- Idempotent event consumers.
- Event versioning.
- Retry with controlled backoff.
- Dead-letter handling or equivalent failure isolation.
- Correlation and causation identifiers.
- Reconciliation against authoritative subscription state.

Duplicate events must not create duplicate organizational
transitions.

Out-of-order events must not regress a newer accepted state.

A consumer must be able to recover after downtime by processing
missed events or reconciling its projection.

## 9. Consistency

Subscription and Billing remains the source of truth.

Tenancy may maintain an eventually consistent projection.

The system must define the acceptable propagation delay before
production rollout.

For security-sensitive or financially significant operations,
Tenancy must not trust stale client-provided availability data.

## 10. Failure Behavior

If event publication or consumption fails:

- The authoritative subscription transaction remains committed.
- The Outbox retains unpublished events.
- Consumers retry safely.
- Tenancy's projection may temporarily lag.
- Monitoring identifies persistent synchronization failures.
- Reconciliation restores consistency.

An integration failure must not silently modify subscription
or organizational lifecycle state.

## 11. Security

- Events must be authenticated within the trusted application
  integration boundary.
- TenantId must originate from authoritative subscription data.
- Consumers must validate event schema and version.
- Events must not include payment credentials or secrets.
- Only the minimum commercial data required by Tenancy is shared.

## 12. Future Evolution

The integration contract must remain suitable for future
independent module deployment.

A message broker is not mandatory for the initial modular monolith.

The module boundary must not depend on in-process implementation
details.
