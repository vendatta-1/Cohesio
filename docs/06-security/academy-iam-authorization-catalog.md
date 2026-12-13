# Academy IAM — Authorization Catalog

**Document ID:** COH-SEC-ACADEMY-IAM-AUTHORIZATION-CATALOG
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the initial permission catalog for Academy IAM.

It establishes:

- Stable permission identifiers.
- Permission ownership.
- Initial system roles.
- Scope compatibility.
- Privileged authorization requirements.
- Resource authorization boundaries.
- Permission catalog governance.

The catalog is the reference for authorization policy implementation, role composition, API protection, and automated authorization tests.

It does not grant permissions automatically. Permissions become effective only through valid role assignments and applicable authorization policies.

## 2. Authorization Principles

The catalog follows these principles:

1. Permissions represent explicit capabilities.
2. Roles are collections of permissions.
3. Role assignments associate accounts with roles and scopes.
4. Membership is required for ordinary Academy access.
5. Delegation constrains privileged role assignment.
6. Business modules own their resource-specific policies.
7. Tenant and Platform permissions are outside Academy IAM.
8. Client-supplied role or permission identifiers never establish authority.
9. Unknown permissions are denied.
10. Permission changes are versioned and auditable.

## 3. Permission Identifier Convention

Permission identifiers use:

`<resource>.<action>`

Examples:

- `academy.settings.read`
- `academy.members.invite`
- `branches.manage`
- `courses.update`
- `assessments.grade`

Permission identifiers MUST:

- Be lowercase.
- Use stable resource and action names.
- Avoid display labels as identifiers.
- Have one authoritative definition.
- Have a documented owner.
- Be registered before use in authorization policies.

The permission identifier is a machine-readable contract. Display names and descriptions may change without changing the identifier.

## 4. Scope Model

Academy IAM initially supports:

| Scope | Meaning |
|---|---|
| Academy | Operations within the current Academy |
| Branch | Operations limited to one Branch |
| Resource | Operations limited to a specific resource or defined resource boundary |

The following scopes are not Academy IAM scopes:

- Platform — owned by Platform IAM.
- Tenant — owned by Tenant Administration IAM.

A permission MUST explicitly declare which scopes it supports.

A permission that does not support a requested scope MUST be denied at that scope.

## 5. Permission Ownership

The module that owns the business capability owns its permission definitions.

Academy IAM owns identity and authorization-management permissions.

Tenancy owns Academy and Branch administration capabilities.

People owns Person and profile-management capabilities.

Other modules own their own business permissions.

Academy IAM may resolve permission assignments but MUST NOT become the owner of every permission simply because it evaluates them.

## 6. Academy IAM Permissions

### 6.1 Account Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.accounts.read` | View eligible Academy account information | Academy, Branch, Resource | Standard |
| `iam.accounts.update` | Update permitted account administrative metadata | Academy, Branch, Resource | Privileged |
| `iam.accounts.suspend` | Suspend an Academy account | Academy, Branch, Resource | Privileged |
| `iam.accounts.reactivate` | Reactivate an eligible Academy account | Academy, Branch, Resource | Privileged |
| `iam.accounts.deactivate` | Deactivate an Academy account | Academy, Branch, Resource | Privileged |
| `iam.accounts.sessions.read` | View eligible account sessions | Academy, Resource | Privileged |
| `iam.accounts.sessions.revoke` | Revoke account sessions | Academy, Resource | Privileged |

Account operations MUST NOT expose credentials, password hashes, MFA secrets, recovery codes, or refresh tokens.

Account lifecycle operations MUST follow the account ownership and recovery rules.

### 6.2 Membership Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.memberships.read` | View Academy membership information | Academy, Branch, Resource | Standard |
| `iam.memberships.suspend` | Suspend an Academy membership | Academy, Branch, Resource | Privileged |
| `iam.memberships.reactivate` | Reactivate an eligible membership | Academy, Branch, Resource | Privileged |
| `iam.memberships.revoke` | Revoke an Academy membership | Academy, Branch, Resource | Privileged |

