# Tenancy Lifecycle and Domain Management

| Property | Value |
|---|---|
| Document ID | COH-DOM-TEN-002 |
| Status | Proposed |
| Version | 0.1 |
| Date | 2026-12-11 |
| Module | Tenancy |

## 1. Purpose

This document defines the lifecycle rules for Tenant, Academy, Branch,
AcademyDomain, and AcademyDatabaseRegistration.

It distinguishes organizational lifecycle from subscription availability,
domain verification, and infrastructure readiness.

These are separate dimensions and must not be represented by one
shared status.

## 2. Lifecycle Dimensions

Tenancy operates with four independent lifecycle dimensions:

| Dimension | Describes | Owner |
|---|---|---|
| Organizational lifecycle | Whether an organization is active, suspended, deactivated, or archived | Tenancy |
| Subscription availability | Whether the Tenant is entitled to normal service | Subscription and Billing |
| Domain lifecycle | Whether a domain is verified, assigned, active, reserved, or released | Tenancy |
| Database provisioning | Whether an Academy database is being provisioned, ready, or unavailable | Tenancy / Platform Infrastructure |

Effective operational availability is calculated from these dimensions.

A change in one dimension must not silently overwrite another dimension.

## 3. Organizational Lifecycle

Tenant, Academy, and Branch have independent stored lifecycle states.

The initial lifecycle vocabulary is:

- Provisioning
- Active
- Suspended
- Deactivated
- Archived

### 3.1 Provisioning

Provisioning means the organization has been registered but is not
yet ready for normal operation.

Examples:

- A newly created Academy whose database is still being provisioned.
- An organization undergoing required initialization.

Provisioning is not equivalent to Active.

### 3.2 Active

Active means the organization has completed its required setup and
has not been independently suspended, deactivated, or archived.

Active does not guarantee effective availability. Parent state,
subscription availability, and infrastructure readiness still apply.

### 3.3 Suspended

Suspended means normal operation is temporarily blocked by an
explicit administrative or operational decision.

Suspension must:

- Preserve organizational identity.
- Preserve relationships.
- Preserve operational data.
- Preserve the organization's own lifecycle state independently
  from its ancestors.
- Record the reason, actor, and time.
- Support an authorized reactivation workflow.

Suspension does not imply archival or permanent deletion.

### 3.4 Deactivated

Deactivated means the organization has been intentionally made
non-operational without being archived.

Deactivation is distinct from temporary suspension.

A deactivated organization requires an explicit authorized
reactivation process.

The exact commercial and administrative rules governing deactivation
remain subject to the relevant product policies.

### 3.5 Archived

Archived means the organization has been retired from normal use.

Archived organizations:

- Cannot perform normal operational activities.
- Retain stable identifiers and historical relationships.
- Retain audit history.
- Are not automatically reactivated when a parent is reactivated.
- Are not physically deleted by ordinary archival.

Permanent erasure is a separate restricted process governed by
retention and legal policies.

## 4. Organizational Lifecycle Transitions

The initial proposed transition rules are:

| Current state | Target state | Rule |
|---|---|---|
| Provisioning | Active | Required setup completed successfully |
| Provisioning | Suspended | Authorized intervention |
| Provisioning | Deactivated | Authorized intervention |
| Provisioning | Archived | Authorized retirement |
| Active | Suspended | Authorized suspension |
| Active | Deactivated | Authorized deactivation |
| Active | Archived | Authorized retirement |
| Suspended | Active | Authorized reactivation and required checks passed |
| Suspended | Deactivated | Authorized administrative decision |
| Suspended | Archived | Authorized retirement |
| Deactivated | Active | Explicit authorized reactivation |
| Deactivated | Archived | Authorized retirement |
| Archived | Any other state | Not allowed in the initial lifecycle |

The following transitions are not allowed:

- Archived → Active
- Archived → Suspended
- Archived → Deactivated
- Active → Provisioning
- Suspended → Provisioning
- Deactivated → Provisioning

A failed setup operation does not justify silently moving an existing
organization back to Provisioning. Recovery is handled by the
relevant provisioning workflow.

Any future archival restoration capability must be introduced as
an explicit policy and architectural decision.

## 5. Effective Operational Availability

Stored lifecycle status and effective operational availability
are different concepts.

