# Platform IAM — Domain Model

**Document ID:** COH-DOM-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Domain Purpose

Platform IAM manages the identity and authorization lifecycle of Cohesio personnel who operate the SaaS platform.

It establishes a security boundary around Control Plane operations and ensures that platform privileges are explicitly assigned, scoped, delegated, and auditable.

Platform IAM does not own customer identities or customer academic data.

## 2. Domain Boundaries

Platform IAM owns:

- Platform Operator identity references and account lifecycle.
- Platform role definitions.
- Platform permission definitions.
- Platform role assignments.
- Platform authorization delegation.
- Customer Data Access Grants.
- Emergency access authorization records.
- Platform IAM security-related domain events.

Platform IAM does not own:

- Tenant administrator identities.
- Academy user identities.
- Tenant or Academy lifecycle.
- Subscription and billing records.
- Customer academic records.
- Customer support cases.
- Infrastructure resources themselves.
- The general-purpose audit storage infrastructure.

Other modules may consume Platform IAM authorization decisions through explicit contracts.

## 3. Core Domain Concepts

### 3.1 Platform Operator

A Platform Operator represents a person authorized to operate or administer Cohesio.

A Platform Operator is associated with a distinct Platform IAM account.

The operator identity is independent of any Tenant administrator or Academy user identity that the same person may possess.

Key attributes:

| Attribute | Description |
|---|---|
| Id | Stable operator identifier |
| IdentityUserId | Reference to the Platform ASP.NET Core Identity user |
| Status | Operator lifecycle status |
| CreatedAt | Creation timestamp |
| ActivatedAt | Activation timestamp |
| DeactivatedAt | Deactivation timestamp, when applicable |
| SecurityVersion | Version used to invalidate or refresh security state where required |

The IdentityUserId is an identity-store reference. Platform IAM does not duplicate credential hashes, MFA secrets, or recovery secrets in its domain model.

An operator must have an active account and valid authorization assignments before performing protected operations.

### 3.2 Platform Operator Lifecycle

Initial lifecycle states:

- PendingActivation
- Active
- Suspended
- Deactivated

Transitions:

- PendingActivation → Active
- PendingActivation → Deactivated
- Active → Suspended
- Active → Deactivated
- Suspended → Active
- Suspended → Deactivated

Rules:

1. Only an authorized administrative workflow may activate an operator.
2. Suspended operators cannot perform protected platform operations.
3. Deactivated operators cannot authenticate or receive new authorization.
4. Reactivation is an explicit authorized action.
5. Lifecycle transitions are auditable.
6. Historical role assignments remain preserved.
7. Deactivation does not delete historical administrative activity.

### 3.3 Platform Role

A Platform Role is a named collection of platform permissions.

Examples of role concepts:

- Platform Owner
- Platform Administrator
- Platform Support Operator
- Platform Operations Operator
- Security Operator
- Audit Reviewer

These are conceptual role profiles, not unrestricted hard-coded authorization identities.

Key attributes:

| Attribute | Description |
|---|---|
| Id | Stable role identifier |
| Code | Unique role code |
| Name | Display name |
| Description | Role purpose |
| Status | Active or inactive |
| IsSystemDefined | Whether the role is a platform-defined role |
| CreatedAt | Creation timestamp |

A role may contain multiple permissions.

Roles are not assigned directly to resources. They become effective through scoped Role Assignments.

### 3.4 Platform Permission

A Platform Permission represents one explicitly defined platform capability.

Examples:

- `platform.operators.view`
- `platform.operators.manage`
- `platform.roles.assign`
- `platform.tenants.view`
- `platform.tenants.manage`
- `platform.academies.view`
- `platform.academies.manage`
- `platform.domains.manage`
- `platform.provisioning.execute`
- `platform.subscriptions.view`
- `platform.security.events.view`
- `platform.audit.view`
- `platform.customer-data-access.request`
- `platform.customer-data-access.approve`
- `platform.customer-data-access.use`
- `platform.emergency-access.request`
- `platform.emergency-access.approve`

A permission has a stable identifier and unique code.

Permission definitions are platform-owned. A customer module cannot redefine a Platform IAM permission to grant additional authority.

### 3.5 Platform Role Permission

This association connects Platform Roles to Platform Permissions.

Relationship:

- One role contains multiple permissions.
- One permission may belong to multiple roles.

The association shall support controlled role composition and permission changes.

Changes to role composition must be auditable.