Membership operations MUST NOT implicitly change Person records or delete academic history.

### 6.3 Role Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.roles.read` | View available Academy roles | Academy | Standard |
| `iam.roles.create` | Create an approved custom role | Academy | Privileged |
| `iam.roles.update` | Modify an eligible custom role | Academy | Privileged |
| `iam.roles.deactivate` | Deactivate an eligible role | Academy | Privileged |
| `iam.roles.assign` | Assign a role to an Academy account | Academy, Branch, Resource | Privileged |
| `iam.roles.revoke` | Revoke an existing role assignment | Academy, Branch, Resource | Privileged |
| `iam.roles.assignments.read` | View role assignments | Academy, Branch, Resource | Standard |

System-protected roles MUST NOT be modified or deactivated through ordinary custom-role management.

A role assignment MUST enforce delegation and scope compatibility.

### 6.4 Permission Catalog Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.permissions.read` | View available permission definitions | Academy | Standard |
| `iam.roles.permissions.read` | View permissions assigned to a role | Academy | Standard |
| `iam.roles.permissions.manage` | Manage permissions of an eligible custom role | Academy | Privileged |

Academy administrators MUST NOT invent arbitrary permission identifiers.

Only registered permissions may be assigned to roles.

### 6.5 Delegation Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.delegations.read` | View authorization delegations | Academy, Branch, Resource | Standard |
| `iam.delegations.create` | Create a permitted delegation | Academy, Branch, Resource | Privileged |
| `iam.delegations.update` | Update an eligible delegation | Academy, Branch, Resource | Privileged |
| `iam.delegations.suspend` | Suspend a delegation | Academy, Branch, Resource | Privileged |
| `iam.delegations.revoke` | Revoke a delegation | Academy, Branch, Resource | Privileged |

Delegation operations MUST enforce the delegator's own authority and permitted scope.

Delegation MUST NOT grant authority beyond the delegator's configured limits.

### 6.6 Invitation Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.invitations.read` | View eligible Academy invitations | Academy, Branch, Resource | Standard |
| `iam.invitations.create` | Create an authorized invitation | Academy, Branch, Resource | Privileged |
| `iam.invitations.resend` | Resend a valid invitation | Academy, Branch, Resource | Privileged |
| `iam.invitations.revoke` | Revoke an invitation | Academy, Branch, Resource | Privileged |

Invitation creation MUST validate the requested role, scope, inviter authority, and delegation.

Invitation acceptance is governed by the invitation lifecycle and MUST NOT rely solely on the inviter's original authorization.

### 6.7 Security Policy Management

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `iam.security-policy.read` | View Academy IAM security policy | Academy | Standard |
| `iam.security-policy.update` | Update permitted Academy security settings | Academy | Privileged |
| `iam.security-events.read` | View authorized IAM security events | Academy, Resource | Privileged |
| `iam.audit.read` | View eligible Academy IAM audit records | Academy, Resource | Privileged |

Security policy changes MUST be validated against platform-enforced security minimums.

Audit access MUST be restricted and itself auditable.

## 7. Tenancy Permissions

Tenancy owns Academy and Branch organizational capabilities.

The following initial permission identifiers are reserved for Tenancy.

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `academy.profile.read` | View Academy organizational profile | Academy | Standard |
| `academy.profile.update` | Update permitted Academy profile fields | Academy | Privileged |
| `academy.settings.read` | View Academy settings | Academy | Standard |
| `academy.settings.update` | Update Academy settings | Academy | Privileged |
| `academy.domains.read` | View Academy domain configuration | Academy | Standard |
| `academy.domains.manage` | Manage eligible Academy domain aliases | Academy | Privileged |
| `branches.read` | View Branch information | Academy, Branch | Standard |
| `branches.create` | Create a Branch | Academy | Privileged |
| `branches.update` | Update an eligible Branch | Academy, Branch | Privileged |
| `branches.suspend` | Suspend an eligible Branch | Academy, Branch | Privileged |
| `branches.reactivate` | Reactivate an eligible Branch | Academy, Branch | Privileged |
| `branches.archive` | Archive an eligible Branch | Academy, Branch | Privileged |