An organization is effectively available only when all applicable
conditions are satisfied.

### 5.1 Tenant Availability

A Tenant is effectively available when:

- Its lifecycle status is Active.
- Its subscription is in an allowed service state.
- Required platform services are available.

Subscription entitlement is evaluated using authoritative information
from Subscription and Billing.

### 5.2 Academy Availability

An Academy is effectively available when:

- Its own lifecycle status is Active.
- Its Tenant is effectively available.
- Its database registration is Ready.
- Required Academy routing and infrastructure conditions are satisfied.

### 5.3 Branch Availability

A Branch is effectively available when:

- Its own lifecycle status is Active.
- Its Academy is effectively available.

### 5.4 Availability Invariants

1. Parent suspension blocks descendant operations.
2. Parent reactivation does not overwrite child lifecycle states.
3. A child with its own Suspended, Deactivated, or Archived status
   remains unavailable after parent reactivation.
4. A Ready database does not make a Suspended Academy available.
5. An Active Academy with a failed database registration is unavailable.
6. A valid domain does not make an unavailable Academy operational.
7. Subscription availability does not overwrite organizational status.

The availability evaluation must be centralized behind an explicit
Tenancy application contract rather than independently reimplemented
by every business module.

## 6. Tenant Lifecycle

Tenant creation establishes the customer's organizational identity.

A Tenant may exist without an Academy.

Tenant creation must not require Academy creation or database provisioning.

Tenant suspension blocks normal operations across its descendant
Academies and Branches.

The stored lifecycle statuses of those descendants remain unchanged.

Tenant reactivation restores only the Tenant's own lifecycle state.
Each descendant must independently satisfy its own lifecycle and
availability conditions.

Subscription expiration and Tenant suspension must remain distinct
concepts even when subscription policy causes the Tenant to become
unavailable.

## 7. Academy Lifecycle

Academy creation initiates an explicit provisioning workflow.

The Academy begins in Provisioning.

The workflow must establish:

- Required Academy organizational metadata.
- Operational database allocation.
- Database registration.
- Database initialization.
- Required initial schema state.
- Required Academy infrastructure checks.

The Academy may become Active only after required provisioning
steps complete successfully.

A failed provisioning attempt must be observable and recoverable.

The Academy must not be marked Active merely because its central
organizational record exists.

Academy suspension blocks its Branches operationally without
overwriting their individual statuses.

Academy reactivation does not automatically reactivate its Branches.

## 8. Branch Lifecycle

A Branch is created under an existing Academy.

A Branch must not become operational unless its Academy is effectively
available.

Branch suspension affects only that Branch and its own operations.

Branch suspension must not suspend its Academy or sibling Branches.

Branch reactivation requires the Academy to be effectively available
before normal Branch operations resume.

Branch organizational lifecycle does not own scheduling, attendance,
or academic records.

## 9. Domain Lifecycle

### 9.1 Domain States

An AcademyDomain has an independent lifecycle.

The initial conceptual states are:

- PendingVerification
- Verified
- Active
- Reserved
- Released
- Removed

Verification status and assignment status should be modeled
separately where necessary. A domain may be verified but not yet
active.

### 9.2 Domain Registration

Registering a domain creates a pending domain assignment.

Before activation:

- The hostname must be normalized.
- The hostname must pass uniqueness checks.
- The intended Academy must exist.
- The domain type and ownership requirements must be validated.
- Custom domains must complete ownership verification.

A domain cannot be actively assigned to multiple Academies.

### 9.3 Domain Verification

Custom domain verification proves control of the hostname.

Verification must:

- Use a defined challenge mechanism.
- Be repeatable.
- Have an expiration or revalidation policy.
- Record verification attempts and results.
- Avoid exposing verification secrets.
- Support revalidation when platform policy requires it.

Verification does not authenticate a user or authorize Academy access.

The exact verification mechanism is an implementation decision.

### 9.4 Domain Activation

A domain may become Active only after required verification and
assignment checks have passed.

Normal Academy routing must use only an eligible active domain
assignment.

A domain pointing to an unavailable Academy must not bypass
organizational availability checks.

### 9.5 Primary Domain

An Academy may have multiple active verified domains.

Exactly one active domain must be designated Primary once the
Academy's domain configuration is established.

