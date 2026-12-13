# Subscription & Billing — Business Rules Catalogue

**Status:** Established commercial boundaries; detailed billing rules pending final SRS approval.

## 1. Ownership Rules

### SUB-001 — Tenant-level subscription
The Tenant owns the subscription in the initial Cohesio commercial model.

- Enforcement: Subscription & Billing domain.
- Academy-level independent subscriptions are out of scope initially.

### SUB-002 — Commercial lifecycle is independent
Subscription lifecycle and organizational lifecycle are separate.

- Tenancy owns Tenant/Academy/Branch operational states.
- Subscription & Billing owns commercial subscription state.
- Enforcement: module contracts and application workflows.

### SUB-003 — No implicit Academy subscription
Creating another Academy under an existing Tenant does not automatically create a separate subscription.

- Enforcement: Application workflow.

## 2. Period Rules

### SUB-004 — Paid-through date is explicit
The system must preserve the date through which the Tenant has paid.

- Enforcement: Subscription domain and persistence.

### SUB-005 — Temporary suspension does not rewrite paid-through
A temporary operational suspension does not itself change the commercial paid-through date.

- Enforcement: Subscription & Billing / Tenancy integration.

### SUB-006 — Renewal is idempotent
Repeated processing of the same renewal request or provider event must not create duplicate periods or charges.

- Enforcement: Application idempotency + unique constraints.

## 3. Billing Integrity Rules

### SUB-007 — Historical billing preservation
Issued financial records must preserve their historical meaning.

- Enforcement: Domain/Application + immutable audit strategy.

### SUB-008 — Explicit currency
Every monetary amount must have an explicit currency.

- Enforcement: Domain value object and database schema.

### SUB-009 — Explicit precision
Monetary values must use a deliberate precision/scale strategy; binary floating-point must not be used for money.

- Enforcement: Domain + persistence.

### SUB-010 — Provider event deduplication
A payment provider event must be processed at most once for its business effect, even if delivered multiple times.

- Enforcement: Inbox/idempotency + unique provider event identity.

### SUB-011 — Payment reconciliation
The local payment state must be reconcilable against the provider's authoritative records.

- Enforcement: Application workflow and operational reconciliation.

## 4. Plan Rules

### SUB-012 — Historical terms remain stable
Changing a plan must not silently change the commercial terms of already-issued historical billing records.

- Enforcement: Versioned plan or immutable commercial snapshot.

The exact snapshot strategy remains a design decision until the complete billing model is approved.

## 5. Integration Rules

### SUB-013 — Billing does not own organizational state
Subscription & Billing publishes commercial events; Tenancy decides how those events affect organizational lifecycle.

- Enforcement: Integration contracts.

### SUB-014 — No cross-database billing access
Academy modules must not read or write Control Plane billing tables directly.

- Enforcement: Architecture and database boundaries.

## 6. Decisions Still Requiring Approval

The following must not be invented during implementation:
- Whether a Tenant may have multiple active subscriptions.
- Trial and grace-period rules.
- Proration behavior.
- Upgrade/downgrade effective dates.
- Cancellation timing and refund policy.
- Tax and invoice numbering requirements.
- Partial payments and payment allocation.
- Refund and chargeback lifecycle.
- Supported payment providers.
- Exact entitlement calculation and caching behavior.

These require explicit commercial requirements and approval.