Tenant subscription ownership and Tenant-level commercial operations are not controlled by Academy IAM permissions.

## 8. People Permissions

People owns Person and specialized profile capabilities.

| Permission | Description | Scope | Privilege |
|---|---|---|---|
| `people.persons.read` | View permitted Person information | Academy, Branch, Resource | Standard |
| `people.persons.create` | Create a Person record through an authorized workflow | Academy, Branch | Privileged |
| `people.persons.update` | Update permitted Person information | Academy, Branch, Resource | Standard |
| `people.persons.archive` | Archive a Person according to lifecycle policy | Academy, Branch, Resource | Privileged |
| `people.profiles.read` | View permitted specialized profile information | Academy, Branch, Resource | Standard |
| `people.profiles.manage` | Manage eligible Person profiles | Academy, Branch, Resource | Privileged |
| `people.account-links.read` | View authorized Person-account associations | Academy, Resource | Privileged |
| `people.account-links.manage` | Manage eligible Person-account associations | Academy, Resource | Privileged |

Profile management MUST NOT grant Academy roles.

Account-link management MUST NOT provide credential access.

## 9. Academic Business Permissions

The following initial permission identifiers establish the business-module namespaces.

The owning modules MUST define their detailed resource policies and scope compatibility.

### 9.1 Catalog and Curriculum

| Permission | Description | Initial Scope |
|---|---|---|
| `catalog.courses.read` | View eligible Courses | Academy, Branch, Resource |
| `catalog.courses.create` | Create a Course | Academy |
| `catalog.courses.update` | Update an eligible Course | Academy, Resource |
| `catalog.courses.archive` | Archive an eligible Course | Academy, Resource |
| `catalog.curriculum.read` | View curriculum | Academy, Branch, Resource |
| `catalog.curriculum.manage` | Manage curriculum | Academy, Resource |
| `catalog.course-versions.publish` | Publish a Course version | Academy, Resource |

### 9.2 Offerings and Enrollment

| Permission | Description | Initial Scope |
|---|---|---|
| `offerings.read` | View eligible Course Offerings | Academy, Branch, Resource |
| `offerings.create` | Create an Offering | Academy, Branch |
| `offerings.update` | Update an Offering | Academy, Branch, Resource |
| `offerings.instructors.assign` | Assign an Instructor to an Offering | Academy, Branch, Resource |
| `enrollments.read` | View eligible enrollments | Academy, Branch, Resource |
| `enrollments.create` | Create an enrollment | Academy, Branch, Resource |
| `enrollments.manage` | Manage enrollment lifecycle | Academy, Branch, Resource |

### 9.3 Teaching and Scheduling

| Permission | Description | Initial Scope |
|---|---|---|
| `teaching.assignments.read` | View teaching assignments | Academy, Branch, Resource |
| `teaching.assignments.manage` | Manage teaching assignments | Academy, Branch, Resource |
| `teaching.sessions.read` | View teaching sessions | Academy, Branch, Resource |
| `teaching.sessions.manage` | Manage teaching sessions | Academy, Branch, Resource |
| `teaching.attendance.read` | View attendance | Academy, Branch, Resource |
| `teaching.attendance.manage` | Record or modify attendance | Academy, Branch, Resource |

### 9.4 Learning

| Permission | Description | Initial Scope |
|---|---|---|
| `learning.materials.read` | View learning materials | Academy, Branch, Resource |
| `learning.materials.manage` | Manage learning materials | Academy, Branch, Resource |
| `learning.progress.read` | View eligible learning progress | Academy, Branch, Resource |
| `learning.progress.manage` | Manage permitted progress records | Academy, Branch, Resource |

### 9.5 Assessments and Grading

