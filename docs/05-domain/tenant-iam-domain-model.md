# Tenant Administration IAM — Domain Model

**Document ID:** COH-DOM-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio  
**Deployment Boundary:** Control Plane

---

## 1. Purpose

This document defines the domain model for Tenant Administration IAM.

It describes the domain entities, aggregate boundaries, relationships, invariants, domain services, and ownership responsibilities required to manage customer-side administrative identities within the Cohesio Control Plane.

The model is independent of Platform IAM and Academy IAM.

## 2. Domain Responsibilities

Tenant Administration IAM owns:

- Tenant administrative accounts.
- Tenant memberships.
- Tenant roles and permissions.
- Scoped role assignments.
- Administrative delegation.
- Tenant administrator invitations.
- Academy administrator provisioning requests.
- Tenant administrative security policies.
- Tenant IAM lifecycle and audit-related domain events.

It does not own:

- Tenant, Academy, or Branch identity.
- Subscription or payment state.
- Academy user accounts or credentials.
- Academy-local roles and permissions.
- People and academic profiles.
- Course, enrollment, or academic records.

These belong to other bounded contexts.

## 3. Core Domain Concepts

### 3.1 Tenant Account

Represents an administrative identity used to authenticate into the Cohesio Control Plane.

A Tenant Account is not a Tenant itself and does not automatically belong to any Tenant.

**Responsibilities:**

- Identify the administrative actor.
- Maintain account lifecycle.
- Reference authentication identity.
- Own administrative account-level security state.
- Participate in one or more Tenant Memberships.

**Attributes:**

| Attribute | Description |
|---|---|
| TenantAccountId | Unique identifier. |
| IdentityUserId | Reference to the Tenant Administration ASP.NET Core Identity user. |
| DisplayName | Administrative display name. |
| ContactEmail | Administrative contact address. |
| Status | Account lifecycle state. |
| CreatedAt | Creation timestamp. |
| ActivatedAt | Activation timestamp. |
| SuspendedAt | Suspension timestamp, when applicable. |
| DeactivatedAt | Deactivation timestamp, when applicable. |

Authentication credentials remain owned by the Tenant Administration Identity infrastructure.

The domain model must not contain passwords, password hashes, MFA secrets, or refresh tokens.

### 3.2 Tenant Membership

Represents the explicit association between a Tenant Account and a Tenant.

A membership grants the identity an administrative relationship with a specific Tenant, but does not independently grant every administrative permission.

**Attributes:**

| Attribute | Description |
|---|---|
| TenantMembershipId | Unique identifier. |
| TenantAccountId | Tenant administrator identity. |
| TenantId | Reference to Tenancy. |
| Status | Membership lifecycle state. |
| JoinedAt | Membership activation timestamp. |
| CreatedAt | Creation timestamp. |
| RevokedAt | Revocation timestamp, when applicable. |
| RevocationReason | Reason for revocation, when recorded. |

A Tenant Account may have memberships in multiple Tenants.

Each membership is independently managed.

### 3.3 Tenant Role

Represents a named collection of administrative permissions.

Roles are authorization definitions, not identity attributes.

**Attributes:**

| Attribute | Description |
|---|---|
| TenantRoleId | Unique identifier. |
| TenantId | Tenant owning the role, when tenant-defined. |
| Code | Stable role identifier. |
| Name | Human-readable role name. |
| Description | Role purpose. |
| Origin | SystemDefined or TenantDefined. |
| Status | Active or Inactive. |
| CreatedAt | Creation timestamp. |
| UpdatedAt | Last update timestamp. |

System-defined roles may be available to all Tenants under platform policy.

Tenant-defined roles belong to exactly one Tenant.

A Tenant-defined role must not be assigned in another Tenant.

### 3.4 Tenant Permission

Represents an explicit administrative capability.

Examples:

- `tenant.view`
- `tenant.settings.manage`
- `tenant.administrators.view`
- `tenant.administrators.invite`
- `tenant.administrators.manage`
- `tenant.roles.view`
- `tenant.roles.manage`
- `tenant.role-assignments.manage`
- `tenant.academies.view`
- `tenant.academies.manage`
- `tenant.academy-provisioning.create`
- `tenant.academy-provisioning.view`
- `tenant.domains.view`
- `tenant.domains.manage`
- `tenant.subscription.view`
- `tenant.billing.view`
- `tenant.billing.manage`
- `tenant.audit.view`
- `tenant.security.manage`

