# Platform IAM — Authorization Catalog

**Document ID:** COH-SEC-PLATFORM-IAM-AUTHZ  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the initial Platform IAM authorization catalog.

It establishes:

- Permission naming conventions.
- Platform permission definitions.
- Initial predefined platform roles.
- Role-to-permission composition.
- Supported authorization scopes.
- Scope evaluation rules.
- Role assignment restrictions.
- Delegation boundaries.
- Separation-of-duties requirements.
- Privileged customer-data access permissions.

The catalog is the reference for Platform IAM authorization implementation.

It does not define Tenant Administration or Academy permissions.

## 2. Authorization Principles

Platform IAM authorization follows these principles:

1. Permissions represent specific capabilities.
2. Roles group permissions for administrative convenience.
3. Role assignments grant a role within an explicit scope.
4. A role name alone never establishes authorization.
5. An assignment is effective only while the operator, role, assignment, and target are eligible.
6. Scope limits where a permission can be exercised.
7. Resource ownership must be resolved server-side.
8. Delegation cannot exceed the delegator's authority.
9. Privileged customer-data access requires a separate grant.
10. Emergency access uses a separate authorization mechanism.
11. Authorization failures must deny access.
12. Every privileged administrative change must be auditable.

## 3. Permission Naming Convention

Permission codes use:

`platform.{resource}.{action}`

Examples:

- `platform.operators.view`
- `platform.operators.create`
- `platform.operators.suspend`
- `platform.roles.assign`
- `platform.tenants.view`
- `platform.academies.manage`
- `platform.customer-data-access.approve`

Permission codes are stable identifiers.

Display names and descriptions may change without changing the permission code.

Permissions must not be inferred from URL paths, HTTP verbs, role names, or client-supplied claims.

## 4. Permission Catalog

### 4.1 Platform Governance

| Permission | Description |
|---|---|
| `platform.configuration.view` | View authorized platform configuration |
| `platform.configuration.manage` | Modify authorized platform configuration |
| `platform.policies.view` | View platform security and administrative policies |
| `platform.policies.manage` | Modify platform security and administrative policies |

Policy-management operations may require additional approval.

### 4.2 Operator Management

| Permission | Description |
|---|---|
| `platform.operators.view` | View Platform Operator records |
| `platform.operators.create` | Create Platform Operator accounts |
| `platform.operators.activate` | Activate pending Platform Operators |
| `platform.operators.suspend` | Suspend Platform Operators |
| `platform.operators.reactivate` | Reactivate suspended Platform Operators |
| `platform.operators.deactivate` | Deactivate Platform Operators |
| `platform.operators.security.view` | View authorized operator security metadata |

Viewing security metadata does not expose credentials, MFA secrets, tokens, or recovery codes.

### 4.3 Role and Permission Management

| Permission | Description |
|---|---|
| `platform.roles.view` | View platform roles |
| `platform.roles.create` | Create permitted custom platform roles |
| `platform.roles.update` | Modify permitted platform roles |
| `platform.roles.deactivate` | Deactivate platform roles |
| `platform.roles.permissions.manage` | Modify role-permission composition |
| `platform.roles.assign` | Assign roles to Platform Operators |
| `platform.roles.revoke` | Revoke role assignments |
| `platform.roles.approve` | Approve role assignments when approval is required |
| `platform.delegations.view` | View authorization delegations |
| `platform.delegations.create` | Create authorization delegations |
| `platform.delegations.suspend` | Suspend authorization delegations |
| `platform.delegations.revoke` | Revoke authorization delegations |

These permissions do not allow modification of permissions owned by Tenant Administration IAM or Academy IAM.

### 4.4 Tenant Administration

| Permission | Description |
|---|---|
| `platform.tenants.view` | View Tenant administrative metadata |
| `platform.tenants.create` | Create Tenant records through authorized provisioning workflows |
| `platform.tenants.manage` | Manage permitted Tenant administrative metadata |
| `platform.tenants.suspend` | Execute authorized Tenant suspension workflows |
| `platform.tenants.reactivate` | Execute authorized Tenant reactivation workflows |
| `platform.tenants.archive` | Execute authorized Tenant archival workflows |

These permissions do not grant unrestricted access to Tenant customer content.

### 4.5 Academy Administration

| Permission | Description |
|---|---|
| `platform.academies.view` | View Academy administrative metadata |
| `platform.academies.create` | Create Academies through authorized workflows |
| `platform.academies.manage` | Manage permitted Academy administrative metadata |
| `platform.academies.suspend` | Execute authorized Academy suspension workflows |
| `platform.academies.reactivate` | Execute authorized Academy reactivation workflows |
| `platform.academies.archive` | Execute authorized Academy archival workflows |

