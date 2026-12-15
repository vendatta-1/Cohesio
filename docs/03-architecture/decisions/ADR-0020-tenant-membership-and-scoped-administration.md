# ADR-0020: Tenant Membership and Scoped Administration

**Status:** Accepted  
**Date:** 2026-12-13  
**Decision Owners:** Cohesio Architecture  
**Decision Scope:** Tenant Administration Authorization  
**Related Modules:** Tenant Administration IAM, Tenancy, Subscription and Billing, Academy IAM

---

## 1. Context

Cohesio supports Tenants that may own multiple independent Academies.

A Tenant administrator needs to manage the Tenant and, where authorized, its Academies.

However, not every administrator should automatically receive unrestricted access to every administrative operation.

The authorization model must distinguish:

- An authenticated Tenant Account.
- Its relationship with a specific Tenant.
- Its assigned administrative roles.
- The scope within which each role is effective.
- The permissions associated with those roles.
- The authority to delegate administrative responsibilities.

A simple global `TenantAccount.Role` property cannot represent these requirements safely.

The design must also support membership lifecycle changes without deleting the underlying identity account.

---

## 2. Decision Drivers

The model must provide:

1. Explicit Tenant membership.
2. Scoped administrative authority.
3. Multiple role assignments where justified.
4. Permission-based authorization.
5. Controlled delegation.
6. Independent membership and account lifecycle.
7. Isolation between different Tenants.
8. Isolation between Academies.
9. Auditable privilege changes.
10. Future extensibility without introducing a global role model.

---

## 3. Decision

Cohesio SHALL use explicit Tenant Membership and scoped Role Assignments for Tenant Administration IAM.

A Tenant Account SHALL NOT receive administrative authority merely because it exists or has authenticated successfully.

Administrative authority requires an active Tenant Membership and a valid Role Assignment.

---

## 4. Tenant Account and Tenant Membership

### 4.1 Tenant Account

`TenantAccount` represents the authenticated administrative identity.

It is associated with the Tenant IAM Identity infrastructure.

It owns no Tenant or Academy business data.

### 4.2 Tenant Membership

`TenantMembership` represents the relationship between a Tenant Account and a Tenant.

Conceptual attributes:

- `Id`
- `TenantAccountId`
- `TenantId`
- `Status`
- `JoinedAtUtc`
- `ActivatedAtUtc`
- `SuspendedAtUtc`
- `RevokedAtUtc`
- `CreatedAtUtc`
- `CreatedBy`

A Tenant Membership MUST belong to exactly one Tenant Account and one Tenant.

A Tenant Account MAY have multiple Tenant Memberships if the product's multi-Tenant account capability is enabled.

A Tenant MUST NOT have duplicate active memberships for the same Tenant Account.

### 4.3 Membership Lifecycle

The initial lifecycle is:

- Pending
- Active
- Suspended
- Revoked

Only Active memberships may authorize ordinary Tenant administration.

A suspended or revoked membership MUST NOT authorize Tenant operations.

Suspending a membership MUST NOT suspend the Tenant Account's memberships in other Tenants.

Revoking a membership MUST NOT delete the Tenant Account or historical audit records.

---

## 5. Scoped Role Assignments

### 5.1 Role Assignment

Administrative roles SHALL be assigned through explicit `TenantRoleAssignment` records.

Conceptual attributes:

- `Id`
- `TenantMembershipId`
- `TenantRoleId`
- `ScopeType`
- `ScopeId`
- `Status`
- `ValidFromUtc`
- `ValidUntilUtc`
- `AssignedBy`
- `AssignedAtUtc`
- `RevokedBy`
- `RevokedAtUtc`

A role assignment MUST reference an existing Tenant Membership.

A role assignment MUST belong to the same Tenant as its membership.

A role assignment MUST NOT grant authority outside its declared scope.

### 5.2 Supported Initial Scopes

The initial Tenant IAM scope types are:

| Scope | Meaning |
|---|---|
| Tenant | Administrative authority over permitted Tenant-level operations |
| Academy | Administrative authority over permitted operations in one Academy |
| Resource | Administrative authority over an explicitly identified resource |

Branch scope is deferred for Tenant IAM.

Resource-level authorization MUST be enforced by the module that owns the resource.

### 5.3 Scope Validation

For every Academy-scoped assignment:

- The Academy MUST belong to the Tenant associated with the membership.
- The relationship MUST be validated against Tenancy.
- A caller-supplied Academy identifier MUST NOT establish ownership.
- An Academy ownership change MUST trigger reassessment of affected assignments.

For Resource-scoped assignments:

- The owning module MUST validate the resource.
- The resource MUST belong to the authorized Tenant or Academy context.
- Tenant IAM MUST NOT infer resource ownership from identifiers alone.

### 5.4 Multiple Assignments

A membership MAY have multiple role assignments.

For example:

