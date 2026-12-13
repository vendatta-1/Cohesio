# Academy IAM — Data Model and Persistence Design

**Document ID:** COH-DATA-ACADEMY-IAM
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the logical persistence model for Academy IAM.

It establishes:

- Academy-local identity persistence.
- ASP.NET Core Identity integration.
- Account and membership ownership.
- Role and permission persistence.
- Scoped role assignments.
- Authorization delegation.
- Invitation lifecycle.
- Security policy.
- Session metadata.
- Audit and outbox persistence.
- Referential integrity and database constraints.
- Indexing and data isolation.

The model is designed for an independent database per Academy.

## 2. Persistence Principles

1. Each Academy has its own IAM persistence boundary.
2. Academy IAM data MUST NOT be shared between Academy databases.
3. ASP.NET Core Identity owns authentication credentials and Identity security state.
4. Academy IAM domain entities own Academy authorization and administrative business rules.
5. One authoritative source MUST exist for every persisted fact.
6. Identity tables MUST NOT be duplicated by parallel domain account tables containing the same authoritative security state.
7. People owns Person and profile persistence.
8. Academy IAM owns account and authorization persistence.
9. Cross-module references MUST use identifiers and integration contracts.
10. All privileged changes MUST be auditable.
11. Authorization MUST fail closed when required data is missing or inconsistent.

## 3. Database Boundary

The Academy database contains:

- Academy Identity tables.
- Academy IAM authorization tables.
- Academy invitation records.
- Academy security policy.
- Session metadata where required.
- IAM audit records or references to the platform audit persistence strategy.
- IAM outbox and inbox records.

It does not contain:

- Platform IAM accounts.
- Tenant Administration IAM accounts.
- Other Academies' accounts.
- People-owned Person and profile tables.
- Tenant subscription and billing records.
- Control Plane AcademyUserDirectory as an authoritative account store.

## 4. ASP.NET Core Identity Integration

### 4.1 Identity User

Use a custom Academy Identity user based on ASP.NET Core Identity.

Conceptual type:

`AcademyIdentityUser : IdentityUser<Guid>`

Identity owns:

- User ID.
- Normalized username.
- Normalized email.
- Password hash.
- Email confirmation state.
- Phone confirmation state.
- Security stamp.
- Concurrency stamp.
- Lockout state.
- Two-factor configuration.
- Access-failure count.
- Identity-specific authentication state.

The Identity user is the authoritative Academy authentication account.

### 4.2 Identity Role Tables

ASP.NET Core Identity role tables MAY be used for framework integration where required.

However, Identity roles MUST NOT become a second independent authorization model.

The Academy IAM domain role and permission model remains authoritative for:

- Scoped role assignments.
- Role delegation.
- Permission catalog.
- Assignment lifecycle.
- Effective authorization.
- Audit history.

If Identity role tables are retained, they MUST be treated as a technical compatibility mechanism, not as the source of authorization truth.

### 4.3 Identity Role Assignment

Do not use `IdentityUserRole<Guid>` as the authoritative store for scoped role assignments.

It does not represent the required Academy, Branch, and Resource scope semantics.

Academy IAM role assignment records are authoritative.

### 4.4 Authentication State

Identity lockout is not equivalent to administrative suspension.

The account lifecycle and Identity lockout state MUST remain distinct.

Administrative account suspension is owned by Academy IAM.

Authentication MUST check both Identity security state and Academy IAM account state.

## 5. Entity Relationship Overview

The primary relationships are:

```text
AcademyIdentityUser
    |
    +---- AcademyMembership
    |          |
    |          +---- AcademyRoleAssignment
    |          |          |
    |          |          +---- AcademyRole
    |          |
    |          +---- AcademyAuthorizationDelegation
    |
    +---- AcademyInvitation (accepted account reference)
    |
    +---- AcademyAuthenticationSession

AcademyRole
    |
    +---- AcademyRolePermission
                 |
                 +---- AcademyPermission

AcademyInvitation
    |
    +---- AcademyInvitationRole

AcademyAuthorizationDelegation
    |
    +---- AcademyDelegationRole

AcademySecurityPolicy

AcademyIamAuditRecord

AcademyIamOutboxMessage
AcademyIamInboxMessage
```

