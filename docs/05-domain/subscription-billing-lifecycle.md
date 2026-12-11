# Subscription and Billing Lifecycle

| Property | Value |
|---|---|
| Document ID | COH-DOM-SUB-002 |
| Status | Proposed |
| Version | 0.1 |
| Date | 2026-12-11 |
| Module | Subscription and Billing |

## 1. Purpose

This document defines lifecycle behavior for plans, subscriptions,
billing records, payments, and refunds.

Each lifecycle represents a different business concern. Their
states must not be conflated.

## 2. Lifecycle Separation

The module maintains independent lifecycles for:

- Plan publication.
- Subscription service.
- Subscription periods.
- Billing obligations.
- Payment attempts.
- Refunds.
- Subscription availability.

A transition in one lifecycle may trigger another workflow, but
must not silently overwrite another aggregate's state.

## 3. Plan Lifecycle

Proposed states:

- Draft
- Published
- Retired

### Draft

A Plan or PlanVersion is being prepared.

Draft terms may be edited by authorized Platform Administrators.

A draft cannot be purchased.

### Published

A PlanVersion is commercially available or has been published
for use by subscriptions.

Published commercial terms are immutable.

A correction or commercial change requires a new version.

### Retired

A Plan is no longer offered for new subscriptions.

Existing subscriptions retain their applicable historical
PlanVersion and are not automatically cancelled.

## 4. Subscription Lifecycle

Proposed states:

- PendingActivation
- Active
- PastDue
- Suspended
- Expired
- Cancelled

### 4.1 PendingActivation

A subscription has been created but is not yet entitled to
normal paid service.

Possible reasons:

- Awaiting payment confirmation.
- Awaiting authorized manual activation.
- Awaiting initial provisioning prerequisites.

Transition to Active requires the applicable activation conditions.

### 4.2 Active

The subscription currently grants the commercial service
defined by its applicable period and entitlements.

An Active subscription may have renewal enabled or disabled.

Cancellation requested for the end of the current paid period
does not immediately terminate Active service.

### 4.3 PastDue

A required payment obligation has not been settled by its due date.

PastDue represents a commercial collection problem, not proof
that the paid service period has ended.

A configured grace period may allow service to continue.

The exact grace-period policy remains open.

### 4.4 Suspended

The subscription's service availability has been administratively
or commercially suspended.

Suspension does not delete subscription history or rewrite
historical billing records.

Suspension may be triggered by:

- Expired grace period.
- Authorized administrative action.
- A defined commercial or compliance policy.

The reason and actor must be recorded.

### 4.5 Expired

The subscription's eligible service period has ended and no
valid extension or renewal has been applied.

Expired subscriptions do not grant normal paid service.

Historical periods, payments, and billing records remain available.

### 4.6 Cancelled

The subscription has been terminated according to its cancellation
policy.

A scheduled cancellation may retain Active service until the
effective cancellation date.

Immediate cancellation requires an explicit authorized decision
and the applicable commercial policy.

## 5. Subscription Transitions

The conceptual transition paths are:

- PendingActivation → Active
- PendingActivation → Cancelled
- Active → PastDue
- Active → Suspended
- Active → Expired
- Active → Cancelled
- PastDue → Active
- PastDue → Suspended
- PastDue → Expired
- PastDue → Cancelled
- Suspended → Active
- Suspended → Expired
- Suspended → Cancelled

Not every transition is available to every actor.

Transition guards must evaluate payment evidence, paid-through
dates, authorization, and commercial policy.

A renewal must extend or create a valid service period without
rewriting the previous period.

Reactivation must be an explicit valid transition; it must not
silently restore an already expired or cancelled agreement.

## 6. Renewal Lifecycle

Renewal creates a new SubscriptionPeriod or extends service
according to the configured billing model.

The workflow must:

1. Identify the subscription due for renewal.
2. Verify the renewal mode.
3. Determine the applicable PlanVersion.
4. Calculate the amount due.
5. Create the applicable billing obligation.
6. Initiate payment if automatic collection is configured.
7. Validate the payment outcome.
8. Activate the new period according to commercial policy.
9. Publish the resulting subscription availability change.

Renewal processing must be idempotent.

Duplicate worker execution must not create duplicate periods
or financial charges.

A failed renewal must preserve the previous paid-through date
unless an explicitly approved commercial adjustment applies.

## 7. Cancellation Lifecycle

Cancellation may be:

- Requested for period end.
- Approved for immediate effect.
- Rejected or withdrawn where policy permits.

A cancellation request must record:

- Requesting actor.
- Request time.
- Reason where required.
- Intended effective date.
- Approval where applicable.