These permissions do not grant Academy IAM or academic-record access.

### 4.6 Domain Management

| Permission | Description |
|---|---|
| `platform.domains.view` | View registered domains and verification state |
| `platform.domains.manage` | Manage domain registration and aliases |
| `platform.domains.verify` | Execute or approve domain verification |
| `platform.domains.release` | Release eligible domain reservations |

Domain operations must preserve Tenancy ownership and domain-reservation rules.

### 4.7 Provisioning and Operations

| Permission | Description |
|---|---|
| `platform.provisioning.view` | View provisioning operations and status |
| `platform.provisioning.execute` | Execute authorized provisioning operations |
| `platform.provisioning.retry` | Retry failed provisioning operations |
| `platform.provisioning.recover` | Execute authorized provisioning recovery |
| `platform.operations.health.view` | View platform health information |
| `platform.operations.jobs.view` | View operational job status |
| `platform.operations.jobs.manage` | Manage authorized operational jobs |

Infrastructure access must not automatically grant customer academic data access.

### 4.8 Subscription and Billing Administration

| Permission | Description |
|---|---|
| `platform.subscriptions.view` | View authorized subscription metadata |
| `platform.subscriptions.manage` | Execute authorized subscription administration |
| `platform.billing.view` | View authorized billing records and commercial metadata |
| `platform.billing.adjust` | Execute explicitly permitted billing adjustments |
| `platform.payments.view` | View payment metadata and transaction status |
| `platform.refunds.request` | Request an authorized refund |
| `platform.refunds.approve` | Approve a refund where required |

These permissions do not allow arbitrary access to payment-provider credentials or secrets.

Subscription and Billing remains the owner of commercial business rules.

### 4.9 Security Operations

| Permission | Description |
|---|---|
| `platform.security.events.view` | View authorized security events |
| `platform.security.investigations.manage` | Manage authorized security investigations |
| `platform.security.sessions.revoke` | Revoke eligible Platform Operator sessions |
| `platform.security.controls.manage` | Manage authorized security controls |

Security investigation authority does not automatically authorize customer academic-data access.

### 4.10 Audit

| Permission | Description |
|---|---|
| `platform.audit.view` | Search and view authorized audit records |
| `platform.audit.export` | Export authorized audit records |
| `platform.audit.retention.manage` | Manage authorized audit retention configuration |

Audit export and retention operations require additional safeguards.

No ordinary Platform IAM role may alter or erase historical audit records.

### 4.11 Customer Data Access

| Permission | Description |
|---|---|
| `platform.customer-data-access.view` | View access requests and grants within scope |
| `platform.customer-data-access.request` | Request customer-data access |
| `platform.customer-data-access.approve` | Approve customer-data access requests |
| `platform.customer-data-access.revoke` | Revoke customer-data access grants |
| `platform.customer-data-access.use` | Exercise an approved customer-data access grant |

The `use` permission is necessary but not sufficient. A valid, active, unexpired grant is also mandatory.

### 4.12 Emergency Access

| Permission | Description |
|---|---|
| `platform.emergency-access.view` | View emergency access records |
| `platform.emergency-access.request` | Request emergency access |
| `platform.emergency-access.approve` | Approve emergency access when required |
| `platform.emergency-access.activate` | Activate an approved emergency authorization |
| `platform.emergency-access.revoke` | Revoke emergency access |
| `platform.emergency-access.review` | Perform post-event review |

Emergency access requires a valid emergency authorization and enforcement through the controlled access boundary.

## 5. Initial Predefined Roles

The initial system-defined role profiles are:

1. Platform Owner.
2. Platform Administrator.
3. Platform Operations Administrator.
4. Platform Support Operator.
5. Platform Security Operator.
6. Platform Audit Reviewer.
7. Platform Billing Administrator.

These are predefined permission profiles.

They do not represent special authentication types or bypass mechanisms.

## 6. Role-to-Permission Matrix

The following matrix defines the initial permission composition.

Legend:

- `X`: Included in the predefined role.
- `—`: Not included.
- Additional scope and business-policy restrictions always apply.

