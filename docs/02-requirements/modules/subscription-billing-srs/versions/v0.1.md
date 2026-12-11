# Subscription and Billing — Software Requirements Specification

| Property | Value |
|---|---|
| Document ID | COH-SRS-SUB-001 |
| Module | Subscription and Billing |
| Version | 0.1 |
| Status | Draft |
| Date | 2026-12-11 |

## 1. Purpose

This document defines the functional and non-functional requirements
for managing Cohesio customer subscriptions and their billing lifecycle.

The module manages the commercial relationship between Cohesio and
customer Tenants.

It does not manage academic payments, student fees, course purchases,
or transactions between Academies and learners.

## 2. Scope

### 2.1 In Scope

- Subscription plan definitions.
- Plan versions and commercial entitlements.
- Tenant subscription creation and assignment.
- Subscription lifecycle and status transitions.
- Subscription periods and paid-through dates.
- Renewals and subscription extensions.
- Subscription cancellation.
- Payment records and payment status.
- Payment provider integration boundaries.
- Failed payment handling.
- Subscription expiration.
- Subscription availability state.
- Subscription history and audit.
- Integration with Tenancy.
- Administrative subscription management.

### 2.2 Out of Scope

- Student tuition and fees.
- Course enrollment payments.
- Instructor compensation.
- Academy financial accounting.
- Payroll.
- Tax filing and invoicing compliance beyond the initial billing
  requirements.
- Marketplace transactions.
- Automated payment collection until a payment provider and
  commercial policy are selected.
- Revenue sharing between participating organizations.

## 3. Domain Context

### 3.1 Customer Relationship

A subscription belongs to exactly one Tenant.

A Tenant may have at most one current subscription in the initial
commercial model.

A Tenant may exist without a subscription, but its Academies cannot
perform subscription-gated operations without an eligible subscription.

An Academy does not independently purchase or own a subscription.

### 3.2 Plan and Entitlements

A Plan defines a commercial offering available to customers.

A Plan may define entitlements such as:

- Maximum number of Academies.
- Maximum number of branches.
- User or storage limits.
- Feature availability.
- Support level.
- Other explicitly defined commercial limits.

The exact initial entitlement catalogue and values remain open.

A subscription must preserve the plan and entitlement terms applicable
to its purchased period.

Changing a Plan must not silently rewrite the historical terms of
existing subscription periods.

### 3.3 Subscription Period

A subscription period has:

- Start date.
- End date.
- Paid-through date.
- Renewal behavior.
- Applicable plan version.

All billing period boundaries must use a consistent timezone policy.
Persisted timestamps must be unambiguous.

The paid-through date is authoritative for determining the end of
paid service, subject to the configured commercial policy.

## 4. Actors

- Platform Administrator: manages plans and customer subscriptions.
- Tenant Administrator: views subscription information and performs
  permitted subscription-management actions.
- Payment Provider: reports payment outcomes through an authorized
  integration.
- Background Worker: processes renewals, expiration, and payment
  reconciliation.
- Tenancy Module: consumes subscription availability information.

## 5. Functional Requirements

### FR-001 Plan Management

The system shall allow authorized Platform Administrators to create,
update, activate, and retire subscription plans.

### FR-002 Plan Versioning

The system shall preserve the commercial terms and entitlements
applicable to existing subscriptions.

Changes to a published plan shall not silently alter historical
subscription terms.

### FR-003 Tenant Subscription

The system shall associate a subscription with exactly one Tenant.

The initial model shall support at most one current subscription
per Tenant.

### FR-004 Subscription Creation

The system shall allow authorized operations to create a subscription
for an eligible Tenant using an applicable plan version.

### FR-005 Subscription Period

The system shall record subscription start, period end, and
paid-through dates.

### FR-006 Renewal

The system shall support subscription renewal and extension while
preserving the history of previous periods.

### FR-007 Cancellation

The system shall support authorized cancellation requests.

Cancellation behavior shall distinguish immediate termination from
cancellation at the end of the paid period.

The exact cancellation policy must be configurable or explicitly
defined before production implementation.

### FR-008 Payment Records

The system shall maintain payment records associated with the
relevant Tenant subscription and billing period.

### FR-009 Payment Outcomes

The system shall record successful, pending, failed, refunded, and
other supported payment outcomes.

Payment state and subscription state shall remain distinct.

### FR-010 Failed Payments

The system shall support recording payment failures and retry
outcomes.

The retry schedule and grace-period policy remain open.

### FR-011 Subscription Expiration

The system shall identify subscriptions whose paid service period
has expired.

Expiration processing shall be idempotent and recoverable.

### FR-012 Availability State

The system shall expose the subscription availability state required
by Tenancy to evaluate Tenant and descendant Academy availability.

### FR-013 Entitlement Evaluation

The system shall expose the applicable subscription entitlements
for authorized platform operations.

The system shall not treat client-supplied entitlement values as
authoritative.

### FR-014 Subscription History

The system shall preserve subscription changes, period history,
cancellation, renewal, and payment outcomes.

### FR-015 Tenant Administration

