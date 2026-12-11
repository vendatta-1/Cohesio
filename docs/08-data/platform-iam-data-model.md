# Platform IAM — Data Model and Persistence Design

**Document ID:** COH-DATA-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio  
**Database Boundary:** Control Plane

---

## 1. Purpose

This document defines the logical persistence model for Platform IAM.

It describes:

- Persistence ownership.
- Authentication and authorization data separation.
- Core entities and relationships.
- Logical tables and attributes.
- Primary and foreign-key constraints.
- Scope representation.
- Lifecycle persistence.
- Indexing requirements.
- Audit and security-event persistence.
- Transaction boundaries.
- Concurrency and consistency requirements.
- Data retention considerations.

The model is a logical relational design. It does not prescribe every physical database column type or ORM mapping.

## 2. Database Ownership

Platform IAM data belongs to the Control Plane database.

Platform IAM must not persist its records in individual Academy databases.

The Control Plane database may contain multiple module-owned schemas or table groups, but module ownership must remain explicit.

Initial logical ownership:

| Data | Owner |
|---|---|
| Platform Operator credentials | ASP.NET Core Identity infrastructure |
| Platform Operator identity and lifecycle | Platform IAM |
| Platform roles | Platform IAM |
| Platform permissions | Platform IAM |
| Role-permission associations | Platform IAM |
| Role assignments | Platform IAM |
| Authorization delegations | Platform IAM |
| Customer-data access grants | Platform IAM |
| Emergency access authorizations | Platform IAM |
| Approval records | Owning workflow/module, with Platform IAM references where applicable |
| Platform security events | Platform Security/Audit ownership |
| Authentication sessions | Platform authentication infrastructure |
| Tenant identity | Tenancy |
| Academy identity | Tenancy |
| Subscription and payment records | Subscription and Billing |
| Academy users and credentials | Each Academy's own IAM |

Platform IAM must not create duplicate authoritative Tenant, Academy, Subscription, or Payment records.

## 3. Authentication and Authorization Separation

### 3.1 ASP.NET Core Identity

ASP.NET Core Identity owns authentication infrastructure.

Its persistence may include:

- Identity users.
- Password hashes.
- Security stamps.
- Password reset tokens.
- MFA configuration.
- Authentication recovery data.
- Authentication-related lockout state.
- Identity claims and login associations where used.

The exact Identity table structure depends on the chosen ASP.NET Core Identity configuration.

Typical tables may include:

- `AspNetUsers`
- `AspNetRoles` only if needed by the authentication infrastructure
- `AspNetUserClaims`
- `AspNetUserLogins`
- `AspNetUserTokens`
- `AspNetUserRoles` only if needed by the authentication infrastructure

Platform IAM authorization must not depend on ASP.NET Identity roles as its source of truth.

### 3.2 Platform Operator

`PlatformOperator` represents the business identity of a Cohesio operator.

It references the corresponding Identity user.

Logical relationship:

```text
AspNetUsers
    |
    | 1 : 1
    |
PlatformOperators
    |
    +---- PlatformRoleAssignments
    |
    +---- SecurityEvents
    |
    +---- CustomerDataAccessRequests
    |
    +---- EmergencyAccessAuthorizations
```

The Identity user ID is an external identity reference from the Platform IAM domain perspective.

Platform IAM must not copy authentication secrets into `PlatformOperator`.

### 3.3 Authentication Boundary

The following information must never be stored in Platform IAM business tables:

- Password hashes.
- Plaintext passwords.
- MFA shared secrets.
- Recovery codes.
- Refresh tokens.
- Authentication signing keys.
- Password reset tokens.

Authentication infrastructure owns these values.

## 4. Entity Relationship Overview

```mermaid
erDiagram
    PLATFORM_OPERATOR ||--o{ PLATFORM_ROLE_ASSIGNMENT : receives
    PLATFORM_ROLE ||--o{ PLATFORM_ROLE_ASSIGNMENT : assigned
    PLATFORM_ROLE ||--o{ PLATFORM_ROLE_PERMISSION : contains
    PLATFORM_PERMISSION ||--o{ PLATFORM_ROLE_PERMISSION : included
    PLATFORM_OPERATOR ||--o{ AUTHORIZATION_DELEGATION : delegates
    PLATFORM_OPERATOR ||--o{ AUTHORIZATION_DELEGATION : receives
    PLATFORM_OPERATOR ||--o{ CUSTOMER_DATA_ACCESS_REQUEST : requests
    CUSTOMER_DATA_ACCESS_REQUEST ||--o| CUSTOMER_DATA_ACCESS_GRANT : produces
    PLATFORM_OPERATOR ||--o{ CUSTOMER_DATA_ACCESS_GRANT : uses
    PLATFORM_OPERATOR ||--o{ EMERGENCY_ACCESS_AUTHORIZATION : requests
    PLATFORM_OPERATOR ||--o{ APPROVAL_RECORD : decides
    PLATFORM_OPERATOR ||--o{ SECURITY_EVENT : performs
    PLATFORM_ROLE_ASSIGNMENT ||--o{ APPROVAL_RECORD : references
```

