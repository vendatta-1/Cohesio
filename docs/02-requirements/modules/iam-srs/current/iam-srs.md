# Identity and Access Management — Software Requirements Specification

| Field | Value |
|---|---|
| Document ID | COH-SRS-IAM |
| Version | 0.2 |
| Status | Draft |
| Date | 2026-12-11 |
| Module | Identity and Access Management |
| Product | Cohesio |

## 1. Purpose

Define the identity, authentication, account lifecycle, role assignment, permission, and delegation requirements of Cohesio.

Cohesio uses independent identity contexts for platform operators, Tenant administrators, and Academy users.

## 2. Identity Contexts

### 2.1 Platform IAM

Platform IAM serves Cohesio employees and authorized platform operators.

It owns:
- Platform operator accounts.
- Platform credentials and authentication.
- Platform roles and permissions.
- Platform sessions.
- Privileged access policies.
- Platform identity auditing.

Its persistence belongs to the Control Plane.

### 2.2 Tenant Administration IAM

Tenant Administration IAM serves customer-side administrators who manage their Tenant and its Academies.

It owns:
- Tenant administrator accounts.
- Tenant-level authentication and sessions.
- Tenant administration roles and permissions.
- Tenant-scoped role assignments.
- Tenant administration auditing.

Its persistence belongs to the Control Plane.

Tenant administrators are customer identities, not Cohesio platform operators.

Tenant Administration IAM must not become a shared Academy user store.

### 2.3 Academy IAM

Every Academy has its own independent IAM environment.

It owns:
- Academy-local accounts.
- Credentials and authentication.
- Academy roles and permissions.
- Role assignments and scopes.
- Invitations and account activation.
- Password recovery.
- MFA configuration.
- Academy sessions.
- Academy identity auditing.

Its persistence belongs to the owning Academy database.

## 3. Identity Isolation

- Platform, Tenant Administration, and Academy identities are separate contexts.
- An identity in one context does not automatically establish an identity in another.
- Each Academy authenticates users exclusively against its own identity store.
- The same human may have separate accounts in different Academies.
- The same email may exist in multiple Academy databases.
- Academy credentials, account status, roles, and permissions are independent between Academies.
- Tenant administrators do not authenticate as Academy users by virtue of their Tenant account.
- Platform operator privileges do not automatically grant Tenant or Academy permissions.
- No global Academy-user identity is required.

## 4. Authentication

### 4.1 Academy Authentication

- Academy context must be resolved before authentication.
- Authentication must use only the resolved Academy's identity store.
- Login must fail if the account does not exist in that Academy.
- Authentication must never fall back to another Academy.
- Academy sessions and tokens must be scoped to the owning Academy.

### 4.2 Tenant Authentication

- Tenant administrators authenticate through Tenant Administration IAM.
- Tenant authorization must be evaluated against the relevant Tenant.
- Tenant sessions must not be accepted as Academy sessions.
- Tenant administration must not require an Academy database to authenticate.

### 4.3 Platform Authentication

- Platform operators authenticate through Platform IAM.
- Platform sessions must not be accepted as Tenant or Academy sessions.
- Privileged platform access must follow stricter security policies.

## 5. Roles and Permissions

- Roles are named collections of permissions.
- Permissions represent explicit capabilities.
- Roles and permissions belong to their respective identity context.
- Academy roles and permissions are independently managed per Academy.
- Tenant roles and permissions are Tenant-scoped.
- Platform roles and permissions are platform-scoped.
- Role names alone do not establish resource access.
- Unknown permissions must not grant access.
- Permission identifiers must be stable and documented.

Illustrative Academy roles include Student, Instructor, Branch Administrator, and Academy Administrator.

These examples do not establish a mandatory global role catalogue.

## 6. Role Assignments

A role assignment grants a role to an identity within a defined authorization context and scope.

An assignment must support:

- Assignment identifier.
- Principal identifier.
- Role identifier.
- Scope type and scope identifier.
- Assigning actor.
- Assignment source.
- Assignment timestamp.
- Effective start.
- Optional effective end.
- Current status.
- Revocation information.

Assignments must have an auditable lifecycle.

Possible lifecycle states include:
- Pending.
- Active.
- Suspended.
- Revoked.
- Expired.

The exact state transitions will be defined in the authorization domain model.

Multiple role assignments may coexist for one account.

Revoking one assignment must not automatically revoke unrelated assignments.

## 7. Organizational Scope

Authorization assignments may be scoped to organizational resources.

Potential scopes include:
- Tenant.
- Academy.
- Branch.
- Department.
- Program.
- Course Offering.

The owning module defines the meaning and validation of its scope references.

Requirements:

- Scope must be explicit where restrictions apply.
- Scope references must belong to the appropriate organizational context.
- An assignment scoped to one Branch must not grant access to another Branch.
- Parent-level administration must not automatically grant every child-level permission.
- Broader administrative access must be explicitly delegated.

## 8. Delegation

Role assignment must be controlled by delegation policies.

Requirements:

- An actor may assign only roles they are authorized to delegate.
- The actor may grant only scopes within their delegation authority.
- A Branch Administrator cannot grant Academy-wide administrative authority by default.
- An Academy Administrator may provision Branch Administrators within the Academy when authorized.
- A Tenant Administrator may provision an initial Academy Administrator for an Academy belonging to their Tenant.
- Tenant administrators cannot directly create arbitrary Academy users or bypass Academy IAM policies.
- Platform administrators may provision Tenant administrators through authorized platform workflows.
- Privileged delegation changes must be auditable.
- Self-elevation and unauthorized privilege escalation must be prevented.

