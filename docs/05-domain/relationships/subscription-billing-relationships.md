# Subscription & Billing — Relationship Reference

**Status:** Commercial ownership boundaries established; detailed cardinalities pending final domain-model approval.

## 1. Context

A Tenant owns the commercial subscription. Academies are organizational units beneath the Tenant and do not own separate subscriptions in the initial release.

## 2. Conceptual Relationships

```mermaid
erDiagram
    TENANT ||--o{ TENANT_SUBSCRIPTION : subscribes
    SUBSCRIPTION_PLAN ||--o{ TENANT_SUBSCRIPTION : defines
    TENANT_SUBSCRIPTION ||--o{ SUBSCRIPTION_PERIOD : has
    TENANT_SUBSCRIPTION ||--o{ INVOICE : bills
    INVOICE ||--o{ PAYMENT : receives
```

This diagram expresses conceptual relationships. The final aggregate boundaries and exact cardinalities must follow the approved Subscription & Billing domain model.

## 3. Tenant Relationship

- Subscription & Billing references `TenantId`.
- Tenant remains owned by Tenancy.
- Subscription & Billing must not create or update Tenant records directly.
- A Tenant may have historical subscription records.
- The exact rule for simultaneous active subscriptions must be finalized in the billing SRS.

## 4. Plan Relationship

- A subscription references the applicable plan definition/version.
- Historical subscriptions must preserve the commercial terms that applied to them.
- Updating a plan must not silently rewrite existing historical invoices or subscription periods.
- Plan versioning/snapshot strategy must be finalized before implementation.

## 5. Subscription and Period Relationship

- A subscription has effective commercial periods.
- Paid-through date must be distinguishable from temporary operational suspension.
- Renewal must be idempotent.
- Period boundaries must use an explicit timezone policy and UTC instants.

## 6. Invoice and Payment Relationship

- Invoices represent billing obligations.
- Payments represent recorded payment activity or attempts.
- A payment provider callback is not itself proof that a local transaction has been applied exactly once.
- Payment reconciliation must be idempotent.
- Refunds, credit notes, partial payments, and payment allocation cardinality require explicit SRS decisions.

## 7. Cross-Module Relationships

| Module | Relationship | Boundary |
|---|---|---|
| Tenancy | `TenantId` | Tenancy owns Tenant lifecycle |
| Platform IAM | Actor reference | Platform operators administer commercial records |
| Tenant IAM | Tenant context | Tenant users may have commercial permissions |
| Academy IAM | None by direct DB FK | Academy-local users are not billing authority by default |
| Communication | Integration events | Sends approved subscription notifications |
| Infrastructure | Operational jobs | Runs reconciliation and scheduled processing |

## 8. Database Boundaries

All commercial tables live in the Control Plane database.

Do not create cross-database foreign keys to Academy databases. Do not let Academy-local modules query billing tables directly.

## 9. Event Relationships

Subscription lifecycle events may be consumed by Tenancy to determine organizational availability.

Tenancy must not infer commercial state from Academy state, and Subscription & Billing must not directly mutate Academy/Branch lifecycle state.

## 10. Historical Integrity

- Preserve invoice and payment history.
- Preserve the subscription terms that applied to a historical billing period.
- Avoid destructive cascades across financial records.
- Reconciliation records must remain traceable to provider events.
