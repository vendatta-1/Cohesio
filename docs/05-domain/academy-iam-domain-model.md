# Academy IAM — Domain Model

**Document ID:** COH-DOM-ACADEMY-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Academy Identity and Access Management  
**System:** Cohesio  
**Data Plane:** Academy Database

---

## 1. Purpose

This document defines the domain model for Academy Identity and Access Management.

Academy IAM is responsible for authentication identity, Academy access membership, authorization roles, permissions, role assignments, delegation, invitations, and identity security.

It establishes the domain boundaries and invariants required to keep Academy identity independent from Platform IAM, Tenant Administration IAM, and other Academies.

## 2. Domain Boundaries

### 2.1 Academy IAM Owns

- AcademyAccount
- AcademyMembership
- AcademyRole
- AcademyPermission
- AcademyRolePermission
- AcademyRoleAssignment
- AcademyAuthorizationDelegation
- AcademyInvitation
- AcademySecurityPolicy
- AcademyAuthenticationSession metadata
- Academy IAM audit events
- Academy IAM authorization evaluation

### 2.2 External Ownership

| Concept | Owning Module |
|---|---|
| Tenant | Tenancy |
| Academy | Tenancy |
| Branch | Tenancy |
| Person | People |
| StudentProfile | People |
| InstructorProfile | People |
| PersonAccountLink | People |
| Course | Catalog |
| Enrollment | Enrollment |
| Teaching Assignment | Teaching |
| Attendance | Teaching |
| Subscription | Subscription and Billing |
| Notification Delivery | Notification |
| Central User Directory Projection | Control Plane integration |

Academy IAM may reference external identifiers but SHALL NOT own or directly persist the authoritative business entities of other modules.

## 3. Domain Design Principles

1. One Academy owns one independent IAM population.
2. An account belongs to exactly one Academy.
3. Credentials never cross Academy boundaries.
4. Authentication and authorization are separate responsibilities.
5. Account, membership, and role assignment have independent lifecycles.
6. One account may have multiple role assignments.
7. Role assignments are always scoped.
8. Delegation cannot exceed the delegator's authority.
9. People and IAM have separate persistence ownership.
10. Identity lifecycle changes do not delete academic history.
11. Cross-Academy authorization is denied by default.
12. Security-sensitive operations are auditable.
13. Domain rules do not depend on ASP.NET Core Identity types.
14. Authorization must use authoritative server-side state.

## 4. Core Domain Model

### 4.1 AcademyAccount

Represents one authentication identity inside one Academy.

**Aggregate Root:** AcademyAccount

Attributes:

| Attribute | Description |
|---|---|
| Id | Stable Academy-local account identifier |
| IdentityUserId | Reference to the underlying Identity user |
| AcademyId | Owning Academy identifier |
| LoginIdentifier | Authentication identifier |
| NormalizedLoginIdentifier | Normalized lookup identifier |
| Email | Authentication contact address where applicable |
| EmailConfirmed | Whether the authentication email is verified |
| Status | Account lifecycle state |
| CreatedAt | Creation timestamp |
| ActivatedAt | Activation timestamp |
| SuspendedAt | Suspension timestamp |
| DeactivatedAt | Deactivation timestamp |
| SecurityStampVersion | Security invalidation version |
| RowVersion | Concurrency token |

The actual password hash, recovery tokens, MFA secrets, and authentication security material are owned by the Academy-local Identity persistence implementation.

AcademyAccount is the domain-facing representation of an Academy identity.

#### Account Invariants

- An account belongs to exactly one Academy.
- Its identifier is never reused.
- Its Identity reference is unique within the Academy.
- Its Academy ownership cannot be changed after creation.
- A suspended or deactivated account cannot perform normal operations.
- Account deactivation does not delete Person or academic history.
- Account suspension does not automatically detach PersonAccountLink.
- Account lifecycle changes invalidate applicable authorization state.

### 4.2 AcademyMembership

Represents the relationship between an Academy account and its access to the Academy.

**Aggregate Root:** AcademyMembership

