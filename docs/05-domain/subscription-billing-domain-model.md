# Subscription and Billing Domain Model

| Property | Value |
|---|---|
| Document ID | COH-DOM-SUB-001 |
| Status | Proposed |
| Version | 0.1 |
| Date | 2026-12-11 |
| Module | Subscription and Billing |

## 1. Purpose

This document defines the domain concepts, ownership boundaries,
relationships, aggregate boundaries, and invariants of Subscription
and Billing.

The module manages the commercial relationship between Cohesio
and customer Tenants.

It does not manage academic financial operations.

## 2. Domain Boundaries

Subscription and Billing owns:

- Subscription plans and plan versions.
- Commercial entitlements.
- Tenant subscription agreements.
- Subscription periods.
- Renewal and cancellation decisions.
- Billing records.
- Payment records and payment outcomes.
- Refund records where supported.
- Subscription commercial history.
- Subscription availability state.
- Payment provider integration contracts.

Other modules own:

| Responsibility | Owner |
|---|---|
| Tenant, Academy, and Branch identity | Tenancy |
| Tenant and Academy lifecycle | Tenancy |
| Platform operator authorization | Platform IAM |
| Tenant administrator authorization | Tenant Administration IAM |
| Academy user authorization | Academy IAM |
| Student tuition and fees | Future Academy Finance |
| Course enrollment payments | Future Academy Commerce |
| Instructor compensation | Future Finance/Payroll |
| Payment execution infrastructure | Payment provider integration |

## 3. Core Domain Concepts

### 3.1 Plan

A Plan represents a commercial offering made available by Cohesio.

Suggested attributes:

- PlanId
- Name
- Description
- Status
- CreatedAt
- UpdatedAt

A Plan is a logical identity. Commercial terms are represented
by immutable PlanVersions.

### 3.2 PlanVersion

PlanVersion represents a published version of a Plan's commercial
terms.

Suggested attributes:

- PlanVersionId
- PlanId
- VersionNumber
- Price
- Currency
- BillingInterval
- EntitlementDefinition
- EffectiveFrom
- EffectiveUntil (optional)
- PublishedAt

A published PlanVersion must not be modified in place.

A change to price, billing interval, or entitlement definition
creates a new version.

Existing subscription periods retain their applicable PlanVersion.

### 3.3 EntitlementDefinition

An EntitlementDefinition describes a commercial capability,
limit, or feature associated with a PlanVersion.

Examples:

- MaximumAcademies
- MaximumBranchesPerAcademy
- MaximumUsers
- StorageLimit
- FeatureAvailability
- SupportLevel

Entitlements are commercial permissions and limits, not IAM
authorization permissions.

An entitlement does not grant a user access to an operation.
IAM and the owning business module still enforce authorization.

Entitlement evaluation must use the authoritative subscription
and plan version.

### 3.4 Subscription

Subscription represents the commercial agreement between Cohesio
and exactly one Tenant.

Suggested attributes:

- SubscriptionId
- TenantId
- Status
- CurrentPlanVersionId
- StartedAt
- CurrentPeriodStart
- CurrentPeriodEnd
- PaidThroughAt
- RenewalMode
- CancellationRequestedAt (optional)
- CancelAt (optional)
- EndedAt (optional)
- CreatedAt
- UpdatedAt

A Tenant may have at most one current subscription in the initial
commercial model.

A subscription is not an Academy property.

A subscription's commercial status is independent of Tenant,
Academy, and Branch lifecycle status.

### 3.5 SubscriptionPeriod

SubscriptionPeriod represents one commercial service period
within a Subscription.

Suggested attributes:

- SubscriptionPeriodId
- SubscriptionId
- PlanVersionId
- PeriodStart
- PeriodEnd
- PaidThroughAt
- Price
- Currency
- Status
- CreatedAt

A period preserves the commercial terms applicable to that period.

Historical periods must remain available after renewal, upgrade,
downgrade, cancellation, or expiration.

A new renewal creates a new period rather than rewriting
the previous period.

### 3.6 BillingRecord

BillingRecord represents an amount owed or a financial charge
associated with a subscription period.

Suggested attributes:

- BillingRecordId
- SubscriptionId
- SubscriptionPeriodId
- Amount
- Currency
- Status
- IssuedAt
- DueAt
- SettledAt (optional)
- ExternalReference (optional)

Billing records and payment records are separate.

A billing record may be unpaid, partially paid, paid, voided,
or otherwise classified according to the supported commercial policy.

### 3.7 Payment

Payment represents a payment attempt or confirmed payment
against one or more applicable billing records.

Suggested attributes:

- PaymentId
- TenantId
- SubscriptionId
- Amount
- Currency
- Provider
- ProviderReference
- Status
- InitiatedAt
- ConfirmedAt (optional)
- FailedAt (optional)
- FailureCode (optional)
- FailureDescription (optional)

Payment status represents the outcome of the payment operation.

A payment attempt does not automatically activate a subscription.

Only validated payment outcomes and authorized commercial
operations may change subscription financial state.

Repeated provider notifications must not create duplicate
financial effects.

### 3.8 Refund

Refund represents a reversal of a previously confirmed payment,
when supported by commercial policy and the payment provider.

Suggested attributes:

- RefundId
- PaymentId
- Amount
- Currency
- Status
- ProviderReference
- RequestedAt
- CompletedAt (optional)

Refunds do not silently delete or rewrite the original payment.

### 3.9 SubscriptionChange

SubscriptionChange represents a requested or approved commercial
change to an existing Subscription.

Examples:

- Plan upgrade.
- Plan downgrade.
- Renewal mode change.
- Cancellation request.
- Administrative adjustment.

Suggested attributes:

- SubscriptionChangeId
- SubscriptionId
- ChangeType
- PreviousValue
- RequestedValue
- EffectiveAt
- Status
- RequestedBy
- ApprovedBy (optional)
- CreatedAt

The initial implementation may represent some changes through
explicit commands and audit records rather than a separate
persisted aggregate.

The domain must nevertheless preserve the history and effective
time of commercially significant changes.

## 4. Relationships

The conceptual relationships are:

- One Plan has many PlanVersions.
- One PlanVersion defines one set of commercial terms.
- One PlanVersion defines multiple EntitlementDefinitions.
- One Tenant has at most one current Subscription initially.
- One Subscription references one Tenant.
- One Subscription has multiple SubscriptionPeriods over time.
- Each SubscriptionPeriod references one applicable PlanVersion.
- One Subscription may have multiple BillingRecords.
- One BillingRecord may have one or more Payment allocations
  if partial or combined payments are supported.
- One Payment may have a Refund history.
- One Subscription may have multiple SubscriptionChanges.

Payment allocation details must be explicitly modeled if the
commercial policy supports partial payments or one payment
covering multiple billing records.

## 5. Aggregate Boundaries

### 5.1 Plan Aggregate

Plan owns:

- Plan identity.
- Plan lifecycle.
- Plan version publication rules.

PlanVersion owns immutable commercial terms after publication.

Publishing a new version must not mutate an older version.

### 5.2 Subscription Aggregate

Subscription owns:

- Tenant subscription relationship.
- Subscription lifecycle.
- Renewal configuration.
- Current commercial period reference.
- Cancellation intent.
- Subscription-level commercial transitions.

The aggregate must enforce the one-current-subscription-per-Tenant
rule in the initial model.

Subscription history must not be discarded when its current state
changes.

### 5.3 BillingRecord Aggregate

BillingRecord owns:

- Amount owed.
- Currency.
- Due date.
- Settlement state.
- Billing adjustments and voiding rules.

It must not own subscription lifecycle.

### 5.4 Payment Aggregate

Payment owns:

- Payment attempt identity.
- Provider reference.
- Payment outcome.
- Payment status transitions.
- Provider notification idempotency.

A Payment must not directly modify Tenant or Academy lifecycle.

A validated payment outcome may trigger a Subscription application
workflow.

### 5.5 Refund Aggregate

Refund owns the reversal lifecycle of an existing payment.

Refund processing must preserve the original Payment history.

## 6. Lifecycle Dimensions

Subscription and Billing contains multiple independent lifecycle
dimensions.

### 6.1 Subscription Lifecycle

Proposed states:

- PendingActivation
- Active
- PastDue
- Suspended
- Expired
- Cancelled

The final transition rules are defined in the lifecycle document.

### 6.2 Payment Lifecycle

Proposed states:

- Initiated
- Pending
- Succeeded
- Failed
- Cancelled
- Expired

Additional states may be introduced for provider-specific
reconciliation when necessary.

### 6.3 Billing Record Lifecycle

Proposed states:

- Draft
- Issued
- PartiallyPaid
- Paid
- Overdue
- Voided

### 6.4 Refund Lifecycle

Proposed states:

- Requested
- Pending
- Succeeded
- Failed
- Cancelled

A payment failure does not mean a billing record is void.

A refund does not mean the original payment never occurred.

A billing record becoming overdue does not itself mean a subscription
has expired.

## 7. Subscription Availability

Subscription and Billing owns the authoritative commercial
availability state exposed to Tenancy.

This information must allow Tenancy to distinguish:

- No subscription.
- Subscription pending activation.
- Paid and active service.
- Grace period.
- Suspended service.
- Expired service.
- Cancelled service that remains valid until its paid-through date.