| Permission | Description | Initial Scope |
|---|---|---|
| `assessments.read` | View eligible assessments | Academy, Branch, Resource |
| `assessments.create` | Create assessments | Academy, Branch |
| `assessments.update` | Update eligible assessments | Academy, Branch, Resource |
| `assessments.publish` | Publish assessments | Academy, Branch, Resource |
| `assessments.submissions.read` | View eligible submissions | Academy, Branch, Resource |
| `assessments.submissions.review` | Review submissions | Academy, Branch, Resource |
| `assessments.grade` | Grade eligible submissions | Academy, Branch, Resource |
| `assessments.grades.publish` | Publish grades | Academy, Branch, Resource |

### 9.6 Communication

| Permission | Description | Initial Scope |
|---|---|---|
| `communication.announcements.read` | View announcements | Academy, Branch, Resource |
| `communication.announcements.manage` | Manage announcements | Academy, Branch, Resource |
| `communication.messages.read` | View permitted messages | Academy, Branch, Resource |
| `communication.messages.send` | Send permitted messages | Academy, Branch, Resource |

Message access MUST also enforce participant and conversation membership policies.

## 10. Reserved Future Permission Namespaces

The following namespaces are reserved for future modules and MUST NOT be interpreted as active permissions until registered:

- `files.*`
- `meetings.*`
- `support.*`
- `analytics.*`
- `certificates.*`
- `consortium.*`
- `programs.*`
- `billing.*`

Platform and Tenant IAM permission namespaces MUST remain separate.

## 11. Initial System Roles

The following roles define initial role templates.

They are not a substitute for explicit role assignments and delegation.

### 11.1 AcademyOwner

Intended for the protected Academy ownership authority.

Characteristics:

- Not an ordinary assignable role.
- Ownership transfer requires a dedicated lifecycle.
- Must not be created through generic role assignment.
- Must have explicit recovery and succession procedures.
- Ownership does not bypass audit or platform-level security restrictions.

### 11.2 AcademyAdmin

Intended for Academy-wide operational administration.

May receive eligible permissions for:

- Academy settings.
- Membership administration.
- Invitations.
- Role assignment within delegation.
- Branch administration.
- People administration.
- Academic operations where explicitly assigned.

AcademyAdmin MUST NOT automatically possess unrestricted AcademyOwner authority.

### 11.3 BranchAdmin

Intended for administration within an assigned Branch.

Its assignments are Branch-scoped unless a separately authorized exception applies.

It MUST NOT automatically manage other Branches or Academy-wide security policy.

### 11.4 Instructor

Intended for teaching responsibilities.

May receive eligible permissions for:

- Assigned offerings.
- Teaching sessions.
- Attendance.
- Learning materials.
- Eligible assessments.
- Submission review and grading.

Instructor access MUST be constrained by assigned teaching responsibilities and business-module policies.

### 11.5 Student

Intended for learner participation.

May receive eligible permissions for:

- Enrolled offerings.
- Assigned learning materials.
- Personal progress.
- Own submissions.
- Own grades where published.
- Authorized learning communication.

Student MUST NOT receive administrative capabilities through the role.

### 11.6 CourseManager

Intended for catalog and curriculum administration.

Its access is limited to eligible Course and curriculum resources.

### 11.7 AssessmentManager

Intended for assessment configuration and administration.

Its access does not automatically authorize grading every submission.

## 12. Role and Permission Assignment Rules

1. Roles are assigned to accounts through explicit role assignments.
2. Role assignments MUST specify scope.
3. A role assignment MUST reference an active role.
4. A role MUST reference registered permissions.
5. Assignment creation MUST validate delegation.
6. Assignment revocation MUST preserve history.
7. Suspended and expired assignments grant no permissions.
8. A Student and Instructor assignment MAY coexist.
9. Removing a role MUST NOT delete Person profiles or academic records.
10. An account's permissions are the result of applicable assignments, not a manually maintained global role field.

## 13. Scope Compatibility Rules

Scope compatibility is not inferred solely from the role name.

Every role assignment and permission evaluation MUST validate:

- Permission-supported scope.
- Assignment scope.
- Requested resource scope.
- Academy ownership.
- Branch ownership where applicable.
- Resource ownership through the owning module.

An Academy-scoped permission may apply to a Branch operation only when the permission's declared semantics allow it.

