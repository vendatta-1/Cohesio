# Tenancy Domain Model

| Property | Value |
|---|---|
| Document ID | COH-DOM-TEN-001 |
| Status | Proposed |
| Version | 0.1 |
| Date | 2026-12-11 |
| Module | Tenancy |

## 1. Purpose

This document defines the core domain concepts, ownership boundaries,
relationships, invariants, and lifecycle responsibilities of the Tenancy
module.

Tenancy establishes the organizational structure and trusted
organizational context used by the rest of Cohesio.

It does not own customer authentication, academic operations, or
subscription billing transactions.

## 2. Domain Boundaries

The Tenancy module owns:

- Tenant identity and organizational information.
- Academy identity and organizational information.
- Branch identity and organizational information.
- Organizational relationships and lifecycle.
- Academy domain assignments and verification metadata.
- Organizational configuration.
- Academy database registration and provisioning metadata.
- Organizational availability evaluation.

The following responsibilities belong elsewhere:

| Responsibility | Owner |
|---|---|
| Platform operator accounts and authorization | Platform IAM |
| Tenant administrator accounts and authorization | Tenant Administration IAM |
| Academy accounts, credentials, roles, and permissions | Academy IAM |
| Person and specialized profiles | People |
| Subscription plans, billing, payments, and subscription transactions | Subscription and Billing |
| Courses, curriculum, and academic operations | Their respective Academy modules |
| Background job execution infrastructure | Platform infrastructure |

Tenancy may consume subscription state and expose organizational
availability information without owning subscription billing records.

## 3. Organizational Hierarchy

The organizational hierarchy is:

Tenant → Academy → Branch

### 3.1 Tenant

A Tenant represents an independent customer organization using Cohesio.

A Tenant is the top-level organizational ownership boundary.

Responsibilities:

- Owns zero or more Academies.
- Holds the relationship to its subscription.
- Maintains customer organizational identity and configuration.
- Provides the organizational boundary for Tenant Administration IAM.
- Governs the availability of its descendant Academies.

A Tenant may exist before creating an Academy.

A Tenant does not directly own Academy operational records.

### 3.2 Academy

An Academy represents an independently managed educational platform
belonging to exactly one Tenant.

Responsibilities:

- Owns its Academy identity and configuration.
- Has its own operational database registration.
- Has one or more assigned verified domains once domain configuration
  is established.
- Owns its local Academy IAM context through the Academy IAM module.
- Provides the organizational boundary for Academy-owned business data.
- May contain multiple Branches.

Every Academy belongs to exactly one Tenant.

An Academy must not share its operational database with another Academy.

The Academy's identity remains stable when its domain changes.

### 3.3 Branch

A Branch represents a physical or organizational subdivision of
exactly one Academy.

Examples include:

- A physical educational location.
- A campus.
- An organizational teaching branch.

Responsibilities:

- Maintains branch identity and organizational information.
- Belongs to exactly one Academy.
- Has its own lifecycle status.
- May be referenced by other Academy modules.

Tenancy owns the Branch identity and organizational metadata.

Academic, scheduling, attendance, and other operational records
associated with a Branch belong to their respective business modules.

A Branch does not have an independent subscription or database
in the initial architecture.

## 4. Core Domain Concepts

### 4.1 Tenant

Suggested conceptual attributes:

- TenantId
- Name
- LegalName (optional)
- OrganizationType
- Status
- CreatedAt
- UpdatedAt
- ArchivedAt (optional)

TenantId is a stable identifier and must never be reused.

A Tenant's subscription relationship is represented through an
identifier or explicit contract with Subscription and Billing.

Tenancy must not duplicate subscription billing transactions.

### 4.2 Academy

Suggested conceptual attributes:

- AcademyId
- TenantId
- Name
- DisplayName
- Status
- CreatedAt
- UpdatedAt
- ArchivedAt (optional)

AcademyId is stable and globally unique within Cohesio.

TenantId identifies the Academy's owning Tenant.

An Academy's operational identity must not depend on its current domain.

### 4.3 Branch

Suggested conceptual attributes:

- BranchId
- AcademyId
- Name
- Code (optional)
- Description (optional)
- Address or location information (optional)
- Status
- CreatedAt
- UpdatedAt
- ArchivedAt (optional)

BranchId is stable and must not be reused.

Branch codes, if supported, must have a clearly defined uniqueness
scope within the Academy.

### 4.4 AcademyDomain

AcademyDomain represents a domain assigned to an Academy.

Suggested conceptual attributes:

- AcademyDomainId
- AcademyId
- Hostname
- DomainType
- IsPrimary
- VerificationStatus
- LifecycleStatus
- VerifiedAt (optional)
- ActivatedAt (optional)
- ReservedUntil (optional)
- ReleasedAt (optional)
- CreatedAt

Domain types initially include:

- PlatformManagedSubdomain
- CustomDomain