Cancellation at period end does not remove service before
the effective date.

Cancellation must preserve all billing and payment history.

## 8. Payment Lifecycle

Proposed states:

- Initiated
- Pending
- Succeeded
- Failed
- Cancelled
- Expired

### Initiated

A payment request has been created.

### Pending

The payment provider has not yet supplied a final validated outcome.

### Succeeded

A verified provider outcome or authorized settlement operation
confirms the payment.

A successful payment must be applied to the correct billing
obligation.

### Failed

A verified outcome confirms that the attempt did not succeed.

A failed attempt does not prove that the subscription is expired.

### Cancelled

The payment attempt has been cancelled according to provider
and commercial rules.

### Expired

The payment attempt is no longer valid for completion.

A late provider notification must be reconciled rather than
blindly discarded.

## 9. Payment Notification Processing

Payment notifications must:

1. Authenticate the provider or notification source.
2. Validate the notification.
3. Identify the payment using trusted provider references.
4. Check event identity and idempotency.
5. Verify that the transition is valid.
6. Record the outcome.
7. Apply the financial result to the billing obligation.
8. Trigger subscription evaluation when appropriate.
9. Publish reliable integration events.

Duplicate notifications must not duplicate payment allocations
or subscription periods.

Out-of-order notifications must not regress a confirmed final
payment outcome without an explicit reconciliation process.

Uncertain provider outcomes must be reconciled using the provider's
authoritative transaction status.

## 10. Billing Record Lifecycle

Proposed states:

- Draft
- Issued
- PartiallyPaid
- Paid
- Overdue
- Voided

### Draft

The billing obligation is being prepared and has not been issued.

### Issued

The amount owed and applicable due date are established.

### PartiallyPaid

Some, but not all, of the obligation has been settled.

This state is applicable only if partial payments are supported.

### Paid

The full applicable amount has been settled.

### Overdue

The due date has passed and the required amount remains unpaid.

### Voided

The obligation has been cancelled or invalidated through
an authorized operation.

A paid billing record must not be voided as a substitute for
a refund.

## 11. Refund Lifecycle

Proposed states:

- Requested
- Pending
- Succeeded
- Failed
- Cancelled

A refund must reference an existing confirmed payment.

The refunded amount must not exceed the refundable amount
under the approved commercial policy.

Refund processing preserves the original payment and records
the reversal separately.

A refund does not automatically cancel or expire a subscription.

Any resulting subscription change requires a separate explicit
commercial decision.

## 12. Subscription Availability Integration

Subscription and Billing publishes availability information
for Tenancy.

The information must distinguish:

- No subscription.
- Pending activation.
- Active paid service.
- Grace-period service.
- Suspended service.
- Expired service.
- Cancelled service that remains valid until its effective date.

Tenancy evaluates this information together with organizational
lifecycle states.

Subscription and Billing must never directly update Tenant,
Academy, or Branch lifecycle records.

The six-month Academy domain reservation policy remains a Tenancy
domain-management responsibility.

Its starting point uses the authoritative Tenant paid-through
date supplied by Subscription and Billing.

## 13. Background Processing

Renewal, expiration, overdue evaluation, payment reconciliation,
and refund reconciliation may execute asynchronously.

Every background operation must support:

- Idempotency.
- Retry with controlled backoff.
- Failure visibility.
- Correlation identifiers.
- Safe recovery after interruption.
- Reconciliation against authoritative records.

The system must not depend on an in-memory timer for financially
significant state transitions.

## 14. Auditing

Record at least:

- Plan publication and retirement.
- Subscription creation and activation.
- Subscription period creation.
- Renewal attempts and outcomes.
- Cancellation requests and decisions.
- Suspension and reactivation.
- Expiration.
- Payment initiation and validated outcomes.
- Billing settlement and voiding.
- Refund requests and outcomes.
- Administrative overrides.
- Entitlement-affecting changes.

Audit records must identify the actor or system process,
timestamp, reason where applicable, and correlation information.

Payment secrets and unnecessary sensitive data must not be logged.

## 15. Open Decisions

1. Grace-period length and behavior.
2. Payment retry schedule.
3. Automatic renewal requirements.
4. Cancellation withdrawal rules.
5. Immediate cancellation policy.
6. Refund eligibility and limits.
7. Chargeback and dispute lifecycle.
8. Partial payment support.
9. Billing period timezone and boundary policy.
10. Proration and credit rules.
11. Late payment notification behavior.
12. Suspension and reactivation authority.
13. Exact entitlement activation timing.
14. Invoice and tax compliance requirements.
