# Tenant Administration IAM — Authorization Catalog

**Document ID:** COH-SEC-TENANT-IAM-AUTHORIZATION  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the initial authorization catalog for Tenant Administration IAM.

It establishes:

- Stable permission identifiers.
- Initial built-in administrative roles.
- Role-to-permission mappings.
- Supported authorization scopes.
- Scope evaluation rules.
- Delegation restrictions.
- Privileged operation requirements.
- Authorization ownership boundaries.

The catalog is intended to be the authoritative reference for initial Tenant IAM authorization implementation.

It does not replace runtime membership, scope, lifecycle, or resource ownership validation.

---

## 2. Authorization Principles

Tenant IAM SHALL follow these principles:

1. Permissions represent capabilities, not job titles.
2. Roles are collections of permissions.
3. Role assignments grant permissions only within their assigned scope.
4. Tenant Membership is required before any Tenant administrative permission can be exercised.
5. A Tenant Account does not receive permissions merely by authenticating.
6. Tenant roles MUST remain separate from Platform IAM and Academy IAM roles.
7. Authorization MUST be evaluated server-side.
8. Unknown permissions and unsupported scopes MUST be denied.
9. Delegation MUST NOT exceed the delegator's authority.
10. Commercial entitlements MUST NOT be treated as authorization permissions.
11. Resource-owning modules remain responsible for resource-specific business authorization.
12. Privileged changes MUST be audited.

---

## 3. Authorization Model

The effective authorization decision is based on:

- Authenticated Tenant Account.
- Active Tenant Membership.
- Active Role Assignment.
- Role.
- Role permissions.
- Assignment scope.
- Assignment validity period.
- Tenant and Academy lifecycle.
- Delegation and administrative policy.
- Resource ownership where applicable.

Conceptually:

`TenantAuthorization = Identity + Membership + Assignment + Permission + Scope + Policy`

No single property or token claim is sufficient to establish authorization.

---

## 4. Scope Model

### 4.1 Tenant Scope

A Tenant-scoped assignment applies to permitted operations over one Tenant.

Example:

`TenantId = T-100`

It does not automatically grant every possible operation against every Academy or resource.

The permission definition MUST explicitly allow Tenant scope.

### 4.2 Academy Scope

An Academy-scoped assignment applies to one Academy belonging to the Tenant.

Example:

`TenantId = T-100`
`AcademyId = A-200`

The system MUST validate Academy ownership through Tenancy.

An Academy-scoped assignment MUST NOT authorize operations against another Academy.

### 4.3 Resource Scope

A Resource-scoped assignment applies to an explicitly identified resource.

Example:

`TenantId = T-100`
`ResourceType = AdministrativeDocument`
`ResourceId = R-300`

The module owning the resource MUST validate resource existence, ownership, and resource-specific policies.

Tenant IAM MUST NOT infer resource ownership from identifiers alone.

### 4.4 Deferred Scope

Branch scope is not included in the initial Tenant IAM authorization catalog.

If Branch-scoped Tenant administration becomes necessary, it requires an explicit extension to the scope model, permission catalog, and authorization tests.

---

## 5. Permission Naming Convention

Permission identifiers use the format:

`{context}.{resource}.{action}`

Examples:

- `tenant.profile.read`
- `tenant.members.invite`
- `tenant.roles.assign`
- `tenant.academies.provision`
- `tenant.billing.read`
- `tenant.audit.read`

Identifiers MUST:

- Be lowercase.
- Use stable resource and action names.
- Remain independent of UI labels.
- Be unique within Tenant IAM.
- Never be reused for a different capability.
- Be versioned through controlled catalog changes.

Permission descriptions MAY change without changing the identifier, provided the authorization meaning remains compatible.

A semantic change requires a reviewed catalog update.

---

## 6. Permission Catalog

### 6.1 Tenant Profile

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.profile.read` | View Tenant administrative profile | Tenant |
| `tenant.profile.update` | Update permitted Tenant profile information | Tenant |

### 6.2 Tenant Membership Administration

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.members.read` | View Tenant memberships | Tenant |
| `tenant.members.invite` | Invite administrators to a Tenant | Tenant |
| `tenant.members.activate` | Activate eligible memberships | Tenant |
| `tenant.members.suspend` | Suspend memberships | Tenant |
| `tenant.members.revoke` | Revoke memberships | Tenant |
| `tenant.members.manage` | Perform permitted membership administration | Tenant |

`tenant.members.manage` MUST NOT implicitly bypass ownership protections or privileged approval requirements.