Attributes:

| Attribute | Description |
|---|---|
| Id | Membership identifier |
| AcademyId | Owning Academy |
| AcademyAccountId | Related account |
| Status | Membership lifecycle |
| JoinedAt | Activation timestamp |
| SuspendedAt | Suspension timestamp |
| RevokedAt | Revocation timestamp |
| RevocationReason | Optional reason |
| CreatedAt | Creation timestamp |
| RowVersion | Concurrency token |

#### Membership Invariants

- A membership belongs to one Academy.
- A membership references one Academy account.
- The referenced account must belong to the same Academy.
- An account has at most one current membership for the same Academy.
- A revoked membership cannot authorize access.
- A suspended membership cannot authorize normal access.
- Membership revocation does not delete the account.
- Membership suspension does not automatically revoke historical role assignments.
- Authorization requires both an eligible account and an eligible membership.

The initial model uses one membership per account per Academy. A separate multi-membership model is unnecessary because an Academy account already belongs to exactly one Academy.

### 4.3 AcademyRole

Represents a named collection of permissions within one Academy.

**Aggregate Root:** AcademyRole

Attributes:

| Attribute | Description |
|---|---|
| Id | Role identifier |
| AcademyId | Owning Academy |
| Code | Stable role code |
| Name | Display name |
| Description | Role purpose |
| IsSystemRole | Whether platform-managed |
| IsProtected | Whether protected from ordinary mutation |
| Status | Role lifecycle |
| CreatedAt | Creation timestamp |
| UpdatedAt | Last update timestamp |
| RowVersion | Concurrency token |

Examples:

- academy_owner
- academy_administrator
- academy_security_administrator
- academy_user_administrator
- branch_administrator
- academic_coordinator
- instructor
- student
- auditor

#### Role Invariants

- A role belongs to exactly one Academy.
- Role codes are unique within an Academy.
- Protected roles cannot be modified through ordinary role-management operations.
- Inactive roles cannot receive new assignments.
- Removing a role from an account does not delete historical business data.
- System roles are managed through controlled application behavior.

### 4.4 AcademyPermission

Represents one explicit capability.

Attributes:

| Attribute | Description |
|---|---|
| Id | Permission identifier |
| Code | Stable permission code |
| Name | Display name |
| Description | Capability description |
| Module | Owning business module |
| Status | Permission availability |

Permission examples:

- academy.accounts.read
- academy.accounts.invite
- academy.accounts.suspend
- academy.roles.read
- academy.roles.assign
- academy.memberships.manage
- academy.branches.read
- academy.branches.manage
- academy.security.manage
- academy.audit.read
- learning.courses.read
- learning.enrollments.manage
- teaching.assignments.manage

Permission definitions are registered by the application and its modules.

Academy administrators may manage role composition where policy allows, but they cannot invent arbitrary executable permissions.

### 4.5 AcademyRolePermission

Associates permissions with roles.

Attributes:

| Attribute | Description |
|---|---|
| AcademyRoleId | Role reference |
| AcademyPermissionId | Permission reference |
| CreatedAt | Association timestamp |

#### Invariants

- A role cannot contain the same permission more than once.
- A permission must be recognized by the application.
- Protected role permission changes require privileged operations.
- Removing a permission affects subsequent authorization decisions.
- Changes must invalidate relevant authorization caches.

### 4.6 AcademyRoleAssignment

Represents the assignment of one role to one account within a defined scope.

**Aggregate Root:** AcademyRoleAssignment

Attributes:

| Attribute | Description |
|---|---|
| Id | Assignment identifier |
| AcademyId | Owning Academy |
| AcademyAccountId | Account receiving the role |
| AcademyRoleId | Assigned role |
| ScopeType | Academy, Branch, Resource |
| ScopeId | Scope identifier |
| Status | Assignment lifecycle |
| AssignedByAccountId | Assigning administrator |
| AssignedAt | Assignment timestamp |
| EffectiveFrom | Start timestamp |
| EffectiveUntil | Optional expiration |
| RevokedAt | Revocation timestamp |
| RevokedByAccountId | Revoking administrator |
| RevocationReason | Optional reason |
| RowVersion | Concurrency token |