| Permission category | Owner | Admin | Operations | Support | Security | Audit | Billing |
|---|---:|---:|---:|---:|---:|---:|---:|
| Platform configuration view | X | X | — | — | X | — | — |
| Platform configuration manage | X | — | — | — | — | — | — |
| Platform policies view | X | X | — | — | X | — | — |
| Platform policies manage | X | — | — | — | — | — | — |
| Operator view | X | X | — | — | X | — | — |
| Operator create | X | X | — | — | — | — | — |
| Operator activate | X | X | — | — | — | — | — |
| Operator suspend | X | X | — | — | X | — | — |
| Operator reactivate | X | X | — | — | — | — | — |
| Operator deactivate | X | X | — | — | — | — | — |
| Operator security view | X | — | — | — | X | — | — |
| Role view | X | X | — | — | X | X | — |
| Role create/update | X | — | — | — | — | — | — |
| Role permission management | X | — | — | — | — | — | — |
| Role assignment | X | X | — | — | — | — | — |
| Role assignment approval | X | — | — | — | — | — | — |
| Delegation management | X | X | — | — | — | — | — |
| Tenant metadata view | X | X | — | X | — | X | X |
| Tenant administration | X | X | — | — | — | — | — |
| Academy metadata view | X | X | — | X | — | X | X |
| Academy administration | X | X | — | — | — | — | — |
| Domain management | X | X | — | — | — | — | — |
| Provisioning view | X | X | X | — | — | — | — |
| Provisioning execution | X | — | X | — | — | — | — |
| Provisioning recovery | X | — | X | — | — | — | — |
| Operational health view | X | X | X | — | X | — | — |
| Operational jobs management | X | — | X | — | — | — | — |
| Subscription view | X | X | — | X | — | X | X |
| Subscription management | X | X | — | — | — | — | X |
| Billing and payment view | X | X | — | — | — | X | X |
| Billing adjustment | X | — | — | — | — | — | X |
| Refund request | X | — | — | — | — | — | X |
| Refund approval | X | — | — | — | — | — | X |
| Security events view | X | — | — | — | X | — | — |
| Security investigations | X | — | — | — | X | — | — |
| Session revocation | X | — | — | — | X | — | — |
| Audit view | X | X | — | — | X | X | — |
| Audit export | X | — | — | — | — | X | — |
| Customer data access view | X | — | — | X | X | X | — |
| Customer data access request | X | — | — | X | X | — | — |
| Customer data access approval | X | — | — | — | — | — | — |
| Customer data access revoke | X | — | — | — | X | — | — |
| Customer data access use | X | — | — | X | X | — | — |
| Emergency access request | X | — | X | X | X | — | — |
| Emergency access approval | X | — | — | — | — | — | — |
| Emergency access activation | X | — | X | X | X | — | — |
| Emergency access revocation | X | — | — | — | X | — | — |
| Emergency access review | X | — | — | — | X | X | — |

The matrix is the initial baseline. Actual implementation must use individual permission codes, not category-level checks.

The Platform Owner role is highly privileged, but it is not a bypass of authentication, approval requirements, scope validation, customer-data grants, or auditing.

The role must be assigned to a minimal number of operators.

## 7. Scope Catalog

### 7.1 Platform Scope

Platform scope represents operations across the Cohesio platform.

Examples:

- Manage platform-wide security policy.
- View global operational health.
- Manage platform-defined role catalog.

Platform scope must not be interpreted as unrestricted access to every customer's academic data.

### 7.2 Tenant Scope

Tenant scope identifies one Tenant.

It may authorize permitted operations involving:

- Tenant administrative metadata.
- Tenant-level subscription metadata.
- Tenant-level operational status.
- Academies belonging to that Tenant where the permission explicitly allows descendant access.

Tenant scope does not automatically authorize access to all Academy academic records.

### 7.3 Academy Scope

Academy scope identifies one Academy.

It may authorize permitted operations involving:

- Academy administrative metadata.
- Domain configuration.
- Provisioning status.
- Academy operational status.

It does not automatically grant access to Academy users, grades, submissions, or other academic records.

### 7.4 Resource Scope

Resource scope identifies one specific resource.

Examples:

- One provisioning operation.
- One support-access grant.
- One emergency access authorization.
- One administrative investigation.

Resource scope must be resolved against the authoritative resource owner.

### 7.5 Scope Compatibility

| Permission category | Permitted scope |
|---|---|
| Platform governance | Platform |
| Operator management | Platform |
| Role catalog management | Platform |
| Role assignment | Platform |
| Tenant administration | Platform or Tenant |
| Academy administration | Platform, Tenant, or Academy |
| Domain management | Platform, Tenant, or Academy |
| Provisioning | Platform, Tenant, Academy, or Resource |
| Subscription administration | Platform or Tenant |
| Billing administration | Platform or Tenant |
| Operational monitoring | Platform, Tenant, Academy, or Resource |
| Security investigations | Platform or explicitly assigned Resource |
| Audit review | Platform, Tenant, Academy, or Resource |
| Customer-data access | Explicit grant target and resource boundary |
| Emergency access | Explicit emergency authorization target and boundary |

Permission-specific scope rules take precedence over broad role assignment scope.

An assignment scope cannot make an otherwise incompatible permission valid.

## 8. Role Assignment Rules