### 6.3 Role Administration

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.roles.read` | View Tenant roles and permissions | Tenant |
| `tenant.roles.assign` | Assign permitted Tenant roles | Tenant, Academy |
| `tenant.roles.revoke` | Revoke role assignments | Tenant, Academy |
| `tenant.roles.manage` | Manage permitted custom Tenant roles | Tenant |

Custom Tenant roles are a future capability unless explicitly approved for the initial release.

Built-in roles and their protected permissions MUST NOT be modified through ordinary role administration.

### 6.4 Delegation

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.delegations.read` | View administrative delegations | Tenant |
| `tenant.delegations.create` | Create permitted delegations | Tenant |
| `tenant.delegations.revoke` | Revoke delegations | Tenant |
| `tenant.delegations.manage` | Manage permitted delegation lifecycle | Tenant |

Delegation permissions do not grant unlimited authority to create assignments.

Every delegation operation MUST validate the delegator's own effective authority.

### 6.5 Academy Administration

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.academies.read` | View Academies belonging to the Tenant | Tenant |
| `tenant.academies.provision` | Request Academy provisioning through Tenancy | Tenant |
| `tenant.academies.manage` | Perform permitted Tenant-level Academy administration | Tenant |
| `tenant.academies.settings.read` | View permitted Academy administrative settings | Academy |
| `tenant.academies.settings.update` | Update permitted Academy administrative settings | Academy |
| `tenant.academies.administrators.read` | View Academy administrator provisioning status | Academy |
| `tenant.academies.administrators.invite` | Request an Academy administrator invitation | Academy |

`tenant.academies.provision` is subject to Subscription and Billing entitlements and Tenancy provisioning policies.

`tenant.academies.administrators.invite` authorizes a request to Academy IAM. It does not authorize Tenant IAM to create an Academy account or assign an Academy role.

`tenant.academies.manage` MUST NOT override Tenancy lifecycle ownership.

### 6.6 Billing and Subscription

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.billing.read` | View Tenant subscription and billing information | Tenant |
| `tenant.billing.manage` | Perform permitted Tenant billing administration | Tenant |
| `tenant.billing.payment-methods.manage` | Manage permitted payment methods | Tenant |
| `tenant.billing.invoices.read` | View Tenant invoices | Tenant |

Billing permissions do not authorize changing subscription plans or performing payment operations unless the corresponding Subscription and Billing contract explicitly permits the action.