#### Scope Semantics

**Academy Scope**

Applies across the Academy within the permissions contained in the assigned role.

**Branch Scope**

Applies only within the identified Branch.

**Resource Scope**

Applies only to an identified resource when the owning module supports resource-level authorization.

#### Assignment Invariants

- An assignment belongs to one Academy.
- The account and role must belong to that Academy.
- Branch scopes must reference a Branch in the same Academy.
- Resource scopes must be validated by the owning module.
- The assigning administrator must possess the required delegation authority.
- Expired assignments cannot authorize operations even if background expiration processing has not executed.
- Revoked assignments cannot be reactivated by simply changing their status.
- A new assignment is required when a revoked assignment must be granted again.
- Assignment history must be preserved.
- Assignment changes invalidate authorization state.

Multiple assignments may exist for the same account and role when their scopes or effective periods differ.

### 4.7 AcademyAuthorizationDelegation

Represents limited authority to assign or manage roles.

**Aggregate Root:** AcademyAuthorizationDelegation

Attributes:

| Attribute | Description |
|---|---|
| Id | Delegation identifier |
| AcademyId | Owning Academy |
| DelegatorAccountId | Granting administrator |
| DelegateAccountId | Receiving administrator |
| AllowedRoleIds | Permitted role identifiers |
| AllowedScopeTypes | Permitted scope categories |
| AllowedScopeIds | Optional restricted scope identifiers |
| AllowedActions | Permitted administrative actions |
| Status | Delegation lifecycle |
| EffectiveFrom | Start timestamp |
| EffectiveUntil | Expiration timestamp |
| CreatedAt | Creation timestamp |
| RevokedAt | Revocation timestamp |
| RowVersion | Concurrency token |

#### Delegation Invariants

- Delegation is Academy-local.
- Delegation cannot exceed the delegator's own authority.
- Delegation must specify its permitted scope.
- Delegation must specify the allowed administrative operations.
- Delegation cannot grant protected ownership authority.
- Expired or revoked delegation cannot authorize new operations.
- Delegation changes are auditable.
- Delegation revocation does not automatically revoke assignments previously created under that delegation unless an explicit policy requires it.

### 4.8 AcademyInvitation

Represents an invitation to establish or extend an Academy account's access.

**Aggregate Root:** AcademyInvitation

Attributes:

| Attribute | Description |
|---|---|
| Id | Invitation identifier |
| AcademyId | Owning Academy |
| Email | Invitation destination |
| NormalizedEmail | Normalized destination |
| InvitationType | Invitation purpose |
| IntendedRoleIds | Requested roles |
| IntendedScopeType | Requested scope |
| IntendedScopeId | Requested scope identifier |
| ExistingAccountId | Optional matched account |
| InvitedByAccountId | Inviting administrator |
| TokenHash | Hash of the invitation token |
| Status | Invitation lifecycle |
| ExpiresAt | Expiration timestamp |
| AcceptedAt | Acceptance timestamp |
| RevokedAt | Revocation timestamp |
| CreatedAt | Creation timestamp |
| RowVersion | Concurrency token |

Invitation types initially include:

- GeneralMember.
- Instructor.
- Administrator.

The actual account creation and role assignment are separate controlled operations.

#### Invitation Invariants

- An invitation belongs to one Academy.
- Invitation tokens are single-use.
- Only token hashes are persisted.
- An invitation cannot grant permissions beyond the inviter's authority.
- Requested roles and scopes are revalidated at acceptance.
- Invitation acceptance is idempotent.
- Expired and revoked invitations cannot be accepted.
- Existing accounts are associated only after required verification.
- An invitation does not automatically create a Person or specialized profile without the People integration workflow.
- Invitation acceptance must not duplicate an existing account.

### 4.9 AcademySecurityPolicy

Represents configurable Academy IAM security requirements.

**Aggregate Root:** AcademySecurityPolicy