This diagram presents the principal relationships. Scope references, audit relationships, and external module references are described separately.

## 5. Core Identity Tables

### 5.1 PlatformOperators

Represents Platform Operator business identity and lifecycle.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `IdentityUserId` | Reference to ASP.NET Identity user |
| `DisplayName` | Operator display name |
| `Status` | Operator lifecycle state |
| `ActivatedAt` | Activation timestamp |
| `SuspendedAt` | Suspension timestamp |
| `DeactivatedAt` | Deactivation timestamp |
| `CreatedAt` | Creation timestamp |
| `UpdatedAt` | Last update timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

Constraints:

- `IdentityUserId` must be unique.
- An operator must reference an existing Identity user.
- Operator lifecycle must follow the approved state transitions.
- Deactivation must not physically delete historical authorization records.

The initial lifecycle is:

- PendingActivation
- Active
- Suspended
- Deactivated

### 5.2 Operator Invitation Data

Operator invitations may be represented as a separate entity or as a dedicated invitation workflow.

Recommended logical table: `PlatformOperatorInvitations`.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `Email` | Invitation destination |
| `DisplayName` | Intended display name |
| `TokenHash` | Securely stored invitation token hash |
| `Status` | Invitation lifecycle |
| `InvitedByOperatorId` | Inviting operator |
| `ExpiresAt` | Expiration timestamp |
| `AcceptedAt` | Acceptance timestamp |
| `CreatedAt` | Creation timestamp |

Invitation tokens must not be stored in plaintext.

An invitation does not itself grant a Platform role.

The operator must complete the required authentication and activation workflow before receiving privileged access.

## 6. Role and Permission Tables

### 6.1 PlatformRoles

Represents a platform authorization role.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `Code` | Stable role code |
| `Name` | Display name |
| `Description` | Role description |
| `IsSystemDefined` | Indicates a predefined platform role |
| `Status` | Active or Inactive |
| `Version` | Role composition version |
| `CreatedAt` | Creation timestamp |
| `UpdatedAt` | Last update timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

Constraints:

- `Code` must be unique.
- System-defined roles cannot be physically deleted.
- Role deactivation must preserve assignment history.
- Changes to role composition must be auditable.

### 6.2 PlatformPermissions

Represents a stable authorization capability.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `Code` | Stable permission code |
| `Name` | Display name |
| `Description` | Capability description |
| `Resource` | Permission resource category |
| `RiskLevel` | Permission risk classification |
| `Status` | Active or Deprecated |
| `CreatedAt` | Creation timestamp |

Examples:

- `platform.operators.view`
- `platform.operators.suspend`
- `platform.roles.assign`
- `platform.customer-data-access.approve`

Permission codes are stable identifiers.

Permission definitions are controlled by application governance. Runtime role administrators cannot invent arbitrary permission codes.

### 6.3 PlatformRolePermissions

Join table between roles and permissions.

| Column | Purpose |
|---|---|
| `RoleId` | Platform role reference |
| `PermissionId` | Platform permission reference |
| `AssignedAt` | Association timestamp |
| `AssignedByOperatorId` | Actor responsible for the change |

Primary key:

`(RoleId, PermissionId)`

Constraints:

- Duplicate role-permission associations are prohibited.
- Only eligible permissions may be associated with a role.
- System-defined role changes require privileged governance.
- Every composition change must be auditable.

## 7. Scope Representation

### 7.1 Scope Types

The initial Platform IAM scope types are:

- Platform
- Tenant
- Academy
- Resource

Branch scope is not part of the initial Platform IAM catalog.

### 7.2 Scope Columns

Authorization records may use a consistent logical representation:

| Column | Purpose |
|---|---|
| `ScopeType` | Scope category |
| `ScopeId` | Target identifier where applicable |

Rules:

- Platform scope has no target identifier.
- Tenant scope requires a Tenant identifier.
- Academy scope requires an Academy identifier.
- Resource scope requires a resource identifier and resource type.

### 7.3 Referential Integrity

Tenant and Academy are owned by Tenancy.

Platform IAM must not create cross-module foreign keys that couple its database schema to Tenancy's internal tables.

Instead:

1. Platform IAM stores the authoritative external identifier.
2. Application services resolve the target through Tenancy contracts.
3. Scope ownership is validated before an assignment or grant is accepted.
4. Scope ownership is checked again when authorization requires it.

Resource scopes must be validated through the module that owns the target resource.

### 7.4 Scope Consistency

An Academy must belong to the specified Tenant when both are supplied.

Platform IAM must not assume that a client-provided Tenant and Academy pair is valid.

The authoritative relationship must be resolved through Tenancy.

## 8. Role Assignment Tables

### 8.1 PlatformRoleAssignments

Represents an operator's assignment to a role within a specific scope.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `OperatorId` | Assigned operator |
| `RoleId` | Assigned role |
| `ScopeType` | Assignment scope category |
| `ScopeId` | Assignment target |
| `Status` | Assignment lifecycle |
| `AssignedByOperatorId` | Assigning operator |
| `EffectiveFrom` | Start timestamp |
| `EffectiveUntil` | Optional end timestamp |
| `CreatedAt` | Creation timestamp |
| `UpdatedAt` | Last update timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

Lifecycle:

- Pending
- Active
- Suspended
- Revoked
- Expired

Constraints:

- Operator and Role references must exist.
- Scope compatibility must be validated.
- `EffectiveUntil` must be later than `EffectiveFrom` when supplied.
- Revoked assignments cannot become active through ordinary updates.
- Historical assignments must be preserved.
- Multiple assignments may coexist for one operator.

An assignment is effective only when its lifecycle and effective period permit it.

### 8.2 Assignment Approval

High-risk role assignments may require approval.

A role assignment request may be persisted separately using `PlatformRoleAssignmentRequests`.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `OperatorId` | Intended recipient |
| `RoleId` | Requested role |
| `ScopeType` | Requested scope type |
| `ScopeId` | Requested scope target |
| `RequestedByOperatorId` | Requesting operator |
| `Status` | Request lifecycle |
| `Reason` | Business justification |
| `RequestedAt` | Request timestamp |
| `ApprovedAt` | Approval timestamp |
| `RejectedAt` | Rejection timestamp |
| `CreatedAssignmentId` | Resulting assignment, if created |

Approval must be independent from the request when separation of duties is required.

## 9. Authorization Delegation Tables

### 9.1 AuthorizationDelegations

Represents temporary or restricted authority delegated to another operator.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `DelegatorOperatorId` | Operator granting authority |
| `DelegateOperatorId` | Operator receiving authority |
| `ScopeType` | Delegation scope type |
| `ScopeId` | Delegation scope target |
| `Status` | Delegation lifecycle |
| `EffectiveFrom` | Start timestamp |
| `EffectiveUntil` | Expiration timestamp |
| `Reason` | Delegation justification |
| `CreatedAt` | Creation timestamp |
| `RevokedAt` | Revocation timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

### 9.2 AuthorizationDelegationPermissions

Join table defining delegated permission boundaries.

| Column | Purpose |
|---|---|
| `DelegationId` | Delegation reference |
| `PermissionId` | Delegated permission |
| `CreatedAt` | Association timestamp |

Primary key:

`(DelegationId, PermissionId)`

Delegation invariants:

- Delegation cannot exceed the delegator's authority.
- Delegation cannot exceed the delegator's permitted delegation boundary.
- Delegation cannot grant Platform Owner authority through ordinary delegation.
- Expired or revoked delegations cannot authorize operations.
- Delegation changes must be audited.

## 10. Customer-Data Access Tables

### 10.1 CustomerDataAccessRequests

Represents a request for controlled access to customer-owned information.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `RequesterOperatorId` | Requesting operator |
| `TenantId` | Target Tenant identifier |
| `AcademyId` | Optional target Academy identifier |
| `Purpose` | Business purpose |
| `Justification` | Detailed reason |
| `Status` | Request lifecycle |
| `RequestedAt` | Request timestamp |
| `RequestedUntil` | Requested expiration |
| `ApprovedAt` | Approval timestamp |
| `RejectedAt` | Rejection timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

Lifecycle:

- Requested
- PendingApproval
- Approved
- Rejected
- Expired
- Revoked