A domain assignment belongs to exactly one Academy at a time.

A normalized hostname must not be actively assigned to multiple
Academies.

An Academy may have multiple active verified domains, but exactly
one must be designated Primary once domain configuration is established.

Changing the Primary Domain must not change AcademyId, TenantId,
Academy database identity, memberships, or academic records.

Domain verification establishes control of a hostname. It does not
establish user identity or grant authorization.

### 4.5 AcademyDatabaseRegistration

AcademyDatabaseRegistration represents the Control Plane's knowledge
of the operational database assigned to an Academy.

Suggested conceptual attributes:

- AcademyDatabaseRegistrationId
- AcademyId
- Provider
- DatabaseIdentifier
- Location or server reference
- ProvisioningStatus
- SchemaVersion
- CreatedAt
- LastVerifiedAt (optional)

The registration identifies the Academy's operational database
without transferring ownership of Academy operational records
to the Control Plane.

Connection secrets must be stored in an appropriate protected
secret-management system. They must not be exposed through ordinary
organizational APIs or logs.

Each Academy must have exactly one active operational database
registration in the initial architecture.

The registration lifecycle must support:

- Provisioning
- Ready
- Failed
- Maintenance
- Decommissioned

A database must be Ready before its Academy becomes operational.

Provisioning attempts, retries, and execution history are operational
workflow records. They should not be confused with the Academy
aggregate itself.

## 5. Aggregate Boundaries

The following are proposed aggregate boundaries:

### 5.1 Tenant Aggregate

Tenant is responsible for:

- Tenant identity.
- Tenant organizational information.
- Tenant lifecycle.
- Tenant-level organizational invariants.

Tenant operations must not directly modify Academy operational data.

Creating or managing an Academy is performed through explicit
Tenancy application use cases.

### 5.2 Academy Aggregate

Academy is responsible for:

- Academy identity.
- Tenant ownership reference.
- Academy organizational information.
- Academy lifecycle.
- Academy-level organizational invariants.

Academy creation coordinates domain and database provisioning
through explicit application workflows.

The Academy must not become operational before its required
infrastructure is ready.

### 5.3 Branch Aggregate

Branch is responsible for:

- Branch identity.
- Academy ownership reference.
- Branch organizational information.
- Branch lifecycle.

Branch status changes must not silently change the Academy's status.

### 5.4 AcademyDomain Aggregate

AcademyDomain is responsible for:

- Domain assignment.
- Domain uniqueness.
- Verification lifecycle.
- Primary-domain designation.
- Reservation and release lifecycle.

Domain changes must be audited.

### 5.5 Database Registration

AcademyDatabaseRegistration maintains the trusted relationship
between an Academy and its operational database.

Provisioning orchestration may span multiple background operations
and cannot assume a distributed ACID transaction.

## 6. Lifecycle Model

### 6.1 Organizational Lifecycle

The initial organizational lifecycle vocabulary is:

- Provisioning
- Active
- Suspended
- Deactivated
- Archived

Exact allowed transitions, actor permissions, and transition guards
must be defined in a separate lifecycle specification.

Organizational lifecycle status must be distinguished from effective
operational availability.

### 6.2 Effective Availability

Effective availability is evaluated using:

1. The organization's own lifecycle status.
2. The effective availability of its parent organization.
3. Applicable Tenant subscription availability.

Examples:

- An Active Branch under a Suspended Academy is unavailable.
- An Active Academy under a Suspended Tenant is unavailable.
- Reactivating a Tenant does not reactivate a separately Suspended Academy.
- Reactivating an Academy does not reactivate a separately
  Deactivated or Archived Branch.

Effective availability must not overwrite the organization's
stored lifecycle status.

### 6.3 Domain Lifecycle

Domain verification and domain assignment are separate concerns.

The domain lifecycle must distinguish:

- Pending verification.
- Verified.
- Active assignment.
- Reserved.
- Released.
- Removed.

Only a verified and active domain assignment may be used for normal
Academy routing.

A domain reservation begins from the Tenant's paid-through
subscription expiration date under the agreed reservation policy.

Temporary suspension before that date does not independently
start the six-month reservation period.

After the reservation period, the domain becomes eligible for
reassignment subject to fresh ownership verification where applicable.

Domain reservation does not mean the Academy or Tenant has been deleted.

### 6.4 Database Provisioning Lifecycle

Academy database provisioning is an independent technical lifecycle.

An Academy may exist while its database is Provisioning or Failed.

However, it must not become operational until its database registration
is Ready and required initialization has completed.

Provisioning must be retryable, observable, and recoverable.

## 7. Subscription Relationship

Subscription and Billing owns:

- Subscription records.
- Plans and commercial entitlements.
- Billing periods.
- Payment records.
- Renewal and cancellation workflows.
- Paid-through dates and billing history.