A permission is an authorization capability, not a commercial entitlement.

**Attributes:**

| Attribute | Description |
|---|---|
| TenantPermissionId | Unique identifier or stable catalog identifier. |
| Code | Stable permission code. |
| Name | Human-readable name. |
| Description | Capability description. |
| Category | Administrative permission category. |
| Status | Active or Inactive. |

The initial permission catalog is platform-defined.

Tenants may receive controlled role customization without inventing arbitrary permission identifiers.

### 3.5 Tenant Role Permission

Associates a Tenant Role with a Tenant Permission.

**Attributes:**

- TenantRolePermissionId
- TenantRoleId
- TenantPermissionId
- CreatedAt

A role cannot contain duplicate permission associations.

Changes to a role's permissions must be auditable.

### 3.6 Tenant Role Assignment

Represents authorization granted to a Tenant Membership through a role and an explicit scope.

**Attributes:**

| Attribute | Description |
|---|---|
| TenantRoleAssignmentId | Unique identifier. |
| TenantMembershipId | Membership receiving the assignment. |
| TenantRoleId | Assigned role. |
| ScopeType | Tenant, Academy, or Resource. |
| ScopeId | Identifier of the scope target. |
| AssignedByTenantMembershipId | Assigning administrator, when applicable. |
| Status | Assignment lifecycle state. |
| EffectiveFrom | Optional start timestamp. |
| EffectiveUntil | Optional expiration timestamp. |
| AssignedAt | Assignment timestamp. |
| RevokedAt | Revocation timestamp, when applicable. |
| RevocationReason | Reason for revocation. |

A role assignment must always have an explicit scope.

The assigned role must be valid for the membership's Tenant.

An Academy scope must reference an Academy belonging to that Tenant.

A Resource scope must identify a resource whose ownership and authorization rules can be validated by its owning module.

### 3.7 Authorization Delegation

Represents the authority granted to a Tenant administrator to assign eligible roles and scopes to other administrators.

Delegation is distinct from a role assignment.

A user may have permission to manage administrators but still be restricted from assigning certain roles or scopes.

**Attributes:**

- AuthorizationDelegationId
- TenantMembershipId
- GrantingMembershipId
- AllowedRoleIds
- AllowedScopeTypes
- AllowedScopeConstraints
- EffectiveFrom
- EffectiveUntil
- Status
- CreatedAt
- RevokedAt

Delegation must be constrained by the granting administrator's own authority and applicable Tenant policy.

### 3.8 Tenant Administrator Invitation

Represents an invitation to establish a Tenant Membership.

It is a workflow entity, not an active account or role assignment.

**Attributes:**

| Attribute | Description |
|---|---|
| TenantInvitationId | Unique identifier. |
| TenantId | Target Tenant. |
| InviteeEmail | Intended invitee contact address. |
| InvitedByMembershipId | Inviting administrator. |
| ProposedRoleAssignments | Validated initial role and scope requests. |
| TokenHash | Hash of the invitation token. |
| Status | Invitation lifecycle state. |
| ExpiresAt | Expiration timestamp. |
| AcceptedAt | Acceptance timestamp. |
| RevokedAt | Revocation timestamp. |
| CreatedAt | Creation timestamp. |

The raw invitation token must never be stored.

An accepted invitation results in an authenticated Tenant Account association and an active Tenant Membership after required verification and authorization checks.

### 3.9 Academy Administrator Provisioning Request

Represents a request from Tenant Administration IAM to invite an administrator into a specific Academy.

It does not represent an Academy account.

**Attributes:**

| Attribute | Description |
|---|---|
| AcademyProvisioningRequestId | Unique identifier. |
| TenantId | Owning Tenant. |
| AcademyId | Target Academy. |
| InviteeEmail | Intended invitee contact address. |
| RequestedAcademyRoleCode | Proposed initial Academy role. |
| InitiatedByMembershipId | Tenant administrator initiating the request. |
| Status | Provisioning workflow state. |
| IdempotencyKey | Duplicate processing protection. |
| CorrelationId | Cross-context workflow correlation. |
| ExternalRequestReference | Reference returned by Academy IAM, when available. |
| CreatedAt | Creation timestamp. |
| SubmittedAt | Submission timestamp. |
| CompletedAt | Completion timestamp, when applicable. |
| FailureCode | Sanitized failure classification, when applicable. |

Tenant Administration IAM does not create Academy credentials or local accounts.

The target Academy IAM decides whether the request is valid and how the actual Academy invitation and account are created.

