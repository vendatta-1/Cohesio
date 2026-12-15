# ADR-0022: Academy Membership and Scoped Authorization Ownership

**Status:** Accepted  
**Date:** 2026-12-13  
**Decision Owners:** Cohesio Architecture  
**Bounded Context:** Academy IAM  
**Related Documents:**
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/academy-iam-architecture.md`
- `docs/03-architecture/academy-iam-integration-contracts.md`
- `docs/05-domain/academy-iam-domain-model.md`
- `docs/05-domain/academy-iam-lifecycle.md`
- `docs/06-security/tenant-iam-authorization-catalog.md`
- `docs/04-architecture-decisions/ADR-0007-scoped-role-assignments.md`
- `docs/04-architecture-decisions/ADR-0021-academy-local-identity-and-account-ownership.md`

---

## 1. Context

An Academy account represents an authenticated identity within one Academy.

However, account existence alone does not establish that the account is currently authorized to participate in Academy operations.

Cohesio needs to distinguish:

- Account identity and authentication.
- Participation in an Academy.
- Authorization to perform specific operations.
- The scope at which that authorization applies.
- The administrator or process responsible for granting authorization.

A single account may have multiple responsibilities. For example, a person may be both a Student and an Instructor.

A global `User.Role` property cannot accurately represent these relationships.

The authorization model must also support Academy-wide administration, Branch-level administration, and resource-specific business permissions without granting unrestricted access by default.

## 2. Decision Drivers

- Separation of authentication from authorization.
- Explicit Academy participation lifecycle.
- Multiple simultaneous roles.
- Scope-aware permissions.
- Least privilege.
- Controlled role delegation.
- Auditable authorization changes.
- Business-module ownership of resource policies.
- Isolation between Academies.
- Compatibility with ASP.NET Core authorization policies.

## 3. Decision

Academy IAM MUST model account, membership, role, permission, and role assignment as distinct concepts.

### 3.1 Academy Account

`AcademyAccount` represents the Academy-local authentication identity.

It owns:

- Account identifier.
- Credentials through ASP.NET Core Identity persistence.
- Authentication state.
- Security configuration.
- Account lifecycle.

An account may exist before an AcademyMembership becomes active.

An authenticated account is not automatically authorized to perform Academy business operations.

### 3.2 Academy Membership

`AcademyMembership` represents an account's participation in an Academy.

It owns:

- Membership identifier.
- Academy account reference.
- Membership lifecycle.
- Activation and revocation information.
- Membership-related audit metadata.

An account may have at most one authoritative membership record for the same Academy identity.

Membership is not a role.

A membership MUST NOT implicitly grant administrative permissions.

A revoked or suspended membership prevents ordinary Academy participation regardless of otherwise active role assignments.

### 3.3 Academy Role

`AcademyRole` is a named collection of permissions.

Examples include:

- AcademyOwner.
- AcademyAdmin.
- BranchAdmin.
- Instructor.
- Student.
- CourseManager.
- AssessmentManager.

The initial role catalog is platform-defined.

Custom Academy roles may be introduced through a separately governed extension.

A role does not itself identify the user or define the scope at which its permissions apply.

### 3.4 Academy Permission

`AcademyPermission` is an explicit capability identifier.

Examples:

- `academy.settings.read`
- `academy.settings.update`
- `academy.members.read`
- `academy.members.invite`
- `academy.roles.assign`
- `branches.read`
- `branches.manage`
- `courses.create`
- `courses.update`
- `enrollments.manage`
- `assessments.grade`

Permission identifiers MUST be stable, documented, and owned by the relevant module.

A permission name alone does not establish resource ownership or satisfy every business rule.

### 3.5 Academy Role Assignment

`AcademyRoleAssignment` associates:

- One Academy account.
- One Academy role.
- One authorization scope.
- Assignment lifecycle.
- Assigning actor.
- Effective period where applicable.
- Audit information.

An account MAY have multiple active role assignments.

The same role MAY be assigned at different scopes when permitted by delegation rules.

Role assignments MUST NOT be collapsed into a single role property on the account.

### 3.6 Academy Authorization Delegation

`AcademyAuthorizationDelegation` determines which roles, permissions, and scopes an administrator may grant or manage.

An administrator MUST NOT be allowed to grant a role merely because they possess that role.

The delegation policy MUST constrain:

- Grantable roles.
- Grantable scopes.
- Assignment duration where applicable.
- Delegation lifecycle.
- Any required approval.

An administrator MUST NOT grant authority exceeding their own delegated administrative authority.

## 4. Scope Model

The initial Academy IAM authorization scope model includes:

| Scope | Meaning |
|---|---|
| Academy | Applies across the Academy where permitted |
| Branch | Applies within one Branch |
| Resource | Applies to a specific business resource or resource boundary |

Tenant scope belongs to Tenant Administration IAM and MUST NOT be represented as an Academy role scope.

Platform scope belongs to Platform IAM and MUST NOT be represented as an Academy role scope.

### 4.1 Academy Scope

An Academy-scoped assignment applies across the Academy only for permissions whose semantics permit Academy-wide access.

An Academy-scoped assignment MUST NOT bypass resource-specific business restrictions.

### 4.2 Branch Scope

A Branch-scoped assignment applies only to the Branch identified by the assignment.

Tenancy owns Branch identity and hierarchy.

Academy IAM validates Branch ownership through trusted Tenancy contracts.

A Branch-scoped assignment MUST NOT authorize operations in another Branch.

### 4.3 Resource Scope

Resource scope identifies a particular resource or explicitly defined resource boundary.

The owning business module remains responsible for:

- Resource existence.
- Resource ownership.
- Resource lifecycle.
- Resource-specific access rules.
- Any additional business constraints.

Academy IAM MUST NOT become the owner of Courses, Enrollments, Assessments, or other business resources merely because they are authorization targets.

## 5. Authorization Evaluation

An Academy authorization decision MUST evaluate all relevant conditions.

The initial evaluation sequence is:

1. Resolve trusted Academy context.
2. Authenticate the Academy account.
3. Verify account status.
4. Verify active Academy membership.
5. Load applicable active role assignments.
6. Validate assignment lifecycle and effective period.
7. Validate scope compatibility.
8. Resolve permissions granted by the assigned roles.
9. Validate delegation constraints where the operation is an administrative assignment or delegation operation.
10. Invoke resource-specific business authorization where required.
11. Apply explicit denial conditions.
12. Return an auditable decision.

Authorization MUST fail closed when required context or policy information cannot be established.

### 5.1 Scope Compatibility

A role assignment is applicable only when its scope covers the requested operation.

For example:

- An Academy-scoped permission may cover an eligible Branch operation if its permission semantics permit Academy-wide application.
- A Branch-scoped assignment may cover resources owned by that Branch.
- A Branch-scoped assignment MUST NOT automatically cover another Branch.
- A Resource-scoped assignment applies only to the designated resource or explicitly defined resource boundary.

Scope compatibility MUST be implemented explicitly, not through string comparisons or client-provided claims.

### 5.2 Resource-Level Authorization

A permission such as `courses.update` does not grant unrestricted access to every Course.

The Courses module MUST verify the requested Course's ownership and applicable business rules.

Similarly:

- Enrollment access belongs to the Enrollment module.
- Grading access belongs to the Assessment module.
- Teaching assignment access belongs to the Teaching module.
- Consortium and JointProgram access belongs to their owning modules.

Academy IAM provides the authenticated principal and IAM-owned authorization state. It does not replace business authorization.

### 5.3 Explicit Denial

The following conditions MUST deny ordinary protected operations:

- Invalid or unresolved Academy context.
- Account suspended, locked, or deactivated where access is prohibited.
- Membership suspended or revoked.
- No applicable active role assignment.
- Expired or revoked assignment.
- Scope mismatch.
- Missing required permission.
- Resource ownership mismatch.
- Required authorization policy unavailable.
- Cross-Academy resource access without an explicitly authorized integration.

## 6. Role Coexistence and User Experience

An account MAY hold Student and Instructor roles simultaneously.

The existence of either role MUST NOT automatically remove the other.

The application may expose different experiences based on the user's active permissions and product configuration.

A user with both roles may switch between authorized experiences.

Switching experience is a presentation and navigation decision. It MUST NOT modify role assignments or bypass authorization.

StudentProfile and InstructorProfile remain People-owned optional records.

A role assignment does not automatically create or delete a profile.

A profile does not automatically grant a role.

Enrollment does not follow automatically from a Student role.

Teaching assignment does not follow automatically from an Instructor role.

## 7. Role Assignment Lifecycle

Role assignments MUST have explicit lifecycle states.

The initial conceptual lifecycle is:

- Pending.
- Active.
- Suspended.
- Revoked.
- Expired.

Rules:

1. Pending assignments do not grant permissions.
2. Active assignments grant only their configured permissions and scope.
3. Suspended assignments grant no permissions.
4. Revoked assignments are terminal.
5. Expired assignments grant no permissions, even if background cleanup has not executed.
6. Reactivation requires an explicitly authorized operation and must not silently reverse revocation.
7. Historical assignment records MUST be preserved according to retention policy.

## 8. Delegation and Administrative Protection

Role assignment is a privileged operation.

An administrator requesting an assignment MUST have:

- An active account and membership.
- Permission to manage role assignments.
- Delegation covering the requested role.
- Delegation covering the requested scope.
- Any required approval.

The system MUST prevent:

- Self-elevation without explicit policy authorization.
- Assignment of protected ownership authority through ordinary role assignment.
- Assignment beyond the administrator's delegation.
- Scope escalation.
- Granting roles that are inactive or not assignable.
- Reuse of revoked assignment records as active authorization.

Academy ownership is a protected governance concept and MUST NOT be treated as an ordinary assignable role without a dedicated ownership lifecycle.

## 9. ASP.NET Core Authorization Integration

The implementation MUST integrate Academy IAM with ASP.NET Core authorization policies.

The initial implementation SHOULD use:

- Explicit permission identifiers.
- Custom authorization requirements.
- Custom authorization handlers.
- Trusted Academy execution context.
- Server-side role assignment resolution.
- Resource authorization handlers owned by business modules.

JWT claims MAY carry identity and contextual hints.

JWT role claims MUST NOT be treated as the sole authoritative source of current role assignments.

Current server-side authorization state remains authoritative.

Authorization caching MAY be introduced only with a defined invalidation and revocation strategy.

Sensitive authorization changes MUST take effect within the documented security consistency boundary.

## 10. Data Ownership and Persistence

Academy IAM owns the persistence of:

- AcademyAccount and Identity integration state.
- AcademyMembership.
- AcademyRole.
- AcademyPermission.
- AcademyRolePermission.
- AcademyRoleAssignment.
- AcademyAuthorizationDelegation.
- Relevant security and lifecycle records.

Identity framework tables and Academy IAM domain entities MUST have an explicitly defined ownership relationship.

The implementation MUST NOT maintain conflicting independent copies of account or role state.

Business modules own resource-specific data and policy state.

Tenancy owns Branch records.

People owns Person and profile records.

No module may modify another module's tables directly.

## 11. Consequences

### 11.1 Positive Consequences

- Authentication and participation are separate.
- Accounts can hold multiple roles.
- Permissions are explicit and scope-aware.
- Role assignment is auditable.
- Delegation limits administrative privilege.
- Resource authorization remains with business modules.
- Academy IAM remains independent from Tenant and Platform IAM.
- ASP.NET Core authorization can be integrated without relying on a global role property.

### 11.2 Negative Consequences

- Authorization evaluation is more complex than a simple role check.
- Scope validation requires trusted organizational context.
- Role changes require reliable cache invalidation.
- Administrative delegation needs careful design and testing.
- Authorization policies require consistent naming and ownership.
- Business modules must participate in resource-level authorization.

These costs are accepted to preserve least privilege, multi-role users, and explicit authorization ownership.

## 12. Alternatives Considered

### 12.1 Single Role per Account

Rejected because one person may legitimately act as both Student and Instructor or hold multiple administrative responsibilities.

### 12.2 Global User.Role Property

Rejected because it cannot represent independent roles, scopes, assignment lifecycles, and delegation.

### 12.3 Permissions Embedded Permanently in JWT

Rejected as the sole authorization source because role changes and revocations must take effect without relying on token expiration.

### 12.4 Business Modules Owning All Authorization

Rejected because authentication, Academy membership, role assignment, and delegation need a common Academy IAM authority.

Business modules still own resource-specific policies.

### 12.5 Unrestricted Role Assignment by Administrators

Rejected because administrators must not grant authority beyond their own delegation.

## 13. Security Requirements

1. Membership MUST be active for ordinary Academy authorization.
2. Suspended or revoked role assignments MUST grant no permission.
3. Scope validation MUST use trusted server-side data.
4. Role assignment MUST enforce delegation.
5. Client-supplied role or scope claims MUST NOT establish authorization.
6. Resource ownership MUST be validated by the owning business module.
7. Cross-Academy authorization MUST be denied by default.
8. Authorization policy failures MUST fail closed.
9. Privileged changes MUST be audited.
10. Cache invalidation MUST prevent revoked permissions from remaining effective beyond the defined security boundary.

## 14. Testing Requirements

The implementation MUST include:

### Membership

- Account without active membership cannot perform protected Academy operations.
- Suspended membership denies access.
- Revoked membership denies access.
- Reactivating membership does not restore revoked role assignments automatically.

### Role Assignments

- Multiple roles can coexist.
- Student and Instructor can coexist.
- Pending assignments do not grant permissions.
- Suspended assignments grant no permissions.
- Revoked assignments cannot be reused.
- Expired assignments deny access without requiring a background cleanup job.

### Scope

- Academy scope is evaluated only for compatible permissions.
- Branch assignments cannot access another Branch.
- Resource assignments cannot access unrelated resources.
- Invalid or foreign Branch identifiers are rejected.
- Tenant and Platform scopes are rejected by Academy IAM.

### Delegation

- Administrators cannot assign roles outside their delegation.
- Administrators cannot assign roles outside their permitted scope.
- Self-elevation is denied unless explicitly permitted.
- Protected ownership authority cannot be granted through ordinary role assignment.

### Business Policies

- Course permission without Course ownership does not authorize an update.
- Enrollment access is evaluated by its owning module.
- Assessment and grading policies remain module-owned.
- Cross-Academy resources are denied.

### ASP.NET Core Integration

- Authorization does not rely solely on JWT role claims.
- Revoked permissions stop being effective within the defined consistency boundary.
- Missing Academy context denies access.
- Authorization handler failures do not produce permissive results.

## 15. Future Considerations

The following remain future extensions:

- Custom Academy role creation.
- Approval workflows for sensitive assignments.
- Time-limited delegation.
- More granular resource policies.
- Explicit role templates.
- Fine-grained administrative separation of duties.
- Additional organizational scopes if required by validated product needs.

These extensions MUST preserve the separation between account, membership, role, permission, assignment, and resource policy.

## 16. Final Decision

Academy IAM adopts explicit Academy membership and scoped role assignments.

An account is not authorized merely because it exists or authenticates successfully.

Authorization requires active membership, applicable role assignments, compatible scopes, explicit permissions, valid delegation where required, and resource-specific business policy evaluation.

There is no global `User.Role` property.

This decision is mandatory for the initial Academy IAM implementation.

---

**End of ADR-0022**