A request does not authorize customer-data access.

### 10.2 CustomerDataAccessBoundaries

Represents the allowed data boundary for an access request or grant.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `AccessRequestId` | Request reference |
| `ResourceType` | Permitted resource category |
| `ResourceId` | Optional specific resource |
| `CreatedAt` | Creation timestamp |

Multiple boundaries may be attached to one request.

The boundary must be restrictive and validated by the owning Academy service.

### 10.3 CustomerDataAccessOperations

Defines permitted operations for a request or grant.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `AccessRequestId` | Request reference |
| `Operation` | Read or another explicitly approved operation |
| `CreatedAt` | Creation timestamp |

The initial implementation should prefer read-only access.

Write operations require a separate risk and approval policy.

### 10.4 CustomerDataAccessGrants

Represents the actual approved authorization to access customer data.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `AccessRequestId` | Originating request |
| `ApprovedByOperatorId` | Approving operator |
| `Status` | Grant lifecycle |
| `EffectiveFrom` | Start timestamp |
| `EffectiveUntil` | Expiration timestamp |
| `RevokedByOperatorId` | Optional revoking operator |
| `RevokedAt` | Revocation timestamp |
| `RevocationReason` | Revocation reason |
| `CreatedAt` | Creation timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

Constraints:

- A grant must reference an approved request.
- The grant cannot expand the approved data boundary.
- The grant cannot expand the approved operation set.
- The requester cannot approve their own ordinary access request.
- The grant must expire automatically.
- Revocation must prevent subsequent access.
- Historical grant records must be preserved.

### 10.5 CustomerDataAccessUsage

Records usage of approved access grants.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `GrantId` | Grant reference |
| `OperatorId` | Acting operator |
| `TenantId` | Target Tenant |
| `AcademyId` | Target Academy |
| `Operation` | Executed operation |
| `ResourceType` | Accessed resource type |
| `ResourceId` | Optional resource identifier |
| `OccurredAt` | Usage timestamp |
| `CorrelationId` | Request correlation identifier |
| `Outcome` | Success or failure |

Usage records must not unnecessarily duplicate customer data.

## 11. Emergency Access Tables

### 11.1 EmergencyAccessRequests

Represents an exceptional request for emergency access.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `RequesterOperatorId` | Requesting operator |
| `TenantId` | Target Tenant |
| `AcademyId` | Optional target Academy |
| `IncidentReference` | Incident identifier |
| `Reason` | Emergency justification |
| `Status` | Request lifecycle |
| `RequestedDurationMinutes` | Requested duration |
| `RequestedAt` | Request timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

### 11.2 EmergencyAccessAuthorizations

Represents an approved emergency authorization.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `RequestId` | Originating emergency request |
| `ApprovedByOperatorId` | Approving operator, when required |
| `Status` | Authorization lifecycle |
| `EffectiveFrom` | Start timestamp |
| `EffectiveUntil` | Mandatory expiration |
| `ActivatedAt` | Activation timestamp |
| `RevokedAt` | Revocation timestamp |
| `ReviewedAt` | Post-event review timestamp |
| `ReviewOutcome` | Review result |
| `CreatedAt` | Creation timestamp |
| `ConcurrencyVersion` | Optimistic concurrency token |

### 11.3 EmergencyAccessBoundaries

Defines the target resources and operations permitted by the emergency authorization.

The same restrictive boundary principles used by customer-data access grants apply.

Emergency access must not become a permanent role assignment.

## 12. Approval Records

### 12.1 ApprovalRecords

Represents an approval or rejection decision for a workflow that requires independent authorization.

| Column | Purpose |
|---|---|
| `Id` | Primary identifier |
| `WorkflowType` | Type of workflow |
| `WorkflowResourceId` | Target request identifier |
| `RequestedByOperatorId` | Requesting operator |
| `DecidedByOperatorId` | Decision-making operator |
| `Decision` | Approved or Rejected |
| `DecisionReason` | Decision justification |
| `DecidedAt` | Decision timestamp |
| `CreatedAt` | Creation timestamp |

The workflow owner remains responsible for validating approval rules.

Approval records are immutable decision history. Corrections must be represented by additional events or records rather than rewriting historical decisions.

The requester and decision-maker must be different when separation of duties applies.

## 13. Security Event and Audit Tables

### 13.1 SecurityEvents

Represents security-relevant events involving Platform IAM.