Changing the Primary Domain must be an explicit authorized operation.

Changing the Primary Domain must not:

- Create a new Academy.
- Change AcademyId.
- Change Tenant ownership.
- Change the operational database.
- Change Academy users or credentials.
- Change academic records.

### 9.6 Domain Reservation

When the Tenant's paid-through subscription period ends, each
associated Academy domain enters the agreed six-month reservation
period.

During reservation:

- The domain cannot be assigned to another Academy.
- The previous Academy association remains historically traceable.
- The reservation start and end must be recorded.
- The domain must not be treated as an active routing assignment
  unless explicitly permitted by a separate recovery policy.

Temporary suspension before the paid-through expiration date does
not independently start the reservation countdown.

After the reservation period, the domain becomes eligible for release
and reassignment.

Reassignment requires fresh ownership verification where applicable.

Early cancellation behavior before the paid-through expiration date
remains an open policy question.

## 10. Academy Database Registration Lifecycle

### 10.1 States

The initial database registration lifecycle is:

- Pending
- Provisioning
- Ready
- Failed
- Maintenance
- Decommissioned

### 10.2 Provisioning

Provisioning allocates and initializes an operational database
for an Academy.

The workflow must be retryable and recoverable.

A retry must not accidentally create multiple active database
registrations for the same Academy.

The workflow must record enough information to identify:

- The Academy.
- The registration.
- The provisioning attempt.
- The current state.
- The failure reason where applicable.
- The schema version.
- The last successful readiness check.

### 10.3 Ready

Ready means the database has completed required initialization
and is eligible for normal Academy application operations.

Ready does not imply that the Academy itself is Active.

### 10.4 Failed

Failed means a provisioning or required infrastructure operation
did not complete successfully.

A Failed registration makes the Academy unavailable for normal
operations.

The failure must be visible to authorized platform operators.

Recovery must use an explicit retry or repair workflow.

### 10.5 Maintenance

Maintenance means the database is temporarily unavailable for
normal operations due to an authorized maintenance workflow.

Maintenance must not change the Academy's organizational lifecycle.

### 10.6 Decommissioned

Decommissioned means the registration is no longer eligible for
normal application routing.

Decommissioning must be an explicit controlled workflow.

It must account for backups, retention, restoration, and historical
registration records.

A decommissioned database must not be silently reassigned to another
Academy.

## 11. Cross-System Coordination

Organizational lifecycle, subscription state, domains, and database
provisioning may be owned by different modules or infrastructure
workflows.

Their coordination must not assume a distributed ACID transaction.

Use explicit application contracts and reliable integration where
necessary.

Long-running operations must support:

- Idempotency.
- Retry and backoff.
- Correlation identifiers.
- Observable state transitions.
- Failure reporting.
- Reconciliation.
- Authorized recovery.

A partial failure must not leave the system falsely reporting
an organization as operational.

## 12. Auditing

The platform must audit:

- Organizational creation.
- Organizational lifecycle transitions.
- Tenant and Academy ownership changes.
- Domain registration and verification.
- Domain activation and primary-domain changes.
- Domain reservation and release.
- Database provisioning and registration changes.
- Database maintenance and decommissioning.

Audit records should include:

- Affected entity identifier.
- Previous state.
- New state.
- Actor or initiating system.
- Reason where required.
- Timestamp.
- Correlation identifier.

Sensitive verification tokens, connection secrets, and credentials
must never be written to audit logs.

## 13. Open Decisions

The following decisions remain open:

1. Exact subscription states that permit Tenant operation.
2. Early cancellation behavior before paid-through expiration.
3. Whether suspension can be automatic or must always have an
   explicit administrative action.
4. Exact reactivation eligibility checks.
5. Whether archived organizations may ever be restored.
6. Domain verification mechanism and renewal interval.
7. Whether a reserved domain can be restored to its previous Academy.
8. Database maintenance availability and routing behavior.
9. Database replacement and migration between infrastructure providers.
10. Retention and permanent-erasure workflow.
11. Exact provisioning workflow and recovery limits.

## 14. Related Documentation

- Tenancy SRS.
- Tenancy Domain Model.
- SaaS Operating Model.
- ADR-0002: Academy-Isolated SaaS Architecture.
- Subscription and Billing requirements.
- IAM Module Boundaries.
