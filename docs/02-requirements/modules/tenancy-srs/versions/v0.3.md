# Tenancy Module — Software Requirements Specification

| Property | Value |
|---|---|
| Document ID | COH-SRS-TEN |
| Version | 0.3 |
| Status | Draft |
| Date | 2026-12-11 |
| Module | Tenancy |

## 1. Purpose

The Tenancy module manages the organizational structure, ownership,
organizational identity, domain configuration, subscription context,
and lifecycle of organizations within Cohesio.

It provides the organizational foundation upon which other modules
operate.

## 2. Scope and Responsibilities

### 2.1 Responsibilities

The module owns:

- Tenant identity and organizational information.
- Academy identity and organizational information.
- Branch identity and organizational information.
- Tenant-to-Academy relationships.
- Academy-to-Branch relationships.
- Organizational lifecycle and status.
- Domain registration, verification, and assignment.
- Tenant and Academy configuration.
- Subscription-related organizational availability.
- Academy database registration and provisioning metadata.

### 2.2 Out of Scope

The module does not own:

- User credentials and authentication.
- Membership authorization and permission evaluation.
- Course and curriculum data.
- Enrollment and academic participation.
- Learning progress, attendance, assessments, or grades.
- Communication and collaboration workflows.

These responsibilities belong to their respective modules.

## 3. Organizational Model

The organizational hierarchy is:

Tenant → Academy → Branch

### 3.1 Tenant

A Tenant represents an independent educational organization using Cohesio.

Requirements:

- A Tenant may contain multiple Academies.
- A Tenant may temporarily exist without an Academy.
- Tenant provisioning does not require immediate Academy creation.
- Educational operations require at least one Active Academy.
- A Tenant is the initial subscription ownership boundary.
- Tenant organizational information is stored in the central database.

### 3.2 Academy

An Academy represents an independently managed educational organization
within a Tenant.

Requirements:

- Every Academy belongs to exactly one Tenant.
- A Tenant may contain multiple Academies.
- An Academy has its own identity, configuration, and domain assignments.
- Each Academy has its own operational database.
- Academy identity and organizational information are stored centrally.
- Academy operational data is stored in its own database.

### 3.3 Branch

A Branch represents a physical or organizational subdivision of an Academy.

Requirements:

- Every Branch belongs to exactly one Academy.
- An Academy may contain multiple Branches.
- Branch organizational information is stored centrally.
- Branch-specific operational data ownership will be determined by
  the responsible business module.

## 4. Domain Management

### 4.1 Domain Types

The platform supports:

- Platform-managed subdomains.
- Custom domains owned or controlled by the Academy.

An Academy may have multiple active verified domains.

### 4.2 Primary and Additional Domains

- Each Academy has exactly one Primary Domain once domain configuration
  is established.
- An Academy may have additional verified domains.
- Only one domain may be Primary at a time.
- All active domains assigned to an Academy resolve to the same Academy.
- A domain cannot be actively assigned to multiple Academies.
- Changing the Primary Domain must not change Academy identity,
  ownership, memberships, or operational data.

### 4.3 Domain Verification

- Custom domains must pass ownership verification before activation.
- Domain verification must be repeatable.
- Domain ownership must be rechecked when required by platform policy.
- Domain resolution identifies organizational context but does not
  grant authentication or authorization.

### 4.4 Domain Reservation and Release

When the Tenant's paid-through subscription period ends:

- The Tenant and its Academies become unavailable for normal operations,
  subject to the lifecycle policy.
- Each associated Academy domain enters a six-month reservation period.
- A reserved domain cannot be assigned to another Academy.
- The reservation period starts from the paid-through expiration date.
- Temporary suspension before the paid-through expiration date does
  not independently start this countdown.
- After the six-month reservation period, the domain becomes eligible
  for reassignment.
- Reassignment requires fresh ownership verification where applicable.

Domain expiration, organizational suspension, archival, and domain
release are separate lifecycle events.

## 5. Organizational Lifecycle

### 5.1 Lifecycle States

The organizational lifecycle includes:

- Provisioning
- Active
- Suspended
- Deactivated
- Archived