People integration is represented by an external identifier:

```text
AcademyIdentityUser.Id
    |
    +---- People.PersonAccountLink.AcademyUserId
```

The actual PersonAccountLink is stored and managed by People.

## 6. Account Persistence

### 6.1 AcademyIdentityUser

The ASP.NET Core Identity user is the authoritative account record.

Primary key:

`Id`

Required fields include:

- Id
- UserName
- NormalizedUserName
- Email
- NormalizedEmail
- EmailConfirmed
- PasswordHash
- SecurityStamp
- ConcurrencyStamp
- PhoneNumber
- PhoneNumberConfirmed
- TwoFactorEnabled
- LockoutEnd
- LockoutEnabled
- AccessFailedCount

Additional custom fields SHOULD be limited to stable authentication-related requirements.

Do not add Person profile fields, enrollment information, or instructor experience data to the Identity user.

### 6.2 Account Lifecycle

Academy IAM MUST persist administrative account lifecycle state.

Recommended entity:

`AcademyAccountState`

Fields:

| Field | Description |
|---|---|
| AccountId | Primary key and reference to Identity user |
| Status | PendingActivation, Active, Suspended, Deactivated |
| StatusReasonCode | Optional controlled reason |
| StatusReason | Optional administrative explanation |
| ActivatedAt | Activation timestamp |
| SuspendedAt | Suspension timestamp |
| DeactivatedAt | Deactivation timestamp |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| Version | Optimistic concurrency version |

`Locked` is not an account lifecycle status. It is derived from Identity lockout state.

Account suspension MUST NOT overwrite Identity lockout fields.

## 7. Membership Persistence

### 7.1 AcademyMembership

Represents an account's participation in the Academy.

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| AccountId | Identity user reference |
| Status | Pending, Active, Suspended, Revoked |
| JoinedAt | Activation time |
| SuspendedAt | Optional suspension time |
| RevokedAt | Optional revocation time |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| Version | Concurrency version |

An account MUST NOT have multiple ordinary active memberships in the same Academy.

The initial implementation uses one membership per Academy account.

### 7.2 Membership Constraints

- AccountId MUST reference AcademyIdentityUser.Id.
- AccountId MUST be unique in AcademyMembership.
- Membership revocation MUST NOT delete the account.
- Membership revocation MUST NOT delete People records.
- Suspended or revoked memberships MUST NOT authorize protected Academy operations.

## 8. Role Persistence

### 8.1 AcademyRole

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| Code | Stable role identifier |
| Name | Display name |
| Description | Optional description |
| RoleType | System or Custom |
| Status | Active or Inactive |
| IsProtected | Prevents ordinary modification |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| Version | Concurrency version |

Role codes MUST be unique.

System roles are seeded and governed by controlled migrations.

### 8.2 AcademyPermission

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| Code | Stable permission identifier |
| Name | Display name |
| Description | Optional description |
| OwnerModule | Owning business module |
| Category | Permission category |
| SupportedScopes | Supported scope categories |
| IsActive | Catalog availability |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |

Permission codes MUST be globally unique within the Academy permission catalog.

Examples:

- `iam.accounts.read`
- `iam.invitations.create`
- `iam.roles.assign`
- `catalog.courses.read`
- `assessments.grades.update`

Permissions are seeded and versioned through controlled catalog changes.

### 8.3 AcademyRolePermission

Fields:

| Field | Description |
|---|---|
| RoleId | AcademyRole reference |
| PermissionId | AcademyPermission reference |
| CreatedAt | Creation timestamp |

Composite primary key:

`(RoleId, PermissionId)`

A role cannot contain the same permission more than once.

Inactive permissions MUST NOT grant access.

## 9. Role Assignment Persistence

### 9.1 AcademyRoleAssignment

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| AccountId | Assigned account |
| MembershipId | Membership receiving the assignment |
| RoleId | Assigned role |
| ScopeType | Academy, Branch, Resource |
| ScopeId | Scope identifier |
| Status | Pending, Active, Suspended, Revoked, Expired |
| AssignedByAccountId | Assigning account |
| DelegationId | Authorizing delegation, when applicable |
| EffectiveFrom | Start timestamp |
| ExpiresAt | Optional expiration timestamp |
| RevokedAt | Optional revocation timestamp |
| RevokedByAccountId | Optional revoking account |
| Reason | Administrative reason |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| Version | Concurrency version |