A role's effective permissions are determined from its current approved permission associations, subject to scope, operator state, assignment state, and additional policies.

### 3.6 Platform Role Assignment

A Platform Role Assignment grants a Platform Operator a specific role within a defined scope.

Key attributes:

| Attribute | Description |
|---|---|
| Id | Assignment identifier |
| OperatorId | Assigned operator |
| RoleId | Assigned role |
| ScopeType | Platform, Tenant, Academy, or Resource |
| ScopeId | Target identifier, null only for Platform scope |
| Status | Assignment lifecycle |
| AssignedByOperatorId | Assigning operator |
| AssignedAt | Creation timestamp |
| EffectiveFrom | Start of validity |
| EffectiveUntil | Optional expiration |
| RevokedAt | Revocation timestamp |
| RevokedByOperatorId | Revoking operator |

Assignment lifecycle:

- Pending
- Active
- Suspended
- Revoked
- Expired

Rules:

1. An assignment belongs to exactly one operator.
2. An assignment references exactly one role.
3. An assignment has exactly one scope.
4. Platform scope has no target ScopeId.
5. Tenant, Academy, and Resource scopes require a valid target.
6. An assignment is effective only when its status and effective period permit it.
7. An assignment cannot grant permissions beyond its role.
8. Scope restrictions apply to every permission evaluation.
9. Revocation preserves the historical assignment.
10. An operator may hold multiple assignments, including multiple scopes for the same role.

### 3.7 Authorization Delegation

Authorization Delegation defines which roles and scopes an operator may assign to other operators.

Delegation prevents an administrator from granting privileges beyond their own authority.

Key attributes:

| Attribute | Description |
|---|---|
| Id | Delegation identifier |
| DelegatorOperatorId | Operator granting delegated authority |
| DelegateOperatorId | Operator receiving delegated authority |
| AllowedRoleId | Role that may be assigned |
| ScopeType | Maximum permitted assignment scope |
| ScopeId | Optional scope boundary |
| EffectiveFrom | Start of validity |
| EffectiveUntil | Optional expiration |
| Status | Delegation lifecycle |

Rules:

1. Delegation must be explicit.
2. Delegation cannot exceed the delegator's own authority.
3. Delegation cannot expand the permitted scope.
4. Delegation may be restricted to specific roles.
5. Delegation may be time-limited.
6. Delegation can be revoked independently.
7. Delegation does not itself grant the delegate the delegated role.
8. A delegation cannot be used to bypass approval requirements.
9. Delegation operations are auditable.

The exact delegation policy and its relationship with role assignments will be defined in authorization architecture.

### 3.8 Customer Data Access Grant

A Customer Data Access Grant is an explicit authorization for a Platform Operator to access a limited portion of customer-owned data for a defined purpose and period.

It is separate from ordinary platform role assignment.

Key attributes:

| Attribute | Description |
|---|---|
| Id | Grant identifier |
| RequestingOperatorId | Operator requesting access |
| TargetTenantId | Customer Tenant |
| TargetAcademyId | Customer Academy |
| ResourceBoundary | Defined data or resource boundary |
| AllowedOperations | Permitted operations |
| BusinessJustification | Documented reason |
| Status | Grant lifecycle |
| ApprovedByOperatorId | Approving operator, when required |
| RequestedAt | Request timestamp |
| ApprovedAt | Approval timestamp |
| EffectiveFrom | Start of validity |
| ExpiresAt | Mandatory expiration |
| RevokedAt | Revocation timestamp |
| RevokedByOperatorId | Revoking operator |

Initial lifecycle:

- Requested
- PendingApproval
- Approved
- Active
- Expired
- Revoked
- Rejected

Rules:

1. A grant identifies one target Tenant and one target Academy.
2. The Academy must belong to the specified Tenant.
3. A grant identifies the exact allowed resource boundary.
4. A grant identifies permitted operations.
5. A documented justification is mandatory.
6. An expiration timestamp is mandatory.
7. The requester cannot approve their own request unless an explicitly approved emergency policy permits it.
8. An expired, revoked, or rejected grant cannot authorize access.
9. A grant does not create an Academy account or membership.
10. A grant does not modify customer data ownership.
11. A grant does not automatically authorize access to every resource in an Academy.
12. Access must be checked at the point of use.
13. All access through the grant must be auditable.
14. Revocation must take effect without waiting for the original expiration time.

### 3.9 Emergency Access Authorization

Emergency Access Authorization represents a controlled exception for urgent incidents where normal access approval cannot be completed in time.