Authorized Tenant Administrators shall be able to view their
Tenant's subscription information and applicable entitlements.

They shall not be able to modify plan definitions or payment records
outside their delegated authority.

### FR-016 Platform Administration

Authorized Platform Administrators shall be able to inspect and
manage Tenant subscriptions according to platform authorization
policies.

### FR-017 Integration Reliability

Subscription state changes published to other modules shall be
reliable, versioned, and safe for idempotent consumption.

### FR-018 Auditability

Commercially significant operations shall be auditable, including
plan changes, subscription creation, renewal, cancellation,
payment status changes, and administrative overrides.

## 6. Subscription Lifecycle Requirements

The lifecycle must distinguish at least:

- Pending activation.
- Active.
- Past due.
- Suspended.
- Expired.
- Cancelled.

These are proposed business states. Exact transitions and whether
some are represented as separate payment or availability dimensions
must be established in the domain model.

A failed payment must not automatically be treated as an expired
subscription.

A cancelled subscription may remain operational until its paid
period ends if cancellation is scheduled for the end of that period.

A subscription's commercial state must not overwrite the independent
lifecycle status of Tenant, Academy, or Branch.

## 7. Integration Requirements

### 7.1 Tenancy

Subscription and Billing shall publish the minimum authoritative
subscription availability information needed by Tenancy.

Tenancy remains responsible for evaluating organizational
availability using:

- Tenant lifecycle.
- Tenant subscription availability.
- Academy lifecycle.
- Branch lifecycle.

Subscription and Billing shall not directly modify Tenant, Academy,
or Branch lifecycle records.

### 7.2 Payment Provider

The module shall isolate payment-provider-specific contracts from
the core subscription domain.

Payment provider notifications must be authenticated and validated.

Repeated or out-of-order notifications must not create duplicate
payments or invalid subscription transitions.

### 7.3 Integration Reliability

Cross-module communication shall support:

- Transactional Outbox where applicable.
- Idempotent consumers.
- Retry and reconciliation.
- Correlation and causation identifiers.
- Versioned integration event contracts.

No distributed ACID transaction shall be assumed.

## 8. Security Requirements

- Subscription operations require explicit authorization.
- Tenant Administrators may access only their Tenant's commercial
  subscription information.
- Platform-level commercial operations require Platform permissions.
- Payment provider credentials and secrets must be protected.
- Payment card data must not be stored unless a separately approved
  compliant architecture requires it.
- Client-supplied Tenant IDs do not establish authorization.
- Administrative overrides must be authorized and audited.
- Payment notifications must be protected against replay and forgery.

## 9. Non-Functional Requirements

### Reliability

Renewal, expiration, payment processing, and event publication
must tolerate retries and partial failures.

### Consistency

Subscription state must have one authoritative owner.

Other modules may maintain derived projections with eventual
consistency.

### Auditability

Commercially significant changes must retain sufficient history
for investigation and reconciliation.

### Security

Commercial data must be isolated by Tenant authorization boundaries.

### Observability

Background processing and payment integration must expose
structured logs, metrics, correlation identifiers, and failure
visibility without logging secrets or sensitive payment data.

### Time Handling

Billing periods, payment timestamps, and paid-through dates must
use explicit and consistent time semantics.

## 10. Business Invariants

1. A subscription belongs to exactly one Tenant.
2. A Tenant has at most one current subscription in the initial model.
3. An Academy does not own an independent subscription initially.
4. Subscription and Billing is the source of truth for subscription
   and payment state.
5. Tenancy is the source of truth for organizational lifecycle.
6. Payment status and subscription status are separate concepts.
7. Historical subscription periods and commercial terms are preserved.
8. A failed payment does not by itself prove that paid service has
   expired.
9. Subscription expiration does not overwrite Academy or Branch
   lifecycle state.
10. Subscription events must be safe for duplicate delivery.
11. Client-supplied identifiers or entitlement values are never
    authoritative.
12. Student and Academy financial operations are outside this module.

## 11. Open Questions

1. Which plans and pricing tiers will be offered initially?
2. Is there a free plan, trial, or evaluation period?
3. Are subscriptions monthly, annually, or both?
4. Is automatic renewal required initially?
5. Which payment provider will be used?
6. What is the failed-payment grace period?
7. What is the payment retry schedule?
8. When does cancellation take effect?
9. Are refunds supported, and under which policy?
10. Can subscriptions be upgraded or downgraded mid-period?
11. How are proration and credits handled?
12. What happens when a Tenant exceeds plan entitlements?
13. Can a Tenant temporarily operate without a paid subscription?
14. What is the administrative override policy?
15. Which currency and tax rules apply?
16. What is the invoice and receipt policy?
17. How are disputes and chargebacks handled?
18. What is the permanent retention policy for financial records?

## 12. Related Documentation

- SaaS Operating Model.
- Tenancy SRS.
- Tenancy Domain Model.
- Tenancy Lifecycle and Domain Management.
- ADR-0011: Tenant and Academy Ownership.
- ADR-0013: Independent Academy Databases.
- Authorization Model.
