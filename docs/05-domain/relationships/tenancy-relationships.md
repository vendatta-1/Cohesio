# Tenancy — Relationship Reference

**Status:** Accepted domain direction

## 1. Organizational Hierarchy

```mermaid
erDiagram
    TENANT ||--o{ ACADEMY : owns
    ACADEMY ||--o{ BRANCH : contains
    ACADEMY ||--o{ ACADEMY_DOMAIN : uses
    ACADEMY ||--|| ACADEMY_DATABASE_REGISTRATION : provisions
```

## 2. Relationship Definitions

### Tenant → Academy
- Cardinality: one Tenant to many Academies.
- Each Academy belongs to exactly one Tenant.
- An Academy cannot be reassigned to another Tenant through an ordinary update.
- Tenant lifecycle affects descendant availability.
- Subscription ownership is Tenant-level, but commercial state is owned by Subscription & Billing.

### Academy → Branch
- Cardinality: one Academy to many Branches.
- Each Branch belongs to exactly one Academy.
- Branches cannot be shared between Academies.
- Branch state is independently maintained.
- An Academy can have multiple Branches with different operational states.

### Academy → AcademyDomain
- Cardinality: one Academy to one or more domain registrations, subject to domain policy.
- Exactly one primary domain is allowed at a time.
- Additional domains must be verified aliases.
- A domain must be globally unique in the Control Plane.
- Domain resolution identifies an Academy; it does not authorize the requester.

### Academy → AcademyDatabaseRegistration
- Initial model: one active database registration per Academy.
- Provisioning metadata is Control Plane data.
- Academy-local business data remains in the Academy database.
- Future database migration or dedicated deployment may require registration history.

## 3. Aggregate and Consistency Boundaries

- Tenant, Academy, and Branch have distinct identities.
- The organizational hierarchy does not imply that all descendants are one aggregate.
- Cross-aggregate lifecycle coordination belongs to Application workflows.
- Provisioning an Academy database is an asynchronous infrastructure workflow.
- A database registration is not permission to access the database.

## 4. Cross-Module Relationships

| External module | Reference | Rule |
|---|---|---|
| Subscription & Billing | `TenantId` | Billing owns subscription state |
| Tenant IAM | `TenantId` | Tenant context is not Academy identity |
| Academy IAM | `AcademyId` | Local IAM is stored in Academy DB |
| Catalog | `AcademyId` | Catalog belongs to one Academy |
| Course Offerings | `AcademyId`, `BranchId` | Branch must belong to the Academy |
| Platform IAM | Platform actor identity | Platform operators are not Tenant users |

These are contract-level references. Do not introduce cross-database foreign keys.

## 5. Database Representation

Use local Control Plane foreign keys for:
- Academy → Tenant.
- Branch → Academy.
- AcademyDomain → Academy.
- AcademyDatabaseRegistration → Academy.

Use indexes to support hierarchy navigation and domain resolution.

## 6. Historical Relationships

- Archiving a Branch must not erase historical academic references.
- Suspending an Academy must not delete its Branches.
- Tenant suspension must preserve descendant state.
- Reactivation of a parent must not automatically reactivate a child that remains independently suspended or inactive.
- Domain reservation and release must preserve the approved reservation period.

## 7. Prohibited Relationships

- A Branch must not belong to multiple Academies.
- An Academy must not belong to multiple Tenants.
- An Academy domain must not be used as an authorization scope by itself.
- A Control Plane projection must not become the source of truth for Academy-local identities.