### 6.7 Security Administration

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.security.read` | View Tenant security settings | Tenant |
| `tenant.security.manage` | Manage permitted Tenant security policies | Tenant |
| `tenant.security.sessions.read` | View permitted administrative session information | Tenant |
| `tenant.security.sessions.revoke` | Revoke permitted Tenant administrative sessions | Tenant |
| `tenant.security.recovery.manage` | Perform authorized administrative recovery operations | Tenant |

Security recovery MUST follow stronger authentication and approval policies.

### 6.8 Audit

| Permission ID | Description | Allowed scope |
|---|---|---|
| `tenant.audit.read` | View Tenant administrative audit records | Tenant |
| `tenant.audit.export` | Export permitted Tenant audit records | Tenant |

Audit permissions MUST NOT grant the ability to alter or delete audit history.

### 6.9 Ownership

Ownership operations are protected capabilities.

They are intentionally excluded from ordinary built-in role permissions.

The following identifiers are reserved for a future protected ownership model:

- `tenant.ownership.read`
- `tenant.ownership.transfer`
- `tenant.ownership.recovery`

These permissions MUST NOT be assigned through ordinary Tenant role administration until the ownership model and its approval policy are formally approved.

---

## 7. Initial Built-In Roles

The initial role catalog uses predefined system-managed roles.

| Role Code | Display Name | Intended responsibility |
|---|---|---|
| `tenant_owner` | Tenant Owner | Protected Tenant ownership and high-level governance |
| `tenant_administrator` | Tenant Administrator | General Tenant administration |
| `tenant_security_administrator` | Security Administrator | Tenant security configuration and access governance |
| `tenant_user_administrator` | User Administrator | Membership and role assignment administration |
| `tenant_billing_administrator` | Billing Administrator | Subscription and billing administration |
| `academy_administrator_coordinator` | Academy Administrator Coordinator | Academy administration coordination and administrator provisioning |
| `tenant_auditor` | Tenant Auditor | Read-only administrative audit and reporting |

Role codes MUST remain stable.

Display names MAY be localized or changed without changing role identity.

---

## 8. Initial Role-Permission Matrix

The matrix below defines the proposed initial permission assignments.

`✓` means the role includes the permission, subject to its assigned scope and applicable policies.

| Permission | Owner* | Tenant Admin | Security Admin | User Admin | Billing Admin | Academy Coordinator | Auditor |
|---|---:|---:|---:|---:|---:|---:|---:|
| `tenant.profile.read` | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `tenant.profile.update` | ✓ | ✓ | — | — | — | — | — |
| `tenant.members.read` | ✓ | ✓ | ✓ | ✓ | — | — | ✓ |
| `tenant.members.invite` | ✓ | ✓ | — | ✓ | — | — | — |
| `tenant.members.activate` | ✓ | ✓ | — | ✓ | — | — | — |
| `tenant.members.suspend` | ✓ | ✓ | ✓ | ✓ | — | — | — |
| `tenant.members.revoke` | ✓ | ✓ | — | ✓ | — | — | — |
| `tenant.members.manage` | ✓ | ✓ | — | ✓ | — | — | — |
| `tenant.roles.read` | ✓ | ✓ | ✓ | ✓ | — | — | ✓ |
| `tenant.roles.assign` | ✓ | ✓ | ✓ | ✓ | — | — | — |
| `tenant.roles.revoke` | ✓ | ✓ | ✓ | ✓ | — | — | — |
| `tenant.roles.manage` | — | — | — | — | — | — | — |
| `tenant.delegations.read` | ✓ | ✓ | ✓ | ✓ | — | — | ✓ |
| `tenant.delegations.create` | ✓ | ✓ | — | ✓ | — | — | — |
| `tenant.delegations.revoke` | ✓ | ✓ | ✓ | ✓ | — | — | — |
| `tenant.delegations.manage` | ✓ | ✓ | — | ✓ | — | — | — |
| `tenant.academies.read` | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `tenant.academies.provision` | ✓ | ✓ | — | — | — | ✓ | — |
| `tenant.academies.manage` | ✓ | ✓ | — | — | — | ✓ | — |
| `tenant.academies.settings.read` | ✓ | ✓ | — | — | — | ✓ | ✓ |
| `tenant.academies.settings.update` | ✓ | ✓ | — | — | — | ✓ | — |
| `tenant.academies.administrators.read` | ✓ | ✓ | ✓ | ✓ | — | ✓ | ✓ |
| `tenant.academies.administrators.invite` | ✓ | ✓ | — | — | — | ✓ | — |
| `tenant.billing.read` | ✓ | ✓ | — | — | ✓ | — | ✓ |
| `tenant.billing.manage` | ✓ | — | — | — | ✓ | — | — |
| `tenant.billing.payment-methods.manage` | ✓ | — | — | — | ✓ | — | — |
| `tenant.billing.invoices.read` | ✓ | ✓ | — | — | ✓ | — | ✓ |
| `tenant.security.read` | ✓ | ✓ | ✓ | — | — | — | ✓ |
| `tenant.security.manage` | ✓ | — | ✓ | — | — | — | — |
| `tenant.security.sessions.read` | ✓ | ✓ | ✓ | — | — | — | — |
| `tenant.security.sessions.revoke` | ✓ | — | ✓ | — | — | — | — |
| `tenant.security.recovery.manage` | ✓ | — | ✓ | — | — | — | — |
| `tenant.audit.read` | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `tenant.audit.export` | ✓ | ✓ | ✓ | — | — | — | ✓ |

*Tenant Owner is a protected ownership concept, not an ordinary assignable role. The matrix describes intended operational capabilities, not permission to transfer ownership or bypass ownership safeguards.

The final built-in role matrix MUST be reconciled with the approved Tenant ownership model and security policies before implementation.

---

## 9. Role Scope Assignment Rules

Roles do not define their own scope automatically.

The Role Assignment defines the effective scope.

Examples:

### 9.1 Tenant Administrator

A Tenant Administrator may receive:

- One Tenant-scoped assignment for Tenant administration.
- One Academy-scoped assignment for a specific Academy.

The effective permission is limited to the assignment scope and permission catalog.

### 9.2 Academy Administrator Coordinator

The coordinator may receive an Academy-scoped assignment for each Academy they coordinate.

They may request administrator invitations only for those Academies.

They do not automatically gain Academy-local account or academic administration privileges.

### 9.3 Billing Administrator

The Billing Administrator receives Tenant-scoped billing permissions.

They do not automatically gain membership, Academy, or security administration capabilities.

### 9.4 Tenant Auditor

The Tenant Auditor receives read-only administrative permissions.

They MUST NOT receive mutation, delegation, role assignment, billing management, or security recovery permissions.

---

## 10. Delegation Rules

Delegation is a separate authorization capability.

A role assignment MUST NOT automatically imply authority to delegate all permissions included in that role.

The delegation evaluator MUST validate:

1. Delegator identity.
2. Active Tenant Membership.
3. Effective permission to delegate.
4. Delegated role.
5. Delegated permission set.
6. Target scope.
7. Delegation validity period.
8. Delegator's own scope.
9. Tenant security policy.
10. Protected role restrictions.

A delegation MUST NOT:

- Grant a permission the delegator does not possess and cannot delegate.
- Expand the delegator's scope.
- Assign protected ownership authority.
- Bypass approval requirements.
- Continue after expiration or revocation.

The system SHOULD support explicit allowlists of delegable roles and scopes.

---

## 11. Protected Administrative Operations

The following operations require additional controls beyond an ordinary permission check:

| Operation | Required control |
|---|---|
| Tenant ownership transfer | Protected ownership workflow and audit |
| Assign privileged roles | Delegation validation and possible approval |
| Modify security policy | Security Administrator authority and audit |
| Revoke protected administrator | Last-owner and recovery safeguards |
| Administrator recovery | Strong verification and audit |
| Academy administrator provisioning | Tenant authorization plus Academy IAM validation |
| Change billing ownership or payer | Subscription and Billing contract plus authorization |
| Export audit records | Explicit export permission and audit |

The exact dual-approval and step-up authentication requirements remain security policy decisions.

---

## 12. Authorization Decision Algorithm

The application authorization pipeline SHOULD follow this sequence:

1. Authenticate using Tenant IAM.
2. Resolve the Tenant Account.
3. Resolve the requested Tenant context.
4. Verify the Tenant Account is active.
5. Resolve the Tenant Membership.
6. Verify membership is active.
7. Resolve applicable role assignments.
8. Verify assignment lifecycle and validity period.
9. Resolve the required permission.
10. Verify that the assignment scope covers the requested operation.
11. Validate Tenant and Academy lifecycle restrictions.
12. Validate Academy ownership where applicable.
13. Delegate resource ownership and business policy checks to the owning module.
14. Apply additional approval or step-up requirements.
15. Allow or deny the operation.
16. Record security-relevant decisions.

If any mandatory step cannot be completed, the decision MUST be deny.

### 12.1 Scope Matching

A scope matches only when its identity and hierarchy are verified.

A Tenant-level assignment MAY authorize an Academy operation only if:

- The permission explicitly allows Tenant scope for that operation.
- The Academy belongs to that Tenant.
- The operation is permitted by the Tenant-level policy.

An Academy-level assignment MUST NOT authorize Tenant-wide operations.

A Resource-level assignment MUST NOT authorize sibling resources or unrelated resource types.

---

## 13. Permission and Entitlement Separation

Permissions and commercial entitlements serve different purposes.

### Permission

Determines whether an administrator is authorized to perform an action.

Example:

`tenant.academies.provision`

### Entitlement

Determines whether the Tenant's subscription allows a feature or capacity.

Example:

`academy.max-count = 5`

An operation may require both.

Conceptually:

`OperationAllowed = Authorized AND CommerciallyEligible AND LifecycleEligible`

A permission MUST NOT override a commercial restriction.

An entitlement MUST NOT grant administrative permission.

Subscription and Billing remains authoritative for entitlements.

---

## 14. Role Catalog Management

The initial release SHOULD use system-managed built-in roles.

Built-in role definitions MUST be version-controlled and seeded through controlled application migrations or initialization.

Runtime role changes MUST NOT silently modify built-in permission sets.

Custom roles are deferred until:

- Role composition rules are defined.
- Permission compatibility is established.
- Privileged permission restrictions are implemented.
- Delegation rules support custom roles.
- Audit and versioning are defined.
- Administrative usability is addressed.

Role and permission changes MUST be auditable.

---

## 15. Authorization Cache Requirements

Authorization caches MAY improve performance, but they MUST NOT become authoritative.

The implementation MUST define:

- Cache key structure.
- Tenant and membership identity.
- Assignment version or invalidation strategy.
- Maximum freshness interval.
- Invalidation after membership changes.
- Invalidation after role changes.
- Invalidation after delegation changes.
- Behavior when invalidation fails.
- High-risk operation revalidation.

Expired assignments MUST be rejected based on current time even if a background lifecycle process has not updated their stored status.

High-impact operations SHOULD revalidate authoritative state.

---

## 16. Audit Requirements

The following authorization events MUST be auditable:

- Role assignment created.
- Role assignment activated.
- Role assignment suspended.
- Role assignment revoked.
- Role assignment expired.
- Delegation created.
- Delegation revoked.
- Delegation expired.
- Privileged role assignment attempted.
- Privileged role assignment denied.
- Protected operation approved or rejected.
- Authorization policy changed.
- Built-in role definition changed.

Audit events SHOULD include:

- Actor account.
- Tenant.
- Membership.
- Role.
- Permission where applicable.
- Scope type and identifier.
- Target.
- Outcome.
- Timestamp.
- Correlation identifier.
- Reason or approval reference.

Sensitive credentials and tokens MUST NOT be included.

---

## 17. API and Application Enforcement

Permission identifiers MUST be referenced consistently by:

- Application authorization requirements.
- Authorization handlers.
- API endpoint policies.
- Administrative UI capability metadata.
- Audit events.
- Tests.
- Documentation.

The API MUST NOT accept a permission identifier from a client and treat it as proof of authorization.

The application MUST derive the required permission from the operation being performed.

The owning module MUST enforce its resource-level business policies even when the calling Tenant administrator has a valid Tenant IAM permission.

---

## 18. Testing Requirements

Authorization tests MUST cover:

### Membership

- No membership.
- Pending membership.
- Active membership.
- Suspended membership.
- Revoked membership.

### Assignments

- No assignment.
- Active assignment.
- Suspended assignment.
- Revoked assignment.
- Expired assignment.
- Assignment not yet valid.
- Multiple assignments.
- Duplicate assignment attempts.

### Scope

- Correct Tenant scope.
- Incorrect Tenant scope.
- Correct Academy scope.
- Academy owned by another Tenant.
- Resource owned by another Academy.
- Resource owned by another Tenant.
- Unsupported Branch scope.
- Unknown scope type.

### Roles and Permissions

- Expected role permissions.
- Missing permission.
- Read-only role mutation denial.
- Protected role assignment denial.
- Custom role restrictions.
- Unknown permission denial.

### Delegation

- Valid delegation.
- Expired delegation.
- Revoked delegation.
- Out-of-scope role.
- Out-of-scope target.
- Delegator with insufficient authority.
- Delegation replay.

### Commercial Eligibility

- Authorized and entitled operation.
- Authorized but not entitled operation.
- Entitled but unauthorized operation.
- Commercial dependency unavailable.

### Cache and Concurrency

- Revocation during concurrent requests.
- Membership suspension.
- Role assignment expiration.
- Failed invalidation.
- Stale cached authorization.
- Concurrent privileged assignments.

All security-sensitive authorization rules MUST have negative tests.

---

## 19. Open Decisions

The following decisions remain open:

1. Whether the Tenant Owner is represented by a protected ownership aggregate or a dedicated protected role.
2. Whether Tenant-level administrators receive Academy-wide permissions by default.
3. Whether custom Tenant roles are required in the first release.
4. Whether privileged role assignments require dual approval.
5. Which built-in roles require mandatory MFA.
6. Whether some read permissions should be independently assignable.
7. Whether Tenant Auditor access includes personal information in administrative records.
8. Exact authorization cache freshness guarantees.
9. Whether role assignment history requires immutable version snapshots.
10. Whether Tenant ownership transfer requires platform-assisted recovery.

These decisions MUST be resolved before the corresponding capabilities are implemented.

---

## 20. Related Documents

- Tenant Administration IAM SRS.
- Tenant IAM Domain Model.
- Tenant IAM Lifecycle.
- Tenant IAM Architecture.
- Tenant IAM Integration Contracts.
- Tenant IAM Security Model.
- ADR-0019: Tenant Administration Identity Boundary.
- ADR-0020: Tenant Membership and Scoped Administration.
- Platform IAM Authorization Catalog.
- Authorization Model.
- Tenancy Domain Model.
- Subscription and Billing Domain Model.

---

## 21. Acceptance Criteria

The authorization catalog is ready for implementation when:

- Permission identifiers are stable and documented.
- Initial built-in roles are defined.
- Role-to-permission mappings are explicit.
- Scope rules are defined.
- Delegation restrictions are explicit.
- Protected operations are identified.
- Permission and entitlement boundaries are preserved.
- Cache behavior is constrained.
- Audit requirements are defined.
- Negative authorization tests are specified.
- Open ownership and approval decisions are tracked.
