# Tenancy — Business Rules Catalogue

**Status:** Accepted rules and identified policy boundaries

## 1. Rule Format

Each rule has an identifier, statement, enforcement owner, and expected failure behavior. Error codes shown below are proposed stable identifiers and must be registered in the shared error catalogue.

## 2. Tenant Rules

### TEN-001 — Tenant owns Academies
An Academy must belong to exactly one Tenant.

- Enforcement: Domain + database FK.
- Failure: `tenancy.academy.tenant_required`.

### TEN-002 — Tenant suspension affects descendants
When a Tenant becomes suspended, its Academies and Branches become unavailable for normal operations.

- Enforcement: Application orchestration + authorization/availability checks.
- Do not rewrite every descendant's independent lifecycle state merely to represent inherited unavailability.
- Failure: `tenancy.tenant.unavailable`.

### TEN-003 — Parent reactivation does not override child state
Reactivating a Tenant does not automatically reactivate an Academy or Branch that is independently suspended or inactive.

- Enforcement: Domain/Application.
- Failure: `tenancy.resource.not_operational`.

## 3. Academy Rules

### TEN-004 — Academy belongs to one Tenant
An Academy cannot be attached to multiple Tenants.

- Enforcement: Domain + database FK.

### TEN-005 — Academy database readiness
An Academy must have a successfully provisioned and ready database before normal Academy operations are enabled.

- Enforcement: Application workflow + provisioning state.
- Failure: `tenancy.academy.database_not_ready`.

### TEN-006 — Academy suspension preserves data
Suspension disables normal operations but does not physically delete Academy data.

- Enforcement: Application + access policies.

## 4. Branch Rules

### TEN-007 — Branch ownership
A Branch must belong to an Academy.

- Enforcement: Domain + database FK.

### TEN-008 — Branch operational independence
A Branch may be independently inactive or suspended even when its Academy is operational.

- Enforcement: Domain/Application.

### TEN-009 — Branch availability inheritance
A Branch is operational only when its own state and all required parent states permit operation.

- Enforcement: Application/authorization context.

## 5. Domain Rules

### TEN-010 — Domain verification
An unverified domain cannot become the active primary domain.

- Enforcement: Application workflow.
- Failure: `tenancy.domain.not_verified`.

### TEN-011 — Domain uniqueness
A normalized domain name cannot be assigned to more than one Academy.

- Enforcement: Application + unique database constraint.
- Failure: `tenancy.domain.already_registered`.

### TEN-012 — Exactly one primary domain
An Academy cannot have more than one primary domain at a time.

- Enforcement: Application transaction + PostgreSQL partial unique index.

### TEN-013 — Domain is not authorization
Resolving a domain identifies an Academy but does not establish user identity, membership, or permission.

- Enforcement: Authentication and authorization layers.

### TEN-014 — Domain reservation period
The domain reservation period is six months after the Tenant's paid-through subscription expiration.

- A temporary suspension before that expiration does not start the reservation timer.
- Enforcement: Subscription/Billing integration + scheduled operational processing.
- Domain reservation policy must not be inferred from Academy suspension alone.

## 6. Database Registration Rules

### TEN-015 — One initial database registration
The initial architecture expects one active Academy database registration per Academy.

- Enforcement: Application + unique constraint.
- Future sharding or migration may require registration history.

### TEN-016 — Secrets are not stored as registration data
Database credentials and secrets must be held in the approved secret-management system.

- Enforcement: Infrastructure/configuration/security.

## 7. Cross-Module Rules

### TEN-017 — Subscription is not organizational lifecycle
A Tenant's subscription status and an Academy's operational status are separate concepts.

- Enforcement: Subscription & Billing and Tenancy contracts.
- Do not use one status field to represent both.

### TEN-018 — Academy IAM is Academy-local
Academy identity credentials and permissions are owned by Academy IAM, not the Control Plane projection.

- Enforcement: IAM architecture.

## 8. Enforcement Principle

Business rules belong in Domain/Application workflows. Database constraints protect structural invariants. Triggers and stored procedures must not silently replace the documented lifecycle workflows.