Exact transition permissions and operational effects must be enforced
through explicit lifecycle rules.

### 5.2 Tenant Suspension

- Tenant subscription availability governs all Academies under it.
- Academy-level independent subscriptions are not supported in the
  initial subscription model.
- When the Tenant's paid-through period expires, its Academies and
  Branches become unavailable for normal operations.
- Child records retain their own lifecycle statuses.
- Tenant suspension does not physically delete organizational or
  operational data.

### 5.3 Academy Suspension

- An Academy suspension makes its Branches operationally unavailable.
- Branch records and their individual statuses are preserved.
- Reactivating an Academy does not automatically activate a Branch
  that has its own inactive or suspended status.

### 5.4 Effective Availability

Effective availability depends on both the organization's own status
and the statuses of its ancestors.

An Active Branch under a Suspended Academy is not operationally
available.

An Active Academy under a Suspended Tenant is not operationally
available.

Reactivation of a parent does not override an independently
Suspended, Deactivated, or Archived child.

## 6. Archival and Deletion

- Ordinary organizational deletion must not physically erase records.
- Tenant and Academy records must support archival or soft deletion.
- Archived organizations are unavailable for normal operations.
- Historical relationships and audit records must remain consistent.
- Permanent deletion is a separate restricted process.
- Permanent erasure must consider legal obligations, retention policies,
  backups, and applicable data-erasure requirements.

The exact retention and permanent-erasure policies remain to be defined.

## 7. Database Architecture

### 7.1 Architecture Model

Cohesio uses a central Control Plane database and individual Academy
databases.

The central database stores organizational and platform-management
metadata.

Each Academy has its own operational database.

### 7.2 Central Control Plane Database

The central database owns:

- Tenant records.
- Academy records.
- Branch records.
- Organizational relationships.
- Organizational configuration.
- Domain registrations and verification metadata.
- Subscription ownership and paid-through information.
- Academy database registration and provisioning metadata.
- Organizational lifecycle and audit metadata.

The central database must not become a secondary storage location
for Academy operational records.

### 7.3 Academy Operational Database

Each Academy has an individual database containing its operational
data.

Examples include:

- Academic catalog and curriculum.
- Course offerings.
- Academy-specific academic participation.
- Enrollments.
- Attendance.
- Assignments and submissions.
- Assessments and grades.
- Learning progress.
- Other Academy-owned operational records.

Exact module ownership and data boundaries will be defined in the
corresponding module specifications.

### 7.4 Database Provisioning

- Creating an Academy initiates provisioning of its operational database.
- The Academy must not become operational until required provisioning
  and registration steps have completed successfully.
- The central database maintains the Academy's database registration.
- Provisioning operations must be retryable and recoverable.
- Failed provisioning must not leave an Academy falsely marked as ready.

### 7.5 Database Routing

- Requests must resolve the Academy context before accessing its
  operational database.
- Domain resolution identifies the intended Academy.
- Authentication and authorization must independently verify access.
- Database routing must use trusted server-side metadata.
- A client must never choose an arbitrary database connection.

### 7.6 Isolation

- An Academy must not access another Academy's operational database
  through ordinary application operations.
- Cross-Academy data access requires explicit authorization and
  controlled application workflows.
- Database credentials and connection metadata must be protected.
- Database isolation must be tested.

### 7.7 Migrations and Backups

- Academy databases must support versioned migrations.
- The platform must track database schema compatibility.
- Migration execution across multiple Academy databases must be
  observable and recoverable.
- Academy databases must support independent backup and restoration.
- Recovery procedures must preserve the relationship between central
  organizational records and Academy database registration.

### 7.8 Cross-Academy Operations

- Modules must not assume that data belonging to different Academies
  can be accessed through a shared SQL query.
- Cross-Academy reporting and collaboration require explicit contracts
  and aggregation strategies.
- Data sharing must be authorized, limited, and auditable.

## 8. Module Boundaries

Other modules consume Tenancy capabilities through explicit contracts.

They must not directly manipulate Tenancy-owned tables or depend on
Tenancy's internal DbContext or persistence implementation.