Attributes:

| Attribute | Description |
|---|---|
| Id | Policy identifier |
| AcademyId | Owning Academy |
| PasswordPolicy | Password requirements |
| MfaPolicy | MFA requirements |
| SessionPolicy | Session lifetime and constraints |
| RegistrationPolicy | Student registration settings |
| InvitationPolicy | Invitation restrictions |
| Status | Policy lifecycle |
| UpdatedAt | Last modification timestamp |
| UpdatedByAccountId | Modifying administrator |
| RowVersion | Concurrency token |

The system enforces mandatory platform security minimums. Academy configuration may strengthen security but cannot weaken mandatory minimums.

### 4.10 AcademyAuthenticationSession

Represents the domain-facing metadata of an authenticated session.

Attributes:

| Attribute | Description |
|---|---|
| Id | Session identifier |
| AcademyId | Owning Academy |
| AcademyAccountId | Account identifier |
| CreatedAt | Session creation timestamp |
| LastActivityAt | Last activity timestamp |
| ExpiresAt | Session expiration |
| RevokedAt | Revocation timestamp |
| RevocationReason | Optional reason |
| SecurityVersion | Account security version at issuance |

Refresh tokens, token hashes, and cryptographic artifacts remain in the appropriate Identity/token persistence implementation.

## 5. Relationship Model

```mermaid
erDiagram
    ACADEMY_ACCOUNT ||--|| ACADEMY_MEMBERSHIP : has
    ACADEMY_ACCOUNT ||--o{ ACADEMY_ROLE_ASSIGNMENT : receives
    ACADEMY_ROLE ||--o{ ACADEMY_ROLE_ASSIGNMENT : assigned
    ACADEMY_ROLE ||--o{ ACADEMY_ROLE_PERMISSION : contains
    ACADEMY_PERMISSION ||--o{ ACADEMY_ROLE_PERMISSION : included
    ACADEMY_ACCOUNT ||--o{ ACADEMY_AUTHORIZATION_DELEGATION : delegates
    ACADEMY_ACCOUNT ||--o{ ACADEMY_AUTHORIZATION_DELEGATION : receives
    ACADEMY_ACCOUNT ||--o{ ACADEMY_INVITATION : invites
    ACADEMY_ACCOUNT ||--o{ ACADEMY_AUTHENTICATION_SESSION : owns
    ACADEMY_ACCOUNT ||--o{ PERSON_ACCOUNT_LINK : associated
    PERSON ||--o| PERSON_ACCOUNT_LINK : linked
```

The diagram includes the People-owned PersonAccountLink for conceptual integration only. Academy IAM does not own that entity or its persistence.

## 6. Person Integration Model

### 6.1 Ownership

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- PersonAccountLink.

Academy IAM owns AcademyAccount and its authorization model.

### 6.2 Association

The relationship is optional and established through an explicit integration contract.

```text
AcademyAccount
    |
    | AcademyAccountId
    |
People.PersonAccountLink
    |
    | PersonId
    |
People.Person
    |
    +---- StudentProfile (optional)
    |
    +---- InstructorProfile (optional)
```

### 6.3 Association Rules

1. One Person may have at most one linked Academy account.
2. One Academy account may be linked to at most one Person.
3. A Person may exist without an account.
4. An account may exist without a Person.
5. Account credentials are never stored in People.
6. Linking requires verification and authorization.
7. Automatic merging is prohibited.
8. Detachment does not delete either record.
9. Reassociation is an explicit audited operation.

### 6.4 Student and Instructor Coexistence

One account may have:

- Student role and StudentProfile.
- Instructor role and InstructorProfile.
- Both roles and both profiles.

The role assignment controls authorization.

The profile describes the Person's academic or professional information.

Neither profile creates an enrollment or teaching assignment.

## 7. Authorization Domain Services

### 7.1 AcademyAuthorizationService

Responsibilities:

- Validate Academy account state.
- Validate Academy membership.
- Resolve active role assignments.
- Resolve role permissions.
- Validate assignment scope.
- Apply effective date constraints.
- Evaluate authorization requests.