Key attributes:

| Attribute | Description |
|---|---|
| Id | Emergency authorization identifier |
| RequestingOperatorId | Operator requesting emergency access |
| TargetTenantId | Target Tenant |
| TargetAcademyId | Target Academy |
| ResourceBoundary | Minimum required resource boundary |
| AllowedOperations | Permitted operations |
| EmergencyJustification | Incident and necessity |
| IncidentReference | Related incident identifier |
| Status | Emergency authorization lifecycle |
| ApprovedByOperatorId | Approver, when available or required |
| ActivatedAt | Activation timestamp |
| ExpiresAt | Mandatory expiration |
| ReviewedByOperatorId | Post-event reviewer |
| ReviewedAt | Review timestamp |
| ReviewOutcome | Review result |

Rules:

1. Emergency access must be associated with a documented incident or emergency.
2. Access must be limited to the minimum required boundary.
3. Emergency authorization must expire automatically.
4. Emergency access must be auditable.
5. Emergency access must not create a permanent role assignment.
6. Emergency access must not bypass authentication or accountability.
7. Emergency access must be reviewed after use.
8. Revocation must be supported at any time.
9. An emergency authorization cannot be used as a routine support workflow.

Emergency authorization is a separate domain concept, not a special unrestricted Platform Role.

## 4. Supporting Concepts

### 4.1 Scope

A Scope identifies the boundary of an authorization assignment.

Initial scope types:

| Scope Type | Target |
|---|---|
| Platform | Entire Cohesio platform |
| Tenant | One Tenant |
| Academy | One Academy |
| Resource | One explicitly identified resource |

Scope is an authorization boundary, not a data ownership transfer.

### 4.2 Approval Record

Sensitive authorization workflows may require one or more approval records.

An approval records:

- Requested action.
- Requesting operator.
- Approving operator.
- Decision.
- Decision timestamp.
- Decision justification, where required.

Approval policy belongs to the relevant authorization workflow and may be enforced by a shared approval capability in the future.

### 4.3 Security Event

A Security Event represents a security-relevant occurrence.

Examples:

- Authentication succeeded or failed.
- Account suspended.
- Role assigned or revoked.
- Delegation created or revoked.
- Customer Data Access Grant approved or used.
- Emergency access activated.
- Privileged operation denied.

Security Events are published to the platform audit infrastructure. Platform IAM owns the meaning of its domain events, not the general audit storage engine.

## 5. Domain Relationships

```mermaid
erDiagram
    PLATFORM_OPERATOR ||--|| PLATFORM_IDENTITY_USER : authenticates_through
    PLATFORM_OPERATOR ||--o{ PLATFORM_ROLE_ASSIGNMENT : receives
    PLATFORM_ROLE ||--o{ PLATFORM_ROLE_PERMISSION : contains
    PLATFORM_PERMISSION ||--o{ PLATFORM_ROLE_PERMISSION : included_in
    PLATFORM_ROLE ||--o{ PLATFORM_ROLE_ASSIGNMENT : assigned_as

    PLATFORM_OPERATOR ||--o{ AUTHORIZATION_DELEGATION : delegates
    PLATFORM_OPERATOR ||--o{ AUTHORIZATION_DELEGATION : receives

    PLATFORM_OPERATOR ||--o{ CUSTOMER_DATA_ACCESS_GRANT : requests
    PLATFORM_OPERATOR ||--o{ CUSTOMER_DATA_ACCESS_GRANT : approves

    PLATFORM_OPERATOR ||--o{ EMERGENCY_ACCESS_AUTHORIZATION : requests
    PLATFORM_OPERATOR ||--o{ EMERGENCY_ACCESS_AUTHORIZATION : approves
```

The diagram is conceptual. It does not imply that all entities must be stored in one database table or aggregate.

## 6. Aggregate Boundaries

Initial aggregate candidates:

| Aggregate Root | Owned Concepts |
|---|---|
| PlatformOperator | Operator lifecycle and identity reference |
| PlatformRole | Role definition and permission composition |
| PlatformRoleAssignment | Scoped role assignment and lifecycle |
| AuthorizationDelegation | Delegation authority and lifecycle |
| CustomerDataAccessGrant | Customer-data access request, approval, and lifecycle |
| EmergencyAccessAuthorization | Emergency access request, activation, expiration, and review |

PlatformPermission is a platform-owned reference entity or catalog entry.

Approval and audit records may be represented through dedicated supporting models, depending on workflow requirements.