1. Every assignment identifies one operator, one role, and one scope.
2. Platform scope has no target identifier.
3. Other scopes require a valid target identifier.
4. Assignment validity includes EffectiveFrom and EffectiveUntil.
5. The assigned operator must be Active.
6. The role must be Active.
7. The assignment must be Active.
8. The assigner must possess the required delegation authority.
9. The assigner cannot grant a role outside their permitted scope.
10. The assigner cannot grant permissions they are not authorized to delegate.
11. Approval requirements must be enforced before activation.
12. High-risk role assignments must use separation-of-duties controls.
13. Assignment changes must be auditable.

## 9. Delegation Matrix

Delegation is not automatically implied by possessing a role.

The initial delegation policy is:

| Delegator role | Delegation authority |
|---|---|
| Platform Owner | May delegate approved platform roles within authorized policy |
| Platform Administrator | May delegate only explicitly permitted administrative roles within their assigned scope |
| Platform Operations Administrator | No general role delegation |
| Platform Support Operator | No general role delegation |
| Platform Security Operator | No general role delegation |
| Platform Audit Reviewer | No general role delegation |
| Platform Billing Administrator | No general role delegation |

Additional restrictions:

- No delegation of Platform Owner authority through ordinary delegation.
- No self-assignment of elevated privileges.
- No delegation beyond the delegator's own scope.
- No delegation beyond the delegator's permitted permission set.
- No recursive delegation unless explicitly authorized.
- Delegation must be time-limited where appropriate.
- Delegation creation and revocation must be audited.

## 10. Separation of Duties

The following controls apply:

### 10.1 Role Assignment

An operator requesting a high-risk role assignment must not approve their own request.

### 10.2 Customer Data Access

The requester must not approve their own customer-data access request under the ordinary workflow.

### 10.3 Emergency Access

Emergency access may use a narrowly defined exceptional procedure, but it must retain justification, auditing, expiration, and independent post-event review.

### 10.4 Billing

Refund approval must follow a defined approval policy. The initial implementation must support separating request and approval authority.

### 10.5 Audit

An operator must not be able to erase or alter historical audit records through ordinary administrative permissions.

### 10.6 Security Administration

A security operator's ability to investigate events must not automatically grant permission to change platform-wide security policy.

## 11. Authorization Evaluation Algorithm

The initial logical evaluation sequence is:

1. Establish authenticated Platform identity.
2. Resolve Platform Operator.
3. Verify operator lifecycle is Active.
4. Resolve requested permission.
5. Load current eligible role assignments.
6. Resolve active roles and permission associations.
7. Verify assignment effective periods.
8. Verify scope compatibility.
9. Resolve target resource ownership and lifecycle.
10. Evaluate delegation or additional approval requirements where relevant.
11. For customer-data access, validate the separate active grant.
12. For emergency access, validate the separate emergency authorization.
13. Evaluate module-owned business policies.
14. Return an authorization decision.
15. Record security-relevant decisions and operations according to audit policy.

Any mandatory validation failure results in denial.

## 12. Permission Catalog Governance

Permission definitions are platform-owned.

Adding a permission requires:

- A unique stable code.
- A clear business meaning.
- An owning module or capability.
- Supported scope types.
- Risk classification.
- Audit requirements.
- Tests for authorized and unauthorized behavior.

Removing or deprecating a permission requires:

- Identification of affected roles.
- Migration or replacement strategy.
- Review of active assignments.
- Audit history preservation.

Permission codes must not be silently repurposed for different capabilities.

## 13. Risk Classification

Initial risk categories:

| Risk | Examples | Minimum control |
|---|---|---|
| Low | View non-sensitive platform metadata | Explicit permission and scope |
| Medium | Manage Tenant or Academy metadata | Explicit permission, scope, audit |
| High | Operator management, role assignment, provisioning recovery, billing adjustments | Strong authentication, scoped permission, audit, approval where required |
| Critical | Platform security policy, customer-data access approval, emergency access | Strong authentication, narrow scope, independent approval or review, detailed audit |

Risk classification may be refined as implementation and operational policies mature.

## 14. Open Decisions

1. Whether predefined role compositions may be customized by platform governance.
2. Whether custom platform roles are enabled in the initial release.
3. Exact approval thresholds for role assignments.
4. Whether high-risk assignments require a separate approval record or a dedicated workflow.
5. Whether Platform Owner permissions should be divided between multiple specialized governance roles before production.
6. Exact customer-data access approval policy.
7. Exact billing refund thresholds and approval separation.
8. Whether permission definitions are versioned.
9. Whether authorization decisions are cached and the maximum permitted cache lifetime.
10. Exact permission risk classification for every individual code.

## 15. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM authorization catalog |