| Column | Purpose |
|---|---|
| `Id` | Event identifier |
| `EventType` | Security event type |
| `ActorOperatorId` | Acting operator, when applicable |
| `TargetType` | Target resource category |
| `TargetId` | Target resource identifier |
| `ScopeType` | Event scope type |
| `ScopeId` | Event scope identifier |
| `Outcome` | Success, failure, or blocked |
| `ReasonCode` | Structured reason |
| `OccurredAt` | Event timestamp |
| `CorrelationId` | Correlation identifier |
| `SourceService` | Originating service |
| `Metadata` | Minimized structured event metadata |

Examples:

- AuthenticationSucceeded.
- AuthenticationFailed.
- MfaRecoveryRequested.
- OperatorSuspended.
- RoleAssignmentCreated.
- RoleAssignmentRevoked.
- CustomerDataAccessApproved.
- CustomerDataAccessUsed.
- EmergencyAccessActivated.
- AuthorizationDenied.

Security events must not contain authentication secrets or unnecessary customer content.

### 13.2 Audit Records

Security events and business audit records may use shared infrastructure, but their ownership and retention requirements must remain explicit.

The initial implementation should avoid creating multiple competing audit sources for the same operation.

Audit records must be protected against unauthorized modification and deletion.

## 14. Session Persistence

Session persistence belongs to the authentication infrastructure.

If server-managed sessions are used, the logical session registry should support:

| Attribute | Purpose |
|---|---|
| `SessionId` | Session identifier |
| `IdentityUserId` | Authenticated Identity user |
| `CreatedAt` | Creation timestamp |
| `LastActivityAt` | Last observed activity |
| `ExpiresAt` | Expiration timestamp |
| `RevokedAt` | Revocation timestamp |
| `AuthenticationAssurance` | Authentication assurance level |
| `AuthenticationMethod` | Authentication method |
| `ClientMetadata` | Minimized client information |

The session registry must not duplicate passwords, MFA secrets, or authentication tokens.

Session revocation must be enforceable by the authentication layer.

## 15. Transaction and Consistency Boundaries

### 15.1 Local Transactions

Operations within Platform IAM should use local database transactions.

Examples:

- Creating a role assignment and its required approval reference.
- Activating a customer-data access grant.
- Revoking a delegation.
- Changing role-permission composition.

### 15.2 Cross-Module Operations

Platform IAM must not assume distributed ACID transactions with:

- Tenancy.
- Subscription and Billing.
- Provisioning.
- Academy Data Plane services.

Cross-module operations use explicit contracts and reliable asynchronous messaging where appropriate.

### 15.3 Outbox

The Platform IAM module should use an Outbox pattern for integration events that must be published reliably.

Examples:

- PlatformOperatorActivated.
- PlatformOperatorSuspended.
- PlatformRoleAssignmentCreated.
- PlatformRoleAssignmentRevoked.
- CustomerDataAccessGrantActivated.
- CustomerDataAccessGrantRevoked.
- EmergencyAccessActivated.
- EmergencyAccessRevoked.

Outbox records must be committed in the same local transaction as the corresponding business state change.

### 15.4 Idempotency

Message consumers must be idempotent.

Repeated delivery must not duplicate business transitions or grant additional authority.

### 15.5 Reconciliation

Where integration projections are used, reconciliation must detect and repair missed or inconsistent events without bypassing domain invariants.

## 16. Indexing Strategy

Initial recommended indexes:

| Table | Index | Purpose |
|---|---|---|
| PlatformOperators | Unique `IdentityUserId` | Identity lookup |
| PlatformOperators | `Status` | Lifecycle queries |
| PlatformOperatorInvitations | Unique active invitation token hash | Invitation validation |
| PlatformRoles | Unique `Code` | Role lookup |
| PlatformPermissions | Unique `Code` | Permission lookup |
| PlatformRolePermissions | `(RoleId, PermissionId)` | Role composition |
| PlatformRoleAssignments | `(OperatorId, Status)` | Effective assignment lookup |
| PlatformRoleAssignments | `(RoleId, ScopeType, ScopeId)` | Scoped role queries |
| AuthorizationDelegations | `(DelegateOperatorId, Status)` | Delegated authority lookup |
| AuthorizationDelegations | `(DelegatorOperatorId, Status)` | Delegation administration |
| CustomerDataAccessRequests | `(TenantId, AcademyId, Status)` | Customer access workflows |
| CustomerDataAccessRequests | `(RequesterOperatorId, Status)` | Requester history |
| CustomerDataAccessGrants | `(Status, EffectiveUntil)` | Active and expiring grants |
| CustomerDataAccessUsage | `(GrantId, OccurredAt)` | Grant usage history |
| EmergencyAccessAuthorizations | `(Status, EffectiveUntil)` | Active emergency authorization |
| ApprovalRecords | `(WorkflowType, WorkflowResourceId)` | Approval lookup |
| SecurityEvents | `(OccurredAt)` | Time-based investigation |
| SecurityEvents | `(ActorOperatorId, OccurredAt)` | Actor investigation |
| SecurityEvents | `(CorrelationId)` | Distributed tracing |