### 3.10 Tenant Administrative Security Policy

Represents customer-side security settings permitted by platform policy.

Potential settings include:

- MFA requirements.
- Session lifetime.
- Password policy within supported limits.
- Invitation expiration.
- Administrative step-up authentication requirements.

**Attributes:**

- TenantSecurityPolicyId
- TenantId
- PolicyVersion
- Configuration
- Status
- UpdatedByMembershipId
- UpdatedAt

A Tenant cannot weaken mandatory platform security requirements.

## 4. Aggregate Boundaries

### 4.1 Tenant Account Aggregate

**Aggregate Root:** TenantAccount

Contains account-level administrative identity and lifecycle information.

Memberships are independently managed associations and should not be loaded as an unbounded collection within this aggregate.

### 4.2 Tenant Membership Aggregate

**Aggregate Root:** TenantMembership

Owns the lifecycle of the relationship between a Tenant Account and a Tenant.

Role assignments and membership state must be validated against the same Tenant context.

### 4.3 Tenant Role Aggregate

**Aggregate Root:** TenantRole

Owns the role definition and its permission associations.

Role changes must produce auditable events and trigger authorization cache invalidation where applicable.

### 4.4 Tenant Role Assignment Aggregate

**Aggregate Root:** TenantRoleAssignment

Owns one scoped authorization assignment and its lifecycle.

Multiple assignments may coexist for the same membership.

### 4.5 Authorization Delegation Aggregate

**Aggregate Root:** AuthorizationDelegation

Owns a specific delegation grant and its lifecycle.

A delegation must be validated whenever a privileged role assignment is created or changed.

### 4.6 Tenant Invitation Aggregate

**Aggregate Root:** TenantAdministratorInvitation

Owns invitation state, expiration, revocation, and acceptance.

Invitation acceptance must be idempotent.

### 4.7 Academy Provisioning Request Aggregate

**Aggregate Root:** AcademyProvisioningRequest

Owns the lifecycle of a request to provision an Academy administrator invitation.

It coordinates with Academy IAM through explicit integration contracts and reliable messaging.

### 4.8 Tenant Security Policy Aggregate

**Aggregate Root:** TenantSecurityPolicy

Owns configurable Tenant-level security settings subject to mandatory platform constraints.

## 5. Aggregate Invariants

### 5.1 Tenant Account

1. TenantAccountId is immutable.
2. IdentityUserId references a Tenant Administration Identity user.
3. An account cannot authenticate while Suspended or Deactivated.
4. Account suspension does not delete memberships.
5. Account deactivation preserves historical administrative records.

### 5.2 Tenant Membership

1. A membership belongs to exactly one Tenant Account.
2. A membership belongs to exactly one Tenant.
3. A membership cannot authorize a different Tenant.
4. A revoked membership cannot be reactivated without an explicit authorized process.
5. Suspending one membership does not suspend another membership belonging to the same account.
6. The final required Tenant ownership authority cannot be removed through an ordinary unapproved operation.

### 5.3 Tenant Role

1. Role codes are unique within their ownership namespace.
2. Tenant-defined roles belong to one Tenant.
3. Inactive roles cannot receive new assignments.
4. Protected system-defined roles cannot be modified by Tenant administrators.
5. Every permission association references an existing catalog permission.

### 5.4 Tenant Role Assignment

1. Every assignment belongs to one Tenant Membership.
2. Every assignment references one valid Tenant Role.
3. The role must be assignable within the membership's Tenant.
4. Every assignment has an explicit scope.
5. Academy scope must belong to the membership's Tenant.
6. Resource scope must be validated by its owning module.
7. Revoked assignments cannot authorize requests.
8. Expired assignments cannot authorize requests.
9. Assignment history must not be silently overwritten.

### 5.5 Authorization Delegation

1. Delegation belongs to one Tenant Membership.
2. The granting administrator must hold sufficient authority.
3. Delegation cannot exceed the granting administrator's own authority.
4. Expired or revoked delegation cannot authorize new assignments.
5. Delegation changes must be auditable.

### 5.6 Tenant Administrator Invitation

1. An invitation targets exactly one Tenant.
2. An invitation has a secure token hash.
3. An expired or revoked invitation cannot be accepted.
4. An invitation can be accepted only once.
5. Acceptance cannot bypass account verification.
6. Initial role assignments must be validated against inviter delegation.
7. Invitation acceptance cannot create an Academy account.