- Tenant-level Billing Administrator.
- Academy-level Academic Administrator for Academy A.
- Academy-level Read-Only Administrator for Academy B.

Effective permissions are determined by valid assignments, scope, membership state, and authorization policies.

Conflicting permissions MUST be resolved through explicit authorization rules rather than implicit role precedence.

A role assignment MUST NOT silently override another assignment.

---

## 6. Roles and Permissions

A `TenantRole` is a named collection of permissions.

A `TenantPermission` represents one specific administrative capability.

Examples:

- `tenant.profile.read`
- `tenant.profile.update`
- `tenant.members.read`
- `tenant.members.invite`
- `tenant.members.manage`
- `tenant.roles.read`
- `tenant.roles.assign`
- `tenant.delegations.manage`
- `tenant.academies.read`
- `tenant.academies.provision`
- `tenant.academies.manage`
- `tenant.billing.read`
- `tenant.billing.manage`
- `tenant.security.manage`
- `tenant.audit.read`

Permission identifiers MUST be stable and independent of display names.

A role MUST NOT be interpreted as a permission without evaluating its permission assignments and effective scope.

Commercial entitlements from Subscription and Billing MUST NOT be treated as authorization permissions.

---

## 7. Delegation

Tenant administrators MAY delegate administrative authority only within their own effective authority.

`AuthorizationDelegation` records the authority to assign specified roles within permitted scopes.

A delegation MUST define:

- Delegator.
- Delegatee or eligible recipient.
- Allowed roles.
- Allowed scopes.
- Validity period.
- Lifecycle state.
- Creation and revocation audit information.

A delegator MUST NOT:

- Assign a role they are not authorized to delegate.
- Assign a broader scope than permitted.
- Extend a delegation beyond its allowed validity.
- Grant permissions outside the delegated authority.
- Delegate authority to bypass Tenant lifecycle or security restrictions.

The authorization system MUST validate delegation at the time of assignment.

Revoking a delegation prevents future assignments under that delegation.

Existing assignments require explicit evaluation and MUST NOT be silently assumed revoked unless policy specifies that behavior.

---

## 8. Tenant Ownership and Protected Administration

Tenant ownership is distinct from ordinary administrative roles.

The Tenant ownership model MUST protect critical ownership operations.

The initial implementation MUST enforce these safeguards:

1. A Tenant MUST NOT accidentally lose its last authorized owner or equivalent protected administrator.
2. Ownership transfer MUST be explicit and auditable.
3. Ownership transfer MUST verify the incoming owner's eligibility.
4. Critical ownership changes MUST require stronger authorization than ordinary membership updates.
5. The system MUST prevent an administrator from granting themselves ownership through ordinary role assignment.
6. Tenant suspension or account suspension MUST NOT silently transfer ownership.

Whether ownership is represented by a dedicated ownership record or a protected role remains an explicit domain modeling decision.

Ordinary `TenantRoleAssignment` MUST NOT be assumed to provide all ownership guarantees.

---

## 9. Authorization Evaluation

Every protected Tenant administration request MUST evaluate:

1. Authentication under Tenant IAM.
2. Tenant Account lifecycle.
3. Requested Tenant context.
4. Active Tenant Membership.
5. Membership lifecycle.
6. Applicable Role Assignments.
7. Assignment lifecycle and validity period.
8. Required permission.
9. Scope compatibility.
10. Tenant and Academy lifecycle restrictions.
11. Applicable security and delegation policies.

The authorization system MUST fail closed if required authoritative information cannot be established.

A valid JWT alone MUST NOT be sufficient to authorize a Tenant operation.

### 9.1 Tenant-Scoped Operation

A Tenant-scoped operation requires a valid assignment whose scope covers the Tenant and whose permissions include the required capability.

### 9.2 Academy-Scoped Operation

An Academy-scoped operation additionally requires:

- Academy ownership validation through Tenancy.
- A role assignment covering the target Academy, or an explicitly permitted Tenant-level assignment.
- The required permission.
- An eligible Academy lifecycle state.

Tenant-level authority MUST NOT automatically grant every Academy capability. The permission catalog determines which operations may be exercised at Tenant scope.

### 9.3 Resource-Scoped Operation

Resource-scoped operations require the owning module to validate:

- Resource existence.
- Resource ownership.
- Resource-to-Academy or Tenant relationship.
- Required permission.
- Any resource-specific business policies.

Tenant IAM provides the administrative identity and permission context; the owning module remains authoritative for resource-level rules.

---

## 10. Cross-Tenant Isolation

Tenant IAM MUST enforce isolation between Tenants.

A role assignment in Tenant A MUST NOT grant authority in Tenant B.

A Tenant Membership in Tenant A MUST NOT be treated as evidence of membership in Tenant B.

The system MUST NOT infer authorization from:

- Matching email addresses.
- Matching display names.
- Shared Academy names.
- Similar Tenant identifiers.
- Previous membership in another Tenant.

