# Tenancy — Entity and Database Reference

**Status:** Domain baseline documented; implementation details subject to schema design.
**Database:** Control Plane Database
**Module:** Tenancy

## 1. Responsibility

Tenancy owns the organizational hierarchy and the lifecycle of Tenant, Academy, Branch, Academy domains, and Academy database registrations.

It does not own:
- Subscription commercial terms or billing transactions.
- Platform, Tenant, or Academy user authentication.
- Academy courses, offerings, or academic records.
- Academy-local user permissions.

## 2. Aggregate Roots and Entities

### 2.1 Tenant

**Type:** Aggregate Root  
**Identity:** `TenantId` (`readonly record struct`, Guid-backed)

Represents a customer organization using Cohesio.

Responsibilities:
- Own the organizational relationship with its Academies.
- Maintain its operational lifecycle.
- Provide the organizational boundary for subscription ownership.
- Preserve organizational identity independently of subscription status.

Expected attributes:
- `TenantId`
- `Name`
- `NormalizedName` (if required for uniqueness)
- `Status`
- `CreatedAtUtc`
- `CreatedBy`
- `ModifiedAtUtc`
- `ModifiedBy`
- `ConcurrencyVersion`

Tenant does not own billing invoices, payment methods, or subscription transactions.

### 2.2 Academy

**Type:** Aggregate Root  
**Identity:** `AcademyId`

Represents an independently operated learning organization within a Tenant.

Responsibilities:
- Own Academy identity and operational lifecycle.
- Own its primary domain and verified aliases.
- Identify its Academy database registration.
- Provide the organizational parent for Branches.

Expected attributes:
- `AcademyId`
- `TenantId`
- `Name`
- `Status`
- `PrimaryDomainId` (if represented as an explicit reference)
- `CreatedAtUtc`
- `CreatedBy`
- `ModifiedAtUtc`
- `ModifiedBy`
- `ConcurrencyVersion`

An Academy's local IAM, People, Catalog, Offerings, and academic records belong to its Academy database and their respective modules.

### 2.3 Branch

**Type:** Entity within the Academy organizational boundary  
**Identity:** `BranchId`

Represents a physical, virtual, or organizational branch of an Academy.

Expected attributes:
- `BranchId`
- `AcademyId`
- `Name`
- `Code` (if Academy policy requires one)
- `Status`
- Audit metadata
- `ConcurrencyVersion`

A Branch cannot exist independently of its Academy.

### 2.4 AcademyDomain

**Type:** Entity / domain registration record  
**Identity:** `AcademyDomainId`

Represents a domain or subdomain used to locate an Academy.

Expected attributes:
- `AcademyDomainId`
- `AcademyId`
- `DomainName`
- `NormalizedDomainName`
- `DomainType` (Primary or Alias)
- `VerificationStatus`
- `VerifiedAtUtc`
- `IsPrimary`
- Audit metadata

A domain is a locator, not an authorization credential.

### 2.5 AcademyDatabaseRegistration

**Type:** Entity / infrastructure registration  
**Identity:** `AcademyDatabaseRegistrationId`

Records the database provisioned for an Academy.

Expected attributes:
- `AcademyDatabaseRegistrationId`
- `AcademyId`
- `DatabaseIdentifier`
- `Provider`
- `ProvisioningStatus`
- `ProvisionedAtUtc`
- `SchemaVersion`
- `LastHealthCheckAtUtc`
- Audit metadata

Do not store database passwords or connection secrets in this record. Store secret references in the approved secret-management system.

## 3. Value Objects and Enumerations

The following concepts should be modeled as value objects or enums where appropriate:

- `TenantId`
- `AcademyId`
- `BranchId`
- `AcademyDomainId`
- `AcademyDatabaseRegistrationId`
- `TenantStatus`
- `AcademyStatus`
- `BranchStatus`
- `DomainVerificationStatus`
- `DatabaseProvisioningStatus`

Exact enum members must follow the approved lifecycle documents.

## 4. Database Objects

### 4.1 Required tables

| Table | Purpose |
|---|---|
| `Tenants` | Tenant identity and lifecycle |
| `Academies` | Academy identity and Tenant relationship |
| `Branches` | Academy organizational branches |
| `AcademyDomains` | Primary domains and verified aliases |
| `AcademyDatabaseRegistrations` | Academy database provisioning metadata |

These tables belong to the Control Plane database.

### 4.2 Required constraints and indexes

- Primary key for every entity.
- Foreign key `Academies.TenantId` → `Tenants.TenantId`.
- Foreign key `Branches.AcademyId` → `Academies.AcademyId`.
- Foreign key `AcademyDomains.AcademyId` → `Academies.AcademyId`.
- Unique normalized domain name across the Control Plane.
- At most one primary domain per Academy.
- Unique Academy database registration per Academy for the initial single-database model.
- Indexes on Tenant-to-Academy and Academy-to-Branch access paths.
- Concurrency token on mutable aggregate state.

Use PostgreSQL partial unique indexes for conditional uniqueness where appropriate.

### 4.3 Views

No business-critical view is required by the domain model.

Optional read views may be introduced for:
- Tenant organizational overview.
- Academy provisioning and health overview.
- Domain verification administration.

These are read optimizations, not sources of truth.

### 4.4 Functions and stored procedures

No business workflow should be hidden in stored procedures.

No required stored procedures are currently approved.

### 4.5 Triggers

No business lifecycle triggers are approved.

Use application/domain workflows for:
- Tenant suspension.
- Academy suspension.
- Branch state transitions.
- Domain verification.
- Database provisioning coordination.

Database constraints may enforce structural invariants.

### 4.6 Background jobs

Operational workers may handle:
- Academy database provisioning.
- Provisioning retry and reconciliation.
- Database health checks.
- Domain verification follow-up.
- Retention and domain reservation processing.

These are operational processes, not database triggers. Their scheduling mechanism is an implementation concern.

## 5. Auditing and Concurrency

All persisted entities follow the shared BaseEntity audit standard:
- `CreatedAtUtc`
- `CreatedBy`
- `ModifiedAtUtc`
- `ModifiedBy`

Use explicit application-managed `ConcurrencyVersion` for mutable aggregate roots.

Sensitive lifecycle changes must also create immutable security/audit records.

## 6. Cross-Module References

- Subscription & Billing references `TenantId`.
- Platform IAM references Platform operator identities.
- Tenant IAM references Tenant context.
- Academy IAM lives in each Academy database.
- AcademyUserDirectory is a Control Plane projection, not the source of truth for Academy identities.

No cross-database foreign keys are permitted.

## 7. Deletion and Retention

Ordinary physical deletion is not the default.

Tenant, Academy, and Branch archival/suspension must preserve historical relationships. Retention and legal erasure policies require a separate approved policy.

## 8. Implementation Notes

The exact scalar property types, nullability, indexes, and EF Core configurations must be finalized in persistence design and migrations. This document defines the domain-owned data contract, not a substitute for the final migration files.