Cross-aggregate invariants must be enforced through application/domain services and reliable persistence mechanisms rather than assuming one transaction spans every aggregate.

## 7. Domain Invariants

1. Every Platform Operator references exactly one Platform IAM identity account.
2. A Platform Operator cannot be authenticated through Tenant or Academy credentials as a substitute for Platform IAM authentication.
3. A Platform Role contains only defined Platform Permissions.
4. A Role Assignment belongs to one operator and one role.
5. A Role Assignment has one explicit scope.
6. A Role Assignment cannot grant permissions outside its role or scope.
7. Delegation cannot exceed the delegator's authority.
8. An inactive or suspended operator cannot exercise platform privileges.
9. An expired or revoked assignment cannot authorize an operation.
10. A Platform Operator has no implicit customer academic data access.
11. A Customer Data Access Grant must identify its purpose, target, allowed operations, and expiration.
12. An Emergency Access Authorization must be associated with a justification and incident reference.
13. Emergency access is never a permanent role assignment.
14. Sensitive authorization changes must preserve accountability.
15. Audit history cannot be modified through ordinary Platform IAM operations.
16. Authorization fails closed when identity, scope, resource ownership, or grant validity cannot be established.
17. A platform role does not grant Tenant Administration or Academy permissions.
18. Customer data access does not transfer data ownership to Cohesio.

## 8. Domain Events

Initial domain event candidates:

### Operator

- PlatformOperatorCreated
- PlatformOperatorActivated
- PlatformOperatorSuspended
- PlatformOperatorDeactivated
- PlatformOperatorReactivated

### Roles and Permissions

- PlatformRoleCreated
- PlatformRoleUpdated
- PlatformRoleDeactivated
- PlatformRolePermissionAdded
- PlatformRolePermissionRemoved

### Assignments and Delegation

- PlatformRoleAssignmentCreated
- PlatformRoleAssignmentActivated
- PlatformRoleAssignmentSuspended
- PlatformRoleAssignmentRevoked
- PlatformRoleAssignmentExpired
- AuthorizationDelegationCreated
- AuthorizationDelegationRevoked
- AuthorizationDelegationExpired

### Customer Data Access

- CustomerDataAccessRequested
- CustomerDataAccessApproved
- CustomerDataAccessRejected
- CustomerDataAccessActivated
- CustomerDataAccessRevoked
- CustomerDataAccessExpired
- CustomerDataAccessUsed

### Emergency Access

- EmergencyAccessRequested
- EmergencyAccessApproved
- EmergencyAccessActivated
- EmergencyAccessRevoked
- EmergencyAccessExpired
- EmergencyAccessReviewed

Domain events represent business facts. Security and audit infrastructure may consume them and create corresponding audit records.

## 9. Identity and Data Ownership

Platform IAM owns Platform Operator authorization identity and lifecycle.

ASP.NET Core Identity owns authentication-specific account and credential mechanisms.

Platform IAM must not store:

- Password hashes.
- MFA shared secrets.
- Recovery codes.
- Authentication tokens.
- Refresh tokens.
- Session secrets.

Tenant and Academy identifiers are references to resources owned by Tenancy.

Customer Data Access Grants authorize limited access but do not make Platform IAM the owner of customer data.

## 10. Security Considerations

- All authorization decisions must be server-side.
- Platform IAM must not trust client-supplied role or scope claims without validation.
- Sensitive actions must be authorized at execution time.
- Grant expiration and revocation must be enforced at point of use.
- Access to customer databases must be mediated by an explicit, approved enforcement mechanism.
- Customer-data access must not be inferred from infrastructure access.
- Emergency access must be constrained and reviewed.
- Audit events must not contain secrets or unnecessary customer content.

## 11. Open Domain Decisions

1. Whether platform role definitions are entirely system-managed or support controlled custom roles.
2. Whether role permissions are versioned to preserve historical authorization interpretation.
3. Exact approval rules for high-risk role assignments.
4. Exact customer approval policy for support access.
5. Whether access grants support read-only, write, export, and administrative operation categories independently.
6. How customer data access is enforced across independently isolated Academy databases.
7. Whether emergency access requires a second operator approval or permits controlled self-activation under narrowly defined conditions.
8. Exact retention and tamper-evidence requirements for security records.
9. Whether a separate privileged session model is needed for high-risk operations.

These decisions will be resolved through lifecycle and architecture documents before implementation.

## 12. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM domain model |