A Branch-scoped assignment MUST NOT grant access to another Branch.

A Resource-scoped assignment MUST NOT grant access to unrelated resources.

## 14. Protected Permissions

The following permission operations require enhanced controls:

- `iam.roles.assign`
- `iam.roles.revoke`
- `iam.delegations.create`
- `iam.delegations.update`
- `iam.security-policy.update`
- `iam.accounts.suspend`
- `iam.accounts.reactivate`
- `iam.invitations.create`
- `people.account-links.manage`

Enhanced controls include:

- Explicit authorization.
- Delegation validation where applicable.
- Audit event persistence.
- Scope validation.
- Concurrency protection.
- Additional approval or step-up authentication when configured.

Protected Academy ownership MUST remain outside ordinary role assignment.

## 15. Permission Catalog Governance

Every permission MUST have:

- Unique identifier.
- Owning module.
- Description.
- Supported scope types.
- Sensitivity classification.
- Registration status.
- Introduction version.
- Deprecation status where applicable.

Permission identifiers MUST NOT be silently repurposed.

Removing a permission requires an explicit migration plan for roles that reference it.

Changing permission semantics requires versioned documentation and regression tests.

Business modules MUST publish their permission definitions through an explicit registration mechanism.

Academy IAM MUST reject unknown or unregistered permissions.

## 16. Implementation Requirements

The implementation SHOULD maintain a centralized permission definition registry rather than scattering raw string literals.

The registry SHOULD expose:

- Permission identifier.
- Owner module.
- Supported scopes.
- Description.
- Privilege classification.
- Registration status.

Authorization handlers MUST use the registered definitions.

Role templates SHOULD be seeded through controlled, idempotent initialization.

Custom role support MUST NOT allow arbitrary permission identifiers.

The API MUST expose only permissions and roles the current caller is authorized to inspect.

## 17. Testing Requirements

### Permission Registration

- Duplicate identifiers are rejected.
- Unknown permissions cannot be assigned to roles.
- Permission ownership is preserved.
- Deprecated permissions follow their migration policy.
- Permission scope restrictions are enforced.

### Role Templates

- System roles are seeded idempotently.
- Protected ownership cannot be created through generic assignment.
- System-protected roles cannot be modified through custom-role APIs.
- Role permissions match the approved catalog.

### Scope

- Academy-scoped permissions follow their declared semantics.
- Branch-scoped assignments cannot cross Branch boundaries.
- Resource-scoped assignments cannot access unrelated resources.
- Unsupported scope combinations are rejected.
- Foreign Academy resources are denied.

### Privileged Operations

- Role assignment requires delegation.
- Role revocation is audited.
- Delegation changes are audited.
- Security policy changes are protected.
- Self-elevation is denied unless explicitly allowed.

### Business Authorization

- Course ownership is checked by Catalog.
- Teaching assignments constrain Instructor access.
- Student access is limited to permitted learner resources.
- Grading requires the appropriate assessment policy.
- Communication access enforces conversation membership.

### Compatibility

- Existing role assignments are not silently changed by catalog updates.
- Permission identifier changes require explicit migration.
- JWT role claims alone cannot grant a catalog permission.

## 18. Open Decisions

The following require further product and implementation decisions:

- Exact default permissions for each system role.
- Custom role creation availability.
- Whether role templates are editable per Academy.
- Dual approval for sensitive role assignments.
- Exact permission sensitivity classifications.
- Whether AcademyOwner is represented by a dedicated ownership aggregate or protected ownership record.
- Branch inheritance behavior.
- Resource scope representation for each business module.
- Permission catalog migration strategy.
- Custom permission extensibility policy.

No open decision permits unrestricted access or weakens the security boundaries established in this catalog.

## 19. Final Position

Academy IAM adopts a centrally governed, module-owned permission catalog.

Roles group explicit permissions, while role assignments determine the account and scope to which those permissions apply.

Business modules retain resource ownership and resource-specific authorization.

Unknown permissions, unsupported scopes, and unregistered capabilities are denied.

---

**End of Document**