### 9.2 Scope Representation

`ScopeType` defines the scope category.

`ScopeId` identifies the target.

Rules:

- Academy scope references the current Academy.
- Branch scope references a Branch belonging to the current Academy.
- Resource scope references a resource validated by its owning module.

The application layer MUST validate scope ownership before persistence.

A database foreign key cannot necessarily validate a resource owned by another module.

### 9.3 Assignment Constraints

- AccountId MUST reference an existing Academy account.
- MembershipId MUST reference the account's membership.
- RoleId MUST reference an active role at assignment time.
- AssignedByAccountId MUST identify an authorized actor or an explicitly modeled system actor.
- DelegationId MUST reference a valid delegation when delegation is required.
- Revoked assignments MUST NOT be reactivated.
- Assignment history MUST be preserved.

The system MUST prevent duplicate active assignments for the same account, role, scope type, and scope identifier.

A suitable filtered unique index SHOULD be used where supported by the selected database provider.

## 10. Delegation Persistence

### 10.1 AcademyAuthorizationDelegation

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| DelegatorAccountId | Granting account |
| DelegateAccountId | Receiving account |
| ScopeType | Academy, Branch, Resource |
| ScopeId | Delegated scope |
| Status | Pending, Active, Suspended, Revoked, Expired |
| EffectiveFrom | Start timestamp |
| ExpiresAt | Optional expiration |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| Version | Concurrency version |

### 10.2 AcademyDelegationRole

Fields:

| Field | Description |
|---|---|
| DelegationId | Delegation reference |
| RoleId | Role that may be assigned |

Composite primary key:

`(DelegationId, RoleId)`

### 10.3 Delegation Rules

- Delegation cannot exceed the delegator's own authority.
- Delegation scope cannot exceed the delegator's effective scope.
- Delegation expiration MUST be enforced during authorization.
- Revoked delegations MUST remain historical records.
- Role assignments created through delegation MUST retain the delegation reference.

## 11. Invitation Persistence

### 11.1 AcademyInvitation

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| Email | Target contact email |
| NormalizedEmail | Normalized lookup value |
| InvitationType | Instructor, Administrator, Other permitted type |
| Status | Pending, Sent, Accepted, Expired, Revoked, DeliveryFailed |
| TokenHash | Hash of the invitation token |
| CreatedByAccountId | Inviting account |
| ExpiresAt | Expiration timestamp |
| AcceptedAt | Acceptance timestamp |
| AcceptedByAccountId | Account that accepted |
| RevokedAt | Revocation timestamp |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| Version | Concurrency version |

The token MUST be stored as a secure hash, not plaintext.

### 11.2 AcademyInvitationRole

Fields:

| Field | Description |
|---|---|
| InvitationId | Invitation reference |
| RoleId | Requested role |
| ScopeType | Requested scope type |
| ScopeId | Requested scope identifier |

Composite key:

`(InvitationId, RoleId, ScopeType, ScopeId)`

### 11.3 Invitation Rules

- Invitation email is not proof of account ownership.
- Invitation acceptance requires secure token validation and ownership verification.
- Existing accounts MUST retain their existing credentials.
- Invitation acceptance MUST revalidate inviter authority and role eligibility.
- Expired or revoked invitations cannot be accepted.
- Invitation tokens MUST be single-use.
- Invitation resending MUST follow the invitation lifecycle and token-rotation policy.

## 12. Security Policy Persistence

### 12.1 AcademySecurityPolicy

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| VersionNumber | Policy version |
| Status | Active, Superseded |
| PasswordPolicy | Password policy configuration |
| LockoutPolicy | Lockout configuration |
| MfaPolicy | MFA requirements |
| SessionPolicy | Session configuration |
| RegistrationPolicy | Student registration configuration |
| InvitationPolicy | Invitation configuration |
| EffectiveFrom | Policy activation timestamp |
| CreatedByAccountId | Author |
| CreatedAt | Creation timestamp |

Only one policy version may be active at a time.

Policy updates SHOULD create a new version instead of silently rewriting historical configuration.

The implementation MUST validate policy values against platform security minimums.