It must fail closed when required authoritative data cannot be resolved.

### 7.2 AcademyRoleAssignmentService

Responsibilities:

- Validate requested role assignment.
- Validate scope ownership.
- Verify delegation.
- Protect reserved roles.
- Enforce ownership invariants.
- Create and revoke assignments.
- Publish authorization change events.

### 7.3 AcademyDelegationService

Responsibilities:

- Validate delegator authority.
- Validate delegated roles and scopes.
- Create delegations.
- Suspend and revoke delegations.
- Reject escalation attempts.

### 7.4 AcademyInvitationService

Responsibilities:

- Create invitations.
- Validate inviter authority.
- Generate secure invitation tokens.
- Verify token acceptance.
- Resolve existing accounts safely.
- Coordinate account activation and role assignment.
- Publish invitation lifecycle events.

### 7.5 AcademyAccountAssociationService

This is an integration-facing application/domain service coordinating with People.

Responsibilities:

- Request account association.
- Validate Academy consistency.
- Require verification.
- Prevent duplicate associations.
- Coordinate detachment and reassociation.
- Record audit events.

People remains authoritative for PersonAccountLink.

## 8. Domain Events

### Account Events

- AcademyAccountCreated
- AcademyAccountActivated
- AcademyAccountSuspended
- AcademyAccountLocked
- AcademyAccountDeactivated
- AcademyAccountReactivated

### Membership Events

- AcademyMembershipCreated
- AcademyMembershipActivated
- AcademyMembershipSuspended
- AcademyMembershipRevoked

### Authorization Events

- AcademyRoleCreated
- AcademyRoleUpdated
- AcademyRoleDeactivated
- AcademyRolePermissionAdded
- AcademyRolePermissionRemoved
- AcademyRoleAssigned
- AcademyRoleAssignmentRevoked
- AcademyRoleAssignmentExpired
- AcademyDelegationCreated
- AcademyDelegationRevoked
- AcademyDelegationExpired

### Invitation Events

- AcademyInvitationCreated
- AcademyInvitationSent
- AcademyInvitationAccepted
- AcademyInvitationExpired
- AcademyInvitationRevoked
- AcademyInvitationDeliveryFailed

### Security Events

- AcademyAuthenticationSucceeded
- AcademyAuthenticationFailed
- AcademySessionRevoked
- AcademyMfaMethodChanged
- AcademyPasswordChanged
- AcademyAuthorizationDenied

Events must contain stable identifiers and appropriate metadata, not credentials or raw security tokens.

## 9. Aggregate Boundaries and Transactions

### 9.1 AcademyAccount Aggregate

Owns account domain state and account lifecycle transitions.

ASP.NET Core Identity persistence is integrated through infrastructure.

### 9.2 AcademyMembership Aggregate

Owns membership lifecycle independently.

Account and membership changes that must be atomic within the same database transaction should be coordinated by an application service.

### 9.3 AcademyRole Aggregate

Owns role metadata and role-permission composition.

### 9.4 AcademyRoleAssignment Aggregate

Owns assignment lifecycle, scope, and effective period.

### 9.5 AcademyAuthorizationDelegation Aggregate

Owns delegated authority and its lifecycle.

### 9.6 AcademyInvitation Aggregate

Owns invitation lifecycle and acceptance state.

### 9.7 AcademySecurityPolicy Aggregate

Owns Academy-specific security configuration.

### 9.8 Cross-Aggregate Rules

- Application services coordinate workflows involving multiple aggregates.
- Aggregate invariants must be enforced within the owning transaction boundary.
- Cross-module workflows use explicit contracts.
- Cross-Academy workflows are not supported by direct database access.
- Outbox/Inbox patterns are used when reliable asynchronous integration is required.
- Idempotency keys protect retried operations.

## 10. Authorization Evaluation Model

An authorization decision requires:

1. Trusted Academy context.
2. Valid Academy account.
3. Active Academy membership.
4. Active role assignments.
5. Valid role definitions.
6. Matching permission.
7. Valid scope.
8. Effective date validation.
9. Relevant business-module policy validation.

