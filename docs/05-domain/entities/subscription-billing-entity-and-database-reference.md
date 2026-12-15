# Subscription & Billing — Entity and Database Reference

**Status:** Domain direction established; detailed commercial catalogue remains subject to approved SRS.
**Database:** Control Plane Database

## 1. Responsibility

Owns the commercial relationship between Cohesio and a Tenant:
- Subscription plans and commercial configuration.
- Tenant subscription lifecycle.
- Subscription periods and renewals.
- Billing records and payment lifecycle.
- Commercial entitlements and subscription-related events.

It does not own Tenant/Academy organizational lifecycle or Academy-local academic data.

## 2. Known Domain Concepts

The following concepts are part of the module's established scope. Exact aggregate boundaries and complete scalar properties must be confirmed against the subscription-billing domain model before implementation.

### 2.1 SubscriptionPlan
Represents a commercial plan available to Tenants.

Potential responsibilities:
- Plan identity and display information.
- Commercial availability.
- Feature/limit configuration.
- Pricing configuration or references to pricing versions.

### 2.2 TenantSubscription
Represents the subscription owned by a Tenant.

Established rule:
- Subscription is Tenant-level.
- Academies do not have independent subscriptions in the initial model.

It must preserve its commercial lifecycle independently of Tenant and Academy operational states.

### 2.3 SubscriptionPeriod
Represents a subscription's effective billing/entitlement period.

Must distinguish:
- Current period.
- Paid-through date.
- Renewal boundary.
- Historical periods.

### 2.4 Invoice
Represents a billing document issued to a Tenant.

Detailed numbering, tax, line-item, credit-note, and legal requirements must be finalized in the billing SRS.

### 2.5 Payment
Represents a payment attempt or recorded payment associated with a billing obligation.

Payment provider integration details and payment state transitions must be specified separately.

### 2.6 SubscriptionChange
Represents a commercial change such as plan change, renewal, cancellation, or other approved subscription adjustment.

Whether this is an aggregate, entity, or immutable record must be finalized during detailed domain design.

## 3. Identity and Shared Standards

Use strongly typed Guid-backed IDs where the domain defines independent identity:
- `SubscriptionPlanId`
- `TenantSubscriptionId`
- `SubscriptionPeriodId`
- `InvoiceId`
- `PaymentId`
- `SubscriptionChangeId`

All persisted entities use shared audit metadata. Financial records require stronger immutable audit history.

## 4. Database Ownership

All commercial records belong to the Control Plane database.

Required table families, subject to final domain-model confirmation:

| Table family | Purpose |
|---|---|
| Subscription plan tables | Plan definitions and versions |
| Tenant subscription tables | Tenant subscription state |
| Subscription period tables | Effective commercial periods |
| Invoice tables | Billing documents and lines |
| Payment tables | Payment records and attempts |
| Subscription change/history tables | Commercial lifecycle history |
| Outbox messages | Reliable integration events |

Do not treat this list as final physical table names.

## 5. Relationships and Constraints

- Tenant subscription references `TenantId`.
- Subscription records must not depend on Academy-local database records.
- Invoice and payment relationships must preserve financial history.
- Financial identifiers and provider references require appropriate uniqueness.
- Monetary amounts require explicit currency and precision.
- Effective periods must be validated for overlap and ordering.
- Provider callbacks must be idempotent.

## 6. Views

No required business-critical views are approved yet.

Potential read models:
- Tenant subscription summary.
- Invoice/payment history.
- Renewal and expiration dashboard.
- Commercial entitlement summary.

Views are projections and must not become authoritative subscription state.

## 7. Functions and Stored Procedures

No business stored procedures are approved.

Financial calculations and lifecycle transitions should be explicit application/domain logic. Database-side functions may be introduced only for a justified technical requirement.

## 8. Triggers

No business lifecycle triggers are approved.

Payment confirmation, renewal, cancellation, and entitlement changes must be explicit workflows with audit and reliable event publication.

## 9. Background Jobs

Potential required operational processes:
- Renewal processing.
- Expiration evaluation.
- Payment reconciliation.
- Provider callback reconciliation.
- Invoice generation where asynchronous.
- Failed event/job retry.
- Domain reservation coordination with Tenancy.

Exact schedules, retry policy, and provider integrations must follow the approved billing design.

## 10. Audit, Concurrency, and Financial Integrity

- Financial records must not be casually overwritten.
- Payment provider events require stable external event identifiers.
- Duplicate callbacks must not duplicate financial effects.
- Subscription transitions require concurrency protection.
- Outbox records must commit atomically with local subscription changes.
- Financial audit history must be immutable and independently queryable.

## 11. Important Boundary

Tenancy owns the Tenant and Academy hierarchy. Subscription & Billing owns commercial subscription state. A subscription event may influence organizational availability through an explicit integration contract, but it does not directly mutate Tenancy entities.