## 13. Session Persistence

### 13.1 AcademyAuthenticationSession

Use only when the selected authentication architecture requires explicit session tracking.

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| AccountId | Academy account |
| RefreshTokenFamilyId | Token family reference |
| TokenHash | Hash of refresh token or session secret where applicable |
| CreatedAt | Creation timestamp |
| LastUsedAt | Last use timestamp |
| ExpiresAt | Expiration timestamp |
| RevokedAt | Optional revocation timestamp |
| RevocationReason | Optional reason |
| ClientMetadata | Minimized device/client metadata |
| Version | Concurrency version |

Never store raw refresh tokens.

Session metadata MUST NOT become a parallel credential store.

If framework-supported persistent token/session storage is selected, it MUST have one authoritative implementation.

## 14. Account and People Integration

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- PersonAccountLink.

Academy IAM owns:

- AcademyIdentityUser.
- AcademyAccountState.
- AcademyMembership.
- Role assignments.

The People association references the Academy account using:

`AcademyUserId`

The association is not a foreign key into a People table owned by Academy IAM.

Cross-module writes MUST use application contracts or durable integration mechanisms.

Account deletion MUST NOT cascade into People-owned records.

## 15. Audit Persistence

### 15.1 AcademyIamAuditRecord

Fields:

| Field | Description |
|---|---|
| Id | Primary key |
| ActorAccountId | Optional account actor |
| ActorType | Account, System, Bootstrap |
| Action | Stable action code |
| TargetType | Target entity type |
| TargetId | Target identifier |
| Outcome | Success or Failure |
| ReasonCode | Optional controlled reason |
| CorrelationId | Request or workflow correlation |
| OccurredAt | UTC timestamp |
| Metadata | Minimized structured metadata |

Audit records MUST be append-only through ordinary application operations.

Sensitive values MUST NOT be stored in audit metadata.

Audit retention is governed by the platform retention policy.

## 16. Outbox and Inbox Persistence

### 16.1 AcademyIamOutboxMessage

Fields:

- Id
- MessageType
- Payload
- OccurredAt
- CreatedAt
- PublishedAt
- RetryCount
- NextAttemptAt
- Status
- CorrelationId
- ErrorCode

### 16.2 AcademyIamInboxMessage

Fields:

- Id
- ConsumerName
- MessageId
- ReceivedAt
- ProcessedAt
- Status
- ErrorCode
- CorrelationId

A unique constraint MUST prevent processing the same message more than once per consumer.

Outbox publication and local domain changes MUST be committed atomically within the Academy database.

Consumers MUST be idempotent.

## 17. Database Constraints

The database SHOULD enforce:

1. Unique normalized username.
2. Unique normalized email within the Academy where the chosen Identity configuration requires it.
3. One AcademyMembership per account.
4. Unique role code.
5. Unique permission code.
6. Unique role-permission pair.
7. Valid role assignment references.
8. Unique active role assignment for identical account, role, and scope.
9. Unique delegation-role pair.
10. Unique inbox message per consumer.
11. Valid invitation token hash uniqueness.
12. One active AcademySecurityPolicy.
13. Required status and timestamp consistency.

Application-level validation MUST supplement constraints that cannot be expressed safely in the database.

## 18. Indexing Strategy

Recommended indexes:

| Table | Index |
|---|---|
| AcademyIdentityUser | NormalizedUserName |
| AcademyIdentityUser | NormalizedEmail |
| AcademyAccountState | Status |
| AcademyMembership | AccountId unique |
| AcademyMembership | Status |
| AcademyRole | Code unique |
| AcademyRole | Status |
| AcademyPermission | Code unique |
| AcademyPermission | OwnerModule |
| AcademyRolePermission | RoleId, PermissionId unique |
| AcademyRoleAssignment | AccountId, Status |
| AcademyRoleAssignment | ScopeType, ScopeId, Status |
| AcademyRoleAssignment | RoleId, Status |
| AcademyAuthorizationDelegation | DelegateAccountId, Status |
| AcademyAuthorizationDelegation | DelegatorAccountId, Status |
| AcademyInvitation | NormalizedEmail, Status |
| AcademyInvitation | TokenHash unique |
| AcademyInvitation | ExpiresAt, Status |
| AcademyAuthenticationSession | AccountId, ExpiresAt |
| AcademyIamAuditRecord | ActorAccountId, OccurredAt |
| AcademyIamAuditRecord | TargetType, TargetId, OccurredAt |
| AcademyIamOutboxMessage | Status, NextAttemptAt |
| AcademyIamInboxMessage | ConsumerName, MessageId unique |