Conceptual evaluation:

```text
Authorize(
    AcademyContext,
    AcademyAccount,
    Permission,
    RequestedScope,
    ResourceContext
)
```

The decision must be denied when:

- Academy context is missing or untrusted.
- Account belongs to another Academy.
- Account is inactive, suspended, or locked.
- Membership is not active.
- No applicable role assignment exists.
- Assignment is outside its effective period.
- Requested scope does not match the assignment.
- Delegation or privileged operation is invalid.
- Resource ownership cannot be established.
- Required authoritative data is unavailable.

Possession of a role name or permission claim in a client-controlled token is never sufficient by itself.

## 11. Suggested Persistence Model

The initial persistence model may contain:

```text
AcademyIdentityUsers
AcademyIdentityRoles
AcademyIdentityUserRoles
AcademyIdentityUserClaims
AcademyIdentityRoleClaims
AcademyIdentityUserLogins
AcademyIdentityUserTokens

AcademyAccounts
AcademyMemberships

AcademyRoles
AcademyPermissions
AcademyRolePermissions
AcademyRoleAssignments

AcademyAuthorizationDelegations
AcademyInvitations
AcademySecurityPolicies
AcademyAuthenticationSessions

AcademyAuditEntries
AcademyOutboxMessages
AcademyInboxMessages
AcademyIdempotencyRecords
```

The exact table structure is defined in the Academy IAM data model.

ASP.NET Core Identity tables may be customized or mapped into an Academy-specific schema.

Domain entities must not simply mirror every Identity table.

## 12. Important Modeling Constraints

### 12.1 Membership Is Not a Role

Membership establishes access to the Academy.

Roles establish permissions within that access.

An active membership without an applicable role does not imply administrative or academic privileges.

### 12.2 Role Is Not Profile

Instructor role does not equal InstructorProfile.

Student role does not equal StudentProfile.

A profile is People-owned descriptive and domain information.

A role is IAM-owned authorization.

### 12.3 Role Is Not Academic Participation

Student role does not imply enrollment.

Instructor role does not imply a teaching assignment.

Academic participation belongs to the relevant business module.

### 12.4 Account Is Not Person

An account authenticates.

A Person represents a human within the Academy.

The two may exist independently until explicitly associated.

### 12.5 Academy Context Is Not Authorization

A verified Academy domain identifies the intended data plane.

It does not grant permission to access that Academy.

### 12.6 Central Directory Is Not Identity Authority

The Control Plane AcademyUserDirectory is a minimized projection.

It must never be used as the authoritative source for Academy authentication, credentials, membership, or authorization.

## 13. Security and Reliability Invariants

1. Never trust client-supplied Academy ownership.
2. Never permit cross-Academy identity resolution.
3. Never store credentials in People.
4. Never expose password hashes or authentication secrets to Control Plane.
5. Never allow ordinary role assignment to grant protected ownership.
6. Never let delegation exceed delegator authority.
7. Never accept expired or revoked invitation tokens.
8. Never rely solely on cached authorization for revocation-sensitive operations.
9. Never treat a delayed expiration job as permission to honor an expired assignment.
10. Never silently convert a failed integration into a successful account association.
11. Never automatically merge duplicate Persons or accounts.
12. Never delete academic history when an account is suspended or deactivated.

## 14. Open Design Decisions

1. Exact protected Academy ownership representation.
2. Bootstrap ownership during initial Academy provisioning.
3. Whether custom Academy roles are included in the first release.
4. Dual approval for high-risk role assignments.
5. Role inheritance rules between Academy and Branch scopes.
6. Exact Resource scope contract with business modules.
7. MFA defaults for privileged roles.
8. Session and refresh-token storage implementation.
9. Identity provider extensibility.
10. Retention and erasure policy.
11. Academy account-directory projection fields.
12. Whether administrator recovery requires an independent emergency recovery principal.

These decisions must be resolved before their implementation phase.

---

**End of Document**