Indexes must be validated against actual query patterns and database execution plans.

## 17. Uniqueness and Integrity Rules

The database and application layers must enforce the following:

1. Identity user association is unique per Platform Operator.
2. Role codes are unique.
3. Permission codes are unique.
4. Role-permission associations are unique.
5. Assignment references must resolve to valid operators and roles.
6. Scope identifiers must be validated against their authoritative owner.
7. Assignment effective periods must be valid.
8. Delegation effective periods must be valid.
9. Customer-data grants must reference approved requests.
10. Emergency authorizations must reference valid emergency requests.
11. Approval decisions must reference valid workflow resources.
12. Historical security and audit records must not be physically deleted through ordinary operations.
13. Concurrency tokens must prevent conflicting lifecycle transitions.

Application-level validation remains necessary for invariants involving external module ownership and authorization policy.

## 18. Deletion and Retention

Platform IAM must prefer lifecycle transitions over physical deletion.

Examples:

- Operator deactivation instead of deleting operator history.
- Role deactivation instead of deleting roles.
- Assignment revocation instead of deleting assignments.
- Grant revocation instead of deleting grants.
- Delegation revocation instead of deleting delegations.

Authentication infrastructure may have separate retention and account-erasure requirements.

Historical records must retain the minimum information necessary for security, legal, and operational obligations.

Exact retention and privacy-erasure rules remain open until the platform-wide data retention policy is defined.

## 19. Data Classification

| Data category | Classification | Protection |
|---|---|---|
| Operator display information | Internal | Authorized access |
| Operator email | Confidential | Restricted access |
| Identity credentials | Highly sensitive | ASP.NET Identity security controls |
| MFA and recovery material | Highly sensitive | Protected authentication storage |
| Role and permission definitions | Internal | Privileged modification |
| Role assignments | Confidential | Scoped access and audit |
| Delegation records | Confidential | Scoped access and audit |
| Customer-data access grants | Highly sensitive | Restricted access and detailed audit |
| Emergency access records | Highly sensitive | Restricted access and detailed audit |
| Security events | Highly sensitive | Restricted access and integrity protection |
| Audit records | Highly sensitive | Integrity protection and controlled retention |

## 20. Initial Implementation Order

Recommended persistence implementation order:

1. Platform Identity integration.
2. PlatformOperators.
3. PlatformRoles.
4. PlatformPermissions.
5. PlatformRolePermissions.
6. PlatformRoleAssignments.
7. AuthorizationDelegations.
8. ApprovalRecords.
9. SecurityEvents and audit integration.
10. Session registry integration.
11. CustomerDataAccessRequests and boundaries.
12. CustomerDataAccessGrants and usage records.
13. EmergencyAccessRequests and authorizations.
14. Outbox and integration event persistence.

This order establishes basic authentication and authorization before introducing customer-data and emergency-access workflows.

## 21. Open Data Decisions

1. Final Control Plane database provider and physical schema strategy.
2. Whether ASP.NET Identity tables share a database schema with Platform IAM or use a dedicated schema.
3. Whether the session registry is relational or uses a distributed session store.
4. Whether security events and business audit events share storage infrastructure.
5. Exact audit retention and archival policy.
6. Whether permission catalog definitions are seeded from code or managed through controlled database migrations.
7. Whether custom roles are enabled in the initial release.
8. Exact JSON or relational representation of resource boundaries.
9. Whether customer-data access usage requires a dedicated high-volume event store.
10. Whether emergency-access records require an immutable external audit destination.
11. Exact privacy-erasure behavior for deactivated Platform Operators.
12. Whether approval records are a shared platform component or initially module-owned.

These decisions must be finalized before physical schema implementation.

## 22. Related Documents

- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/07-api/platform-iam-api-contract.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
- `docs/04-architecture-decisions/ADR-0018-explicit-customer-data-access.md`

## 23. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM logical data model |