Index choices MUST be verified against real query patterns and the selected relational database.

## 19. Data Retention and Deletion

1. Account deactivation MUST NOT physically delete the Identity user by default.
2. Membership revocation MUST preserve history.
3. Role assignment revocation MUST preserve history.
4. Delegation revocation MUST preserve history.
5. Invitation tokens MUST be invalidated after use, expiration, or revocation.
6. Expired session records MAY be cleaned according to retention policy.
7. Audit records MUST follow approved retention requirements.
8. Outbox and inbox records MAY be archived or cleaned after safe processing and required retention.
9. People-owned data MUST follow People retention and erasure policy.
10. Credential deletion and privacy erasure MUST follow a separately approved policy.

## 20. Migration Strategy

IAM schema changes MUST use versioned database migrations.

The migration strategy MUST support:

- Independent Academy database migration.
- Repeatable deployment orchestration.
- Migration status tracking.
- Safe retry after partial failure.
- Compatibility between application and database versions during rollout.
- Rollback or forward-recovery procedures.
- Per-Academy migration observability.

A successful migration in one Academy MUST NOT imply that all Academy databases have been migrated.

## 21. Security and Isolation Requirements

- Every Academy database connection MUST be resolved through trusted Academy infrastructure.
- Connection strings and secrets MUST NOT be returned by API endpoints.
- Identity credentials MUST remain Academy-local.
- Authorization MUST use the current Academy database.
- No cross-Academy joins are permitted.
- Directory projections MUST NOT be used for authentication.
- Database backups MUST preserve Academy isolation.
- Database restore procedures MUST validate Academy identity before serving traffic.
- Application logs MUST exclude credential and token material.

## 22. Testing Requirements

### Schema and Constraints

- Verify primary and foreign keys.
- Verify unique normalized identifiers.
- Verify assignment uniqueness.
- Verify inbox deduplication.
- Verify active security policy uniqueness.
- Verify lifecycle timestamp constraints.

### Identity Integration

- Verify Identity user creation and retrieval.
- Verify password hashing and verification.
- Verify lockout behavior.
- Verify email confirmation.
- Verify security-stamp changes.
- Verify session revocation behavior.

### Authorization Persistence

- Verify role-permission resolution.
- Verify scope persistence and validation.
- Verify delegation restrictions.
- Verify revoked assignments no longer authorize.
- Verify cross-Academy records cannot be resolved.

### Reliability

- Verify atomic domain update and outbox insertion.
- Verify safe retry of outbox publication.
- Verify idempotent inbox consumption.
- Verify migration recovery after failure.

### Isolation

- Verify identical email addresses can exist in different Academy databases.
- Verify an account in one Academy cannot authenticate against another Academy.
- Verify Academy database routing cannot be selected through an untrusted request parameter.

## 23. Open Data Decisions

The following decisions must be finalized during implementation:

- Selected database provider and provider-specific index features.
- Exact Identity table customization.
- Whether a dedicated AcademyAccountState table is required or account lifecycle can be stored in a custom Identity user field.
- Whether Identity role tables are needed for any framework integration.
- Refresh-token persistence strategy.
- Session metadata retention.
- Audit database placement and retention.
- Permission catalog synchronization strategy.
- Custom role permission history.
- Soft-delete strategy for administrative entities.
- Privacy erasure and legal retention requirements.

These decisions MUST NOT introduce duplicate authoritative state.

## 24. Final Position

Academy IAM uses ASP.NET Core Identity for authentication and dedicated Academy IAM domain persistence for membership, scoped authorization, delegation, invitations, and security administration.

The Academy database is the authoritative source for its local identity and authorization state.

People remains the owner of Person and specialized profiles.

Control Plane projections remain informational and MUST NOT participate in Academy authentication or authorization decisions.

The implementation MUST preserve these ownership boundaries and enforce Academy isolation at every persistence and application boundary.

---

**End of Document**