Tenancy owns the Tenant-to-subscription organizational relationship
and consumes the subscription availability state required to evaluate
organizational availability.

The Tenant is the initial subscription ownership boundary.

Academies do not have independent subscriptions in the initial model.

Tenant subscription expiration can make all descendant Academies
and Branches unavailable without overwriting their individual
lifecycle statuses.

## 8. IAM Relationships

Tenancy does not own user accounts, credentials, or role assignments.

Tenant Administration IAM references TenantId when managing
Tenant-scoped administrators.

Academy IAM references AcademyId when managing Academy-local accounts
and authorization.

Platform IAM remains independent of customer organizational identity.

An Academy domain identifies the organizational context for request
routing. It does not prove that the requester is authorized to access
that Academy.

All organizational ownership and authorization checks must be
performed using trusted server-side context.

## 9. Data Ownership and Persistence

### 9.1 Control Plane

The Control Plane owns the authoritative records for:

- Tenant.
- Academy.
- Branch.
- AcademyDomain.
- AcademyDatabaseRegistration.
- Organizational configuration.
- Organizational lifecycle and audit metadata.

It may also maintain derived projections from Academy databases.

Derived projections do not transfer ownership of Academy data.

### 9.2 Academy Data Plane

Each Academy database owns its Academy operational records, including:

- Academy IAM accounts and credentials.
- People and profiles.
- Academic catalog and curriculum.
- Course offerings and enrollment.
- Teaching and scheduling.
- Attendance and assessments.
- Grades and learning progress.
- Academy-specific operational configuration.

Each Academy's modules own their respective schemas and persistence
boundaries within that Academy database.

The Control Plane must not become a secondary store for Academy
operational records.

### 9.3 Database Isolation

Cross-Academy operations must not rely on shared SQL queries.

Cross-Academy reporting and integration require explicit contracts,
authorized data exchange, and aggregation strategies.

Academy databases must support independent migrations, backup,
and restoration.

## 10. Domain Events

The following are candidate domain or integration events:

- TenantCreated
- TenantUpdated
- TenantSuspended
- TenantReactivated
- TenantArchived
- AcademyCreated
- AcademyUpdated
- AcademyActivated
- AcademySuspended
- AcademyArchived
- BranchCreated
- BranchUpdated
- BranchStatusChanged
- AcademyDomainAdded
- AcademyDomainVerificationCompleted
- AcademyPrimaryDomainChanged
- AcademyDomainActivated
- AcademyDomainReserved
- AcademyDomainReleased
- AcademyDatabaseProvisioningStarted
- AcademyDatabaseProvisioningCompleted
- AcademyDatabaseProvisioningFailed
- AcademyDatabaseRegistrationChanged

Events must contain stable identifiers and the minimum information
required by consumers.

Integration events must follow the platform's reliability conventions,
including idempotent processing and appropriate retry/reconciliation.

Events must not expose database credentials, secrets, or unnecessary
personal information.

## 11. Security and Invariants

The following invariants must hold:

1. Every Academy belongs to exactly one Tenant.
2. Every Branch belongs to exactly one Academy.
3. Every Academy has its own operational database.
4. An Academy must not become operational before database readiness.
5. A domain cannot be actively assigned to multiple Academies.
6. An Academy has at most one Primary Domain.
7. Domain resolution does not grant authentication or authorization.
8. A client cannot choose an arbitrary Academy database.
9. Tenant suspension affects descendant availability without
   overwriting child lifecycle statuses.
10. Parent reactivation does not override independent child states.
11. Control Plane metadata does not become authoritative Academy
    operational data.
12. Subscription billing records are owned by Subscription and Billing.
13. Cross-Academy access is denied by default.
14. Organizational lifecycle and domain changes are auditable.
15. Stable organizational identifiers are never reused.

## 12. Open Domain Questions

The following decisions require separate specification:

1. Tenant ownership transfer and approval workflow.
2. Exact organizational lifecycle transition matrix.
3. Reactivation rules after archival.
4. Permanent deletion and retention policy.
5. Exact configuration inheritance between Tenant and Academy.
6. Whether Branch codes are mandatory and their uniqueness scope.
7. Domain verification renewal and revalidation policy.
8. Early subscription cancellation behavior before paid-through expiration.
9. Database hosting, allocation, and provider strategy.
10. Database replacement and migration between database servers.
11. Academy database decommissioning and restoration lifecycle.
12. Exact Academy database schema-version compatibility policy.
13. Exact boundaries between Tenancy and Subscription/Billing application
    contracts.
14. Domain reassignment and reservation edge cases.

These questions must be resolved before the corresponding production
workflows are implemented.

## 13. Related Documentation

- Tenancy SRS.
- SaaS Operating Model.
- Architecture Overview.
- ADR-0002: Academy-Isolated SaaS Architecture.
- IAM Module Boundaries.
- Authorization Model.