### 5.7 Academy Provisioning Request

1. Every request targets exactly one Tenant and one Academy.
2. The Academy must belong to the specified Tenant.
3. The initiator must have permission within the target Academy scope.
4. The requested Academy role must be allowed by provisioning policy.
5. A provisioning request cannot create an Academy identity directly.
6. Duplicate requests with the same idempotency identity must not create duplicate invitations.
7. Unknown remote outcomes must be reconciled before unsafe retries.
8. A provisioning request's lifecycle is independent of the resulting Academy account lifecycle.

### 5.8 Tenant Security Policy

1. A policy belongs to exactly one Tenant.
2. Policy values must comply with platform security constraints.
3. Policy changes must be versioned and audited.
4. Tenant administrators cannot disable mandatory platform controls.

## 6. Scope Model

The initial Tenant Administration scope model supports:

### Tenant Scope

The Tenant itself.

Examples:

- View Tenant settings.
- Manage eligible Tenant administrators.
- View subscription status.
- Manage permitted Tenant-level security settings.

### Academy Scope

A specific Academy belonging to the Tenant.

Examples:

- View Academy configuration.
- Initiate Academy administrator provisioning.
- Manage permitted Academy domain operations.
- View Academy operational status.

### Resource Scope

A specific resource owned by a module.

Examples:

- A specific administrative resource.
- A resource whose access is governed by an owning module's business policy.

Branch-specific scope is not part of the initial Tenant IAM scope catalog. It can be introduced when a concrete administrative requirement justifies it.

## 7. Domain Services

### 7.1 TenantAuthorizationService

Responsible for evaluating Tenant administrative authorization.

Inputs:

- TenantAccountId.
- TenantMembershipId.
- PermissionCode.
- ScopeType.
- ScopeId.
- Resource context where required.

It verifies account state, membership state, applicable assignments, role permissions, scope ownership, delegation constraints where relevant, and current authoritative lifecycle restrictions.

It does not replace business authorization policies owned by other modules.

### 7.2 TenantDelegationPolicy

Validates whether an administrator may grant a proposed role assignment or delegation.

It ensures the proposed authority does not exceed the actor's permitted delegation boundary.

### 7.3 TenantMembershipPolicy

Validates membership activation, suspension, revocation, and protected ownership constraints.

### 7.4 TenantRoleAssignmentPolicy

Validates role compatibility, scope ownership, effective dates, and delegation.

### 7.5 AcademyProvisioningPolicy

Validates the requester's authority, Tenant-to-Academy ownership, requested Academy role, and current provisioning eligibility.

### 7.6 TenantInvitationPolicy

Validates invitation issuance, expiration, acceptance, replay protection, and initial role assignment authority.

## 8. Domain Events

Initial domain events:

| Event | Meaning |
|---|---|
| TenantAccountCreated | A Tenant Account was created. |
| TenantAccountActivated | A Tenant Account became active. |
| TenantAccountSuspended | A Tenant Account was suspended. |
| TenantAccountDeactivated | A Tenant Account was deactivated. |
| TenantMembershipCreated | A Tenant Membership was created. |
| TenantMembershipActivated | A Tenant Membership became active. |
| TenantMembershipSuspended | A Tenant Membership was suspended. |
| TenantMembershipRevoked | A Tenant Membership was revoked. |
| TenantRoleCreated | A Tenant Role was created. |
| TenantRoleUpdated | A Tenant Role changed. |
| TenantRoleDeactivated | A Tenant Role was deactivated. |
| TenantRoleAssignmentCreated | A scoped role assignment was created. |
| TenantRoleAssignmentActivated | A role assignment became active. |
| TenantRoleAssignmentSuspended | A role assignment was suspended. |
| TenantRoleAssignmentRevoked | A role assignment was revoked. |
| AuthorizationDelegationGranted | Delegation was granted. |
| AuthorizationDelegationRevoked | Delegation was revoked. |
| TenantAdministratorInvitationCreated | An invitation was created. |
| TenantAdministratorInvitationAccepted | An invitation was accepted. |
| TenantAdministratorInvitationRevoked | An invitation was revoked. |
| AcademyProvisioningRequested | An Academy provisioning request was created. |
| AcademyProvisioningSubmitted | A request was submitted to Academy IAM. |
| AcademyProvisioningAccepted | Academy IAM accepted the request. |
| AcademyProvisioningRejected | Academy IAM rejected the request. |
| AcademyProvisioningFailed | Provisioning failed. |
| TenantSecurityPolicyChanged | A Tenant security policy changed. |