The exact public integration contract must be defined separately.

Tenancy evaluates organizational availability using this information
and its own Tenant, Academy, and Branch lifecycle states.

Subscription and Billing must not directly modify those lifecycle
records.

## 8. Plan and Entitlement Evaluation

The subscription period identifies the PlanVersion applicable
to that period.

Entitlement evaluation must be deterministic and based on
authoritative server-side data.

A plan change must define:

- The target PlanVersion.
- The effective date.
- Whether the change is immediate or period-boundary based.
- The applicable price.
- Any proration or credit policy.
- The entitlement transition.

No implicit entitlement inheritance or client-side limit
enforcement is permitted.

The exact rules remain open until the commercial policy is approved.

## 9. Payment Provider Boundary

Payment provider integrations are infrastructure adapters.

The domain must not depend on a specific payment provider's
SDK or data model.

The integration boundary must support:

- Creating payment requests.
- Receiving authenticated notifications.
- Verifying payment outcomes.
- Handling duplicate notifications.
- Handling out-of-order notifications.
- Reconciling uncertain payment outcomes.
- Recording provider references.

Provider secrets must be protected.

Sensitive payment credentials and card data must not be stored
in the domain model.

## 10. Cross-Module Integration

### 10.1 Tenancy

Subscription and Billing publishes authoritative subscription
availability changes.

Tenancy consumes those changes to calculate organizational
availability.

Subscription events must not command Tenancy to overwrite
Tenant, Academy, or Branch lifecycle status.

### 10.2 Platform Administration

Platform IAM authorizes administrative access.

Subscription and Billing enforces commercial use cases but does
not define platform user identity or permissions.

### 10.3 Tenant Administration

Tenant Administration IAM authorizes Tenant administrators.

The module exposes only the subscription information and operations
permitted by their scope and delegation.

## 11. Domain and Integration Events

Candidate events:

- PlanCreated
- PlanPublished
- PlanVersionPublished
- PlanRetired
- SubscriptionCreated
- SubscriptionActivated
- SubscriptionRenewed
- SubscriptionPastDue
- SubscriptionSuspended
- SubscriptionReactivated
- SubscriptionCancellationRequested
- SubscriptionCancelled
- SubscriptionExpired
- SubscriptionPlanChanged
- SubscriptionPeriodStarted
- SubscriptionPeriodEnded
- BillingRecordIssued
- BillingRecordPaid
- BillingRecordOverdue
- PaymentInitiated
- PaymentSucceeded
- PaymentFailed
- RefundRequested
- RefundSucceeded
- RefundFailed
- SubscriptionAvailabilityChanged

Events must include stable identifiers, event type and version,
occurrence time, correlation and causation identifiers, and
the relevant TenantId and SubscriptionId.

Events must not expose payment secrets or unnecessary sensitive data.

## 12. Security and Invariants

1. Every Subscription belongs to exactly one Tenant.
2. A Tenant has at most one current Subscription initially.
3. Academies do not own independent subscriptions initially.
4. Subscription and Billing is the source of truth for subscription
   and payment state.
5. Tenancy is the source of truth for organizational lifecycle.
6. Payment status and subscription status are separate.
7. BillingRecord status and Payment status are separate.
8. Published PlanVersions are immutable.
9. Historical SubscriptionPeriods preserve their original terms.
10. A failed payment does not prove that paid service has expired.
11. A payment provider notification must be authenticated and
    processed idempotently.
12. Subscription events cannot overwrite organizational lifecycle.
13. Entitlements do not replace IAM authorization.
14. Client-supplied Tenant IDs and entitlement values are not
    authoritative.
15. Academic financial operations remain outside this module.

## 13. Open Domain Questions

1. Exact initial Plan and PlanVersion structure.
2. Free plans and trial periods.
3. Supported billing intervals.
4. Automatic renewal behavior.
5. Grace-period duration.
6. Payment retry policy.
7. Immediate versus end-of-period cancellation.
8. Refund and chargeback behavior.
9. Upgrade and downgrade effective dates.
10. Proration and credit calculation.
11. Partial payments and payment allocation.
12. Multiple payment methods.
13. Currency and tax policy.
14. Invoice and receipt requirements.
15. Entitlement overage handling.
16. Administrative subscription overrides.
17. Financial record retention.
18. Payment provider selection.

## 14. Related Documentation

- Subscription and Billing SRS.
- Tenancy Domain Model.
- Tenancy Lifecycle and Domain Management.
- SaaS Operating Model.
- Authorization Model.
- ADR-0011: Tenant and Academy Ownership.
- ADR-0013: Independent Academy Databases.