Any future cross-Tenant administrative capability MUST be introduced through an explicit, separately authorized business relationship.

---

## 11. Lifecycle and Revocation

Membership and role assignment lifecycle MUST be independently enforced.

Examples:

- Suspending a Tenant Account prevents authentication and protected access through that account.
- Suspending a Tenant Membership prevents access to that Tenant without necessarily affecting other memberships.
- Revoking a role assignment removes the authority granted by that assignment.
- Expiring a role assignment removes its effective authority even if a background expiry job has not yet executed.
- Suspending a Tenant or Academy may restrict operations without rewriting membership history.

Authorization MUST evaluate validity periods at request time.

Background jobs are responsible for lifecycle housekeeping, not for making expired authority safe to ignore.

Membership and assignment changes MUST invalidate or appropriately refresh authorization caches.

---

## 12. Audit Requirements

The following actions MUST be auditable:

- Tenant Membership creation and activation.
- Membership suspension and revocation.
- Role assignment creation and changes.
- Role assignment suspension and revocation.
- Delegation creation and modification.
- Delegation revocation and expiration.
- Ownership transfer.
- Denied privileged administrative actions.
- Changes to Tenant security policy.

Audit events MUST identify the actor, target, Tenant, scope, action, outcome, and timestamp where available.

Sensitive authentication information MUST NOT be recorded.

---

## 13. Consequences

### 13.1 Positive Consequences

- Explicit and explainable administrative authority.
- Fine-grained control across multiple Academies.
- Reduced risk of privilege escalation.
- Independent membership lifecycle.
- Auditable role assignment and delegation.
- Clear distinction between Tenant-level and Academy-level authority.
- Extensibility for future Branch scope.

### 13.2 Negative Consequences

- Authorization evaluation is more complex than a single role property.
- More persistence records and lifecycle rules are required.
- Scope validation introduces dependencies on Tenancy and resource-owning modules.
- Cache invalidation must be designed carefully.
- Administrative interfaces must explain the scope of each assignment clearly.

These costs are accepted to preserve Tenant isolation and least-privilege administration.

---

## 14. Rejected Alternatives

### 14.1 Global Tenant Account Role

Rejected because one global role cannot represent different responsibilities across multiple Tenants and Academies.

### 14.2 Tenant-Wide Administrator Access by Default

Rejected because Tenant membership alone should not grant unrestricted control over every administrative capability.

### 14.3 Academy Role Reuse

Rejected because Tenant IAM and Academy IAM are separate authorization contexts with independent role catalogs.

### 14.4 Permission Checks Based Only on JWT Claims

Rejected because role assignments, memberships, and lifecycle states may change after token issuance.

### 14.5 Implicit Cross-Tenant Access

Rejected because matching identity information or membership in one Tenant must not grant access to another Tenant.

---

## 15. Implementation Constraints

The implementation MUST:

1. Persist Tenant Membership independently from Tenant Account.
2. Persist Role Assignments independently from Tenant Membership.
3. Enforce uniqueness of Tenant Account membership per Tenant.
4. Validate scope ownership against Tenancy.
5. Validate resource ownership through the owning module.
6. Enforce assignment validity at request time.
7. Implement delegation checks during role assignment.
8. Protect Tenant ownership operations.
9. Audit privileged authorization changes.
10. Invalidate affected authorization caches.
11. Deny access when required authorization state cannot be established.
12. Keep Tenant IAM roles and permissions separate from Platform IAM and Academy IAM.

---

## 16. Related Decisions and Documents

- ADR-0004: Authorization Foundation.
- ADR-0006: Three Identity Contexts.
- ADR-0007: Scoped Role Assignments.
- ADR-0019: Tenant Administration Identity Boundary.
- Tenant Administration IAM SRS.
- Tenant IAM Domain Model.
- Tenant IAM Lifecycle.
- Tenant IAM Authorization Catalog.
- Tenant IAM Security Model.
- Tenancy Domain Model.
- Authorization Model.

---

## 17. Open Decisions

The following matters require explicit product or security approval before implementation:

1. Whether one Tenant Account may belong to multiple Tenants.
2. Whether Tenant ownership is a dedicated domain relationship or a protected role.
3. Whether the initial product supports custom Tenant roles.
4. Whether role assignment requires approval for privileged roles.
5. Whether Tenant-level roles may include Academy-wide permissions.
6. Whether Branch scope is needed in the initial release.
7. Whether certain critical actions require dual approval.
8. The exact policy for existing assignments after delegation revocation.

These decisions MUST NOT be resolved implicitly in application code.

---

## 18. Review Conditions

This ADR MUST be revisited if:

- The Tenant organizational hierarchy changes.
- Branch-level Tenant administration becomes a requirement.
- Cross-Tenant administration is introduced.
- Tenant ownership and transfer requirements become more detailed.
- The permission model changes substantially.

Any revision MUST preserve explicit membership, scoped authorization, least privilege, and Tenant isolation.