Events must contain identifiers and necessary metadata, not credentials or raw invitation tokens.

## 9. Integration Ownership

### 9.1 Tenancy

Tenancy owns:

- Tenant identity.
- Academy identity.
- Tenant-to-Academy ownership.
- Tenant and Academy lifecycle.
- Domain registration and verification.

Tenant IAM references these records and uses trusted contracts to validate scope ownership.

Tenant IAM must not create or modify Tenant or Academy lifecycle directly.

### 9.2 Subscription and Billing

Subscription and Billing owns:

- Plans and plan versions.
- Subscription state.
- Billing records.
- Payments and refunds.
- Commercial entitlements.

Tenant IAM consumes approved read contracts and does not own subscription state.

### 9.3 Academy IAM

Academy IAM owns:

- Academy accounts.
- Credentials.
- Local authentication.
- Academy roles and permissions.
- Academy administrator invitations.
- Account activation and suspension.

Tenant IAM sends provisioning requests to Academy IAM and tracks request outcomes.

### 9.4 Platform IAM

Platform IAM owns Cohesio operator identities and permissions.

Tenant IAM does not depend on Platform IAM accounts or reuse its authorization assignments.

Platform IAM may provide platform-level security constraints through explicit contracts, without taking ownership of Tenant authorization.

### 9.5 Audit Infrastructure

Tenant IAM emits security and administrative events to the platform audit infrastructure.

Audit infrastructure owns durable audit storage and retention enforcement.

Tenant IAM remains responsible for producing accurate actor and scope information.

## 10. Persistence Considerations

Tenant Administration IAM data belongs in the Control Plane database.

Suggested logical tables:

- TenantAccounts
- TenantMemberships
- TenantRoles
- TenantPermissions
- TenantRolePermissions
- TenantRoleAssignments
- AuthorizationDelegations
- TenantAdministratorInvitations
- AcademyProvisioningRequests
- TenantSecurityPolicies

ASP.NET Core Identity persistence tables remain part of the Tenant Administration identity infrastructure.

Identity user records and TenantAccount domain records are related through a stable identifier.

The domain model must not expose ASP.NET Core Identity entities directly.

Academy users, credentials, and role assignments must never be persisted in these Tenant IAM tables as their source of truth.

## 11. Concurrency and Reliability

- Role assignment changes must prevent conflicting concurrent updates.
- Membership revocation must invalidate relevant authorization state.
- Role permission changes must invalidate affected authorization caches.
- Invitation acceptance must be idempotent.
- Academy provisioning must use Outbox/Inbox integration.
- Duplicate messages must not create duplicate Academy invitations.
- Unknown remote outcomes must be reconciled.
- Audit events must be durably recorded.
- Cross-database distributed ACID transactions must not be assumed.

## 12. Security Considerations

- Tenant isolation is mandatory.
- Scope identifiers supplied by clients are untrusted.
- All privileged operations require server-side authorization.
- Delegation must prevent privilege escalation.
- Invitation tokens must be random, time-limited, single-purpose, and stored as hashes.
- No credentials or secrets may appear in domain events.
- Academy access must not be inferred from Tenant administrative membership.
- Platform operator access must not be inferred from Tenant administrator status.
- Account and membership state must be evaluated independently.
- Authorization failures must fail closed.

## 13. Open Domain Decisions

1. Whether Tenant Owner is represented as an ownership record separate from role assignments.
2. Whether ownership transfer requires approval from another authorized owner.
3. Whether a Tenant Account may be linked to multiple customer Tenants without a separate account-linking process.
4. Whether custom Tenant roles are included in the first implementation.
5. Whether a Tenant can define security policies beyond platform defaults.
6. Whether role assignments can require dual approval.
7. Whether resource-scoped Tenant assignments are required in the initial release.
8. Whether Tenant Membership and Tenant Account use separate invitation and activation workflows.
9. Whether an administrator may hold multiple Tenant roles at the same scope.
10. How long revoked membership and role assignment records must be retained.

## 14. Related Documents

- `docs/02-requirements/modules/tenant-iam-srs/current/tenant-iam-srs.md`
- `docs/03-architecture/iam-module-boundaries.md`
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/05-domain/tenancy-domain-model.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/04-architecture-decisions/ADR-0006-three-identity-contexts.md`
- `docs/04-architecture-decisions/ADR-0007-scoped-role-assignments.md`