Tenancy does not own the business records of other modules.

## 9. Security and Auditing

The system must:

- Enforce Tenant and Academy ownership boundaries.
- Resolve organizational context on the server.
- Prevent domain resolution from being treated as authorization.
- Audit organizational creation and modification.
- Audit domain verification, activation, reassignment, and removal.
- Audit lifecycle and ownership changes.
- Protect database registration and connection metadata.
- Prevent unauthorized cross-Academy access.

## 10. Open Requirements

The following matters require further specification:

1. Can a Tenant transfer ownership, and what approval workflow is required?
2. Can a Tenant be permanently deleted, and under which retention rules?
3. What exact lifecycle transitions are allowed?
4. Can a Tenant be reactivated after archival?
5. What happens to existing Academy databases after permanent archival?
6. What is the exact domain verification renewal policy?
7. What happens when a Tenant's subscription is cancelled before its
   paid-through expiration date?
8. What are the exact Tenant and Academy configuration inheritance rules?
9. What database hosting and allocation strategy will be used?
10. How will global identity and Academy-specific memberships be
    represented across separate databases?
11. How will Academy database migrations be coordinated at scale?
12. How will cross-Academy reporting and collaboration aggregate data?

## 11. Related Modules

- Identity and Access Management
- People
- Academic Catalog
- Enrollment
- Collaboration
- Subscription and Billing

## 12. Document Governance

This document is Draft version 0.2.

It must be reviewed and approved before implementation requirements
are treated as final.


## 13. Control Plane and Academy Data Plane

Cohesio operates a central Control Plane and independent Academy
Data Plane environments.

The Control Plane owns platform-wide organizational and operational
management.

Each Academy owns its identity, credentials, permissions, profiles,
and operational records in its own database.

Shared application infrastructure does not imply shared customer
identity or shared operational data.

The detailed operating model is defined in
`docs/03-architecture/saas-operating-model.md`.

## 14. Academy User Directory Projection

The Control Plane maintains a denormalized projection of Academy users.

The projection supports platform-wide statistics, Academy user counts,
account-status summaries, and approved operational management.

Requirements:

- The Academy database remains the authoritative source of its users.
- Every projected user is identified by the combination of Academy ID
  and Academy-local User ID.
- Local user IDs are not assumed to be globally unique.
- The projection must not authenticate Academy users.
- Password hashes, refresh tokens, MFA secrets, recovery codes, and
  authentication secrets must never be copied.
- Personal information must be limited to approved platform purposes.
- Updates must use reliable background synchronization.
- Synchronization must support retries, idempotency, and reconciliation.
- Projection failure must not invalidate an otherwise successful
  Academy-local user operation.
- The projection must support eventual consistency.

## 15. Background Processing

The platform must support reliable background processing for:

- Academy database provisioning.
- Database migration orchestration.
- User directory synchronization.
- Subscription lifecycle operations.
- Domain reservation and release.
- Notifications.
- Health monitoring.
- Backup coordination.
- Reconciliation and failed-operation recovery.

Background processing must be observable and recoverable.

Cross-database operations must not assume a distributed ACID transaction.

## 16. Platform Administration

Platform administration is distinct from Academy administration.

Authorized platform operators must be able to manage organizational
provisioning, subscriptions, infrastructure health, database status,
background jobs, and operational incidents.

Infrastructure monitoring permission does not automatically grant
access to private Academy academic records.

Access to customer data must be separately authorized, purpose-limited,
and audited.

## 17. Updated Open Requirements

The following matters remain open for detailed specification:

1. Exact database hosting and allocation strategy.
2. Academy database provisioning and failure recovery workflow.
3. Database migration orchestration at scale.
4. Exact user-directory projection fields and privacy policy.
5. Event delivery, retry, and reconciliation policies.
6. Platform operator authorization and privileged-access workflows.
7. Retention and permanent-erasure policies.
8. Backup, recovery, and disaster-recovery objectives.
9. Cross-Academy reporting and collaboration architecture.
10. Dedicated infrastructure eligibility and migration procedures.