## 9. Registration and Invitations

### 9.1 Student Registration

An Academy may enable student self-registration according to its registration policy.

When enabled:
- The user registers through the Academy's domain.
- Academy IAM creates the local account.
- A server-controlled registration policy assigns the Student role.
- The user cannot choose arbitrary privileged roles.
- People creates or completes the Person and StudentProfile through the appropriate workflow.

### 9.2 Instructor Invitations

- An authorized administrator may invite an instructor within their permitted scope.
- The invitation contains the intended role and scope.
- The invitation does not immediately create an active role assignment.
- Acceptance must verify control of the invited identity.
- The system must check for an existing account within the same Academy.
- If an account already exists, the invitation must attach to that account after verification.
- A new account is created only when no existing account is matched and the invitation is accepted.
- The Instructor role assignment is activated through the authorized acceptance workflow.
- InstructorProfile creation or completion is handled by People.

### 9.3 Administrative Provisioning

- Platform administrators may provision Tenant administrator invitations.
- Tenant administrators may provision initial Academy Administrator invitations for Academies belonging to their Tenant.
- Academy administrators may provision Branch Administrator invitations within their Academy.
- Branch administrators may invite users within their delegated scope.
- Every provisioning action must validate the actor's delegation authority.

### 9.4 Invitation Security

- Invitations must be time-limited.
- Invitations must be single-use or safely idempotent.
- Invitation tokens must be protected.
- Invitation acceptance must validate the intended identity context, role, and scope.
- Existing account matching must not disclose account existence through public registration responses.

## 10. Multiple Roles and Experiences

- An Academy account may hold multiple role assignments.
- A person may have both StudentProfile and InstructorProfile.
- Becoming an instructor must not automatically delete student history.
- Assigning Instructor must not automatically revoke Student.
- Each assignment has an independent lifecycle.
- Available application experiences must be derived from active assignments and authorization policies.
- A user may access only the capabilities authorized by the selected experience and applicable permissions.
- The Academy may suspend or revoke a role independently.
- Business history must remain available according to the owning module's policies.

## 11. Role Assignment History and Analytics

The system must preserve role assignment lifecycle events.

Events should identify:
- Principal.
- Role.
- Scope.
- Actor.
- Assignment source.
- Effective dates.
- Activation and revocation events.

These records enable reporting such as:
- Current student and instructor populations.
- People holding both roles.
- Students who later became instructors.
- Role changes by Academy and Branch.
- Appointment history.

Analytics projections may be maintained centrally.

Central projections must not become an authentication or authorization authority.

## 12. Academy User Directory Projection

The Control Plane may maintain an Academy User Directory Projection.

Requirements:
- Academy IAM remains the source of truth.
- Identity is composite: (AcademyId, AcademyUserId).
- No passwords, password hashes, MFA secrets, refresh tokens, or recovery codes may be projected.
- Only approved operational and statistical fields may be synchronized.
- Projection updates must be asynchronous and resilient.
- Projection failures must not invalidate Academy-local operations.
- Consumers must support idempotency, retries, and reconciliation.
- Projection data must not authenticate or authorize Academy users.

## 13. Authorization and Resource Access

- Authorization is evaluated within the correct identity context.
- Roles provide permissions but do not bypass resource-level business rules.
- Scope restrictions must be enforced server-side.
- Business modules own resource-level authorization.
- Cross-Academy access is denied by default.
- Authorization must fail closed when required context or policy information cannot be established safely.

## 14. Auditing and Security

The system must audit:
- Authentication and authorization failures.
- Role and permission changes.
- Role assignment and revocation.
- Scope and delegation changes.
- Invitation creation and acceptance.
- Privileged administrative operations.
- Sensitive account lifecycle operations.

Audit records must identify the actor, action, context, affected resource, and timestamp where applicable.

## 15. Technology Direction

The initial implementation direction is ASP.NET Core Identity.

Platform IAM, Tenant Administration IAM, and Academy IAM may reuse technical implementation components, but must maintain independent stores, configurations, authentication contexts, and authorization boundaries.

## 16. Dependencies

- Tenancy and Academy provisioning.
- Control Plane database.
- Academy databases.
- People.
- Authorization foundation.
- Background processing and integration.
- Audit and observability.

## 17. Open Decisions

- Exact Tenant administrator roles and capabilities.
- Academy registration policy configuration.
- Role catalogue ownership and system roles.
- Custom Academy roles.
- Permission inheritance between scopes.
- Direct permission assignments.
- Delegation policy representation.
- Temporary assignments and expiration.
- Role activation and revocation workflows.
- Invitation expiry and recovery.
- MFA policies.
- Session and token lifecycle.
- Exact central projection fields and retention.
- Data retention and anonymization requirements.

## 18. Acceptance Principles

1. Platform, Tenant Administration, and Academy IAM are separate contexts.
2. Each Academy owns its own identity store.
3. Role assignments are scoped and independently managed.
4. Role delegation is explicitly authorized.
5. Existing users can receive additional roles without duplicate accounts.
6. Student and Instructor experiences can coexist.
7. Role assignment history is preserved.
8. Invitations and registration cannot grant arbitrary privileges.
9. Central projections are not authentication or authorization authorities.
10. Security-sensitive operations are auditable.
