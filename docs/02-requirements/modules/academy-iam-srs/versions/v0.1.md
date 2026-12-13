# Academy IAM — Software Requirements Specification

**Document ID:** COH-SRS-ACADEMY-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Academy Identity and Access Management  
**System:** Cohesio  
**Deployment Context:** Academy Data Plane

---

## 1. Purpose

This document defines the functional and non-functional requirements for Academy Identity and Access Management (Academy IAM).

Academy IAM manages the identities and authorization of users operating within one Academy.

Each Academy is an independently isolated educational platform with its own:

- User accounts.
- Authentication credentials.
- Identity lifecycle.
- Memberships and access status.
- Roles and permissions.
- Role assignments.
- Authorization policies.
- Security settings.
- Authentication sessions.

Academy IAM is responsible for establishing who can authenticate into an Academy and what that authenticated identity is authorized to do within that Academy.

It does not own the academic or organizational business records associated with those identities.

## 2. Scope

### 2.1 In Scope

Academy IAM includes:

1. Academy-local account management.
2. Authentication and credential management.
3. Account registration and activation.
4. Academy membership and access lifecycle.
5. Role and permission management.
6. Scoped role assignments.
7. Administrative invitations.
8. Student self-registration.
9. Instructor onboarding through authorized invitation.
10. Account recovery and security.
11. Session and token lifecycle.
12. Authorization evaluation.
13. Administrative delegation.
14. Audit and security events.
15. Integration with People.
16. Integration with Tenancy and Academy context resolution.
17. Integration with Notification and Audit.
18. Security and privacy controls.

### 2.2 Out of Scope

The following are not owned by Academy IAM:

- Tenant administrator accounts.
- Cohesio Platform operator accounts.
- Tenant subscriptions and billing.
- Academy, Tenant, or Branch creation.
- Person and specialized profile ownership.
- Student enrollment.
- Instructor teaching assignments.
- Course and curriculum management.
- Attendance and grading.
- Academic progress.
- Consortium membership.
- Joint Program participation.
- Learning content and assessment records.

These capabilities belong to their respective bounded contexts.

## 3. Architectural Context

### 3.1 Three Identity Contexts

Cohesio maintains three independent identity contexts.

| Identity Context | Responsibility | Persistence |
|---|---|---|
| Platform IAM | Cohesio employees and operators | Control Plane |
| Tenant Administration IAM | Customer-side Tenant administrators | Control Plane |
| Academy IAM | Users of an individual Academy | Academy database |

Academy IAM is independent from the other two contexts.

### 3.2 Academy Isolation

Each Academy owns its own Identity population.

The same email address may exist in multiple Academy databases.

An account in one Academy does not automatically authenticate into another Academy.

An account suspension, password change, MFA configuration, or role change in one Academy must not affect another Academy.

### 3.3 Shared Application Runtime

The initial platform may use a shared application codebase and runtime.

Academy resolution determines the target Academy context and its corresponding data plane.

The runtime must establish a trusted Academy context before executing Academy IAM operations.

A requested domain or Academy identifier is a locator, not proof of authorization.

### 3.4 Identity Technology

Academy IAM uses ASP.NET Core Identity.

Each Academy has independent Identity persistence.

No shared user store is introduced between Academies.

## 4. Domain Terminology

| Term | Definition |
|---|---|
| Academy Account | Authentication identity belonging to one Academy |
| Academy User | The authenticated identity represented by an Academy-local account |
| Academy Membership | The user's active or historical access relationship with an Academy |
| Person | A human record owned by the People module |
| PersonAccountLink | Association between a Person and an Academy account |
| Student Profile | Optional academic identity profile owned by People |
| Instructor Profile | Optional professional teaching profile owned by People |
| Role | Named collection of permissions |
| Permission | Explicit capability granted by a role |
| Role Assignment | Association between an account and a role within a defined scope |
| Scope | Boundary within which an authorization assignment is valid |
| Invitation | Controlled process for granting an account onboarding access |
| Delegation | Temporary or limited authority to assign roles or permissions |

## 5. Identity and Account Requirements

### 5.1 Academy Account

**ACA-IAM-IDENTITY-001**  
The system SHALL maintain Academy-local accounts independently for every Academy.

**ACA-IAM-IDENTITY-002**  
Every Academy account SHALL belong to exactly one Academy.

**ACA-IAM-IDENTITY-003**  
An Academy account SHALL NOT be shared across Academies.

**ACA-IAM-IDENTITY-004**  
The same email address MAY be used by different accounts in different Academies.

**ACA-IAM-IDENTITY-005**  
Email uniqueness SHALL be enforced according to the account identity policy within the same Academy.

**ACA-IAM-IDENTITY-006**  
Academy IAM SHALL maintain a stable account identifier that is never reassigned to another account.

**ACA-IAM-IDENTITY-007**  
Academy IAM SHALL distinguish authentication identifiers from contact information maintained by People.

**ACA-IAM-IDENTITY-008**  
Academy IAM SHALL use ASP.NET Core Identity for account and credential management.

**ACA-IAM-IDENTITY-009**  
An account MAY exist before a Person record is created or associated.

**ACA-IAM-IDENTITY-010**  
A Person MAY exist without an Academy account.

**ACA-IAM-IDENTITY-011**  
When an account is associated with a Person, the relationship SHALL be unique within the Academy.

**ACA-IAM-IDENTITY-012**  
The system SHALL prevent one Academy account from being linked to multiple Person records.

**ACA-IAM-IDENTITY-013**  
The system SHALL NOT automatically merge accounts or Person records based only on matching email addresses or names.

**ACA-IAM-IDENTITY-014**  
Account association and reassociation SHALL require authorized operations and appropriate identity verification.

### 5.2 Account Lifecycle

**ACA-IAM-IDENTITY-015**  
The system SHALL support account states:

- PendingActivation.
- Active.
- Suspended.
- Locked.
- Deactivated.

**ACA-IAM-IDENTITY-016**  
The system SHALL enforce account lifecycle restrictions during authentication and authorization.

**ACA-IAM-IDENTITY-017**  
Suspended accounts SHALL NOT perform normal Academy operations.

**ACA-IAM-IDENTITY-018**  
Account suspension SHALL NOT automatically delete or detach its associated Person.

**ACA-IAM-IDENTITY-019**  
Account deactivation SHALL NOT automatically delete academic records.

**ACA-IAM-IDENTITY-020**  
Account lifecycle changes SHALL be auditable.

**ACA-IAM-IDENTITY-021**  
The system SHALL distinguish temporary security lockout from administrative account suspension.

## 6. Authentication Requirements

**ACA-IAM-AUTH-001**  
Users SHALL authenticate against the Identity store of the resolved Academy.

**ACA-IAM-AUTH-002**  
Authentication SHALL NOT use Platform IAM or Tenant IAM credentials as a substitute for Academy credentials.

**ACA-IAM-AUTH-003**  
The system SHALL support secure password authentication.

**ACA-IAM-AUTH-004**  
The system SHALL support email confirmation before account activation where required by registration or invitation policy.

**ACA-IAM-AUTH-005**  
The system SHALL support secure password reset.

**ACA-IAM-AUTH-006**  
The system SHALL support configurable password policies subject to mandatory platform security minimums.

**ACA-IAM-AUTH-007**  
The system SHALL support account lockout and throttling against repeated authentication failures.

**ACA-IAM-AUTH-008**  
The system SHALL support configurable multi-factor authentication policies.

**ACA-IAM-AUTH-009**  
The system SHALL support session and refresh-token lifecycle management.

**ACA-IAM-AUTH-010**  
The system SHALL revoke or invalidate applicable sessions after security-sensitive account changes.

**ACA-IAM-AUTH-011**  
Authentication responses SHALL NOT disclose whether an unregistered email exists.

**ACA-IAM-AUTH-012**  
The system SHALL use secure, short-lived, single-use tokens for account recovery and confirmation.

**ACA-IAM-AUTH-013**  
Authentication tokens SHALL be issued for the correct Academy context.

**ACA-IAM-AUTH-014**  
A token issued for one Academy SHALL NOT authorize access to another Academy.

## 7. Academy Membership Requirements

### 7.1 Membership Model

Academy Membership represents the relationship between an Academy account and its access to the Academy.

It is distinct from Tenant Membership.

**ACA-IAM-MEM-001**  
Every active Academy account SHALL have an Academy membership.

**ACA-IAM-MEM-002**  
Academy membership SHALL be associated with exactly one Academy account and one Academy.

**ACA-IAM-MEM-003**  
The system SHALL maintain membership lifecycle independently from account lifecycle.

**ACA-IAM-MEM-004**  
The system SHALL support membership states:

- Pending.
- Active.
- Suspended.
- Revoked.

**ACA-IAM-MEM-005**  
A suspended membership SHALL prevent normal Academy access even if the account itself is active.

**ACA-IAM-MEM-006**  
Revoking membership SHALL NOT automatically delete the account or Person record.

**ACA-IAM-MEM-007**  
Membership lifecycle changes SHALL be audited.

**ACA-IAM-MEM-008**  
The system SHALL prevent an account from gaining access to another Academy through membership manipulation.

### 7.2 Branch Context

**ACA-IAM-MEM-009**  
The system SHALL support authorization assignments scoped to a Branch.

**ACA-IAM-MEM-010**  
Branch ownership and lifecycle SHALL be resolved through the authoritative Academy organizational context.

**ACA-IAM-MEM-011**  
An account's access to one Branch SHALL NOT automatically grant access to another Branch.

**ACA-IAM-MEM-012**  
The system SHALL validate that the requested Branch belongs to the authenticated Academy.

## 8. Roles and Permissions

### 8.1 Role-Based Authorization

**ACA-IAM-RBAC-001**  
The system SHALL use scoped Role-Based Access Control.

**ACA-IAM-RBAC-002**  
A role SHALL represent a collection of explicit permissions.

**ACA-IAM-RBAC-003**  
Permissions SHALL represent individual capabilities.

**ACA-IAM-RBAC-004**  
The system SHALL support multiple role assignments for one account.

**ACA-IAM-RBAC-005**  
Role assignments SHALL identify the account, role, scope, assigner, and lifecycle.

**ACA-IAM-RBAC-006**  
The system SHALL support assignment states:

- Pending.
- Active.
- Suspended.
- Revoked.
- Expired.

**ACA-IAM-RBAC-007**  
The system SHALL enforce assignment effective dates and expiration.

**ACA-IAM-RBAC-008**  
The system SHALL prevent unauthorized role assignment and privilege escalation.

**ACA-IAM-RBAC-009**  
Role assignment changes SHALL be auditable.

**ACA-IAM-RBAC-010**  
The system SHALL support role and permission changes without requiring account recreation.

### 8.2 Initial Scope Types

The initial Academy IAM scope model SHALL support:

- Academy.
- Branch.
- Resource.

Academy scope represents authority across the Academy.

Branch scope represents authority within one Branch.

Resource scope represents authority over a specific resource where supported by the owning module.

**ACA-IAM-RBAC-011**  
A Branch-scoped assignment SHALL NOT automatically authorize operations in other Branches.

**ACA-IAM-RBAC-012**  
Resource-specific business policies SHALL remain owned by the relevant business module.

**ACA-IAM-RBAC-013**  
The system SHALL fail closed when the requested scope cannot be validated.

### 8.3 Built-In Roles

The initial role catalog SHALL consider the following roles:

- Academy Owner.
- Academy Administrator.
- Academy Security Administrator.
- Academy User Administrator.
- Branch Administrator.
- Instructor.
- Student.
- Academic Coordinator.
- Auditor.

The role catalog is an initial product baseline, not a requirement that every Academy must activate every role.

**ACA-IAM-RBAC-014**  
The system SHALL distinguish protected ownership authority from ordinary assignable roles.

**ACA-IAM-RBAC-015**  
The system SHALL prevent removal of the last required protected Academy owner or equivalent recovery authority.

**ACA-IAM-RBAC-016**  
An Academy administrator SHALL NOT automatically receive Platform IAM or Tenant IAM permissions.

**ACA-IAM-RBAC-017**  
A Branch Administrator SHALL NOT automatically receive Academy-wide authority.

**ACA-IAM-RBAC-018**  
Student and Instructor roles SHALL be independently assignable and may coexist on the same account.

### 8.4 Delegation

**ACA-IAM-RBAC-019**  
The system SHALL support controlled delegation of role assignment authority.

**ACA-IAM-RBAC-020**  
Delegation SHALL be limited by the delegator's own permissions and scope.

**ACA-IAM-RBAC-021**  
The system SHALL support delegation expiration and revocation.

**ACA-IAM-RBAC-022**  
Revoked or expired delegation SHALL NOT authorize new assignments.

**ACA-IAM-RBAC-023**  
Delegation SHALL NOT permit assignment of protected ownership authority through ordinary role assignment.

## 9. Registration and Onboarding

### 9.1 Student Self-Registration

**ACA-IAM-REG-001**  
The system SHALL support Academy-configured student self-registration.

**ACA-IAM-REG-002**  
Student registration SHALL be controlled by Academy registration policy.

**ACA-IAM-REG-003**  
Where student self-registration is enabled, the system SHALL assign the Student role through a server-controlled registration policy.

**ACA-IAM-REG-004**  
The user SHALL NOT be allowed to select arbitrary privileged roles during registration.

**ACA-IAM-REG-005**  
The system SHALL create or associate a Person record through the People module after the required registration and verification steps.

**ACA-IAM-REG-006**  
The registration process SHALL be idempotent and safe against duplicate submissions.

**ACA-IAM-REG-007**  
The system SHALL NOT reveal whether an email address already has an account.

**ACA-IAM-REG-008**  
The Academy SHALL be able to disable, restrict, or require approval for student self-registration.

### 9.2 Instructor Onboarding

**ACA-IAM-REG-009**  
Instructor onboarding SHALL require an invitation or another explicitly authorized administrative process.

**ACA-IAM-REG-010**  
An ordinary public registration flow SHALL NOT allow a user to self-assign Instructor privileges.

**ACA-IAM-REG-011**  
An authorized Academy administrator SHALL be able to initiate an Instructor invitation.

**ACA-IAM-REG-012**  
The invitation process SHALL check for an existing account within the same Academy without disclosing account existence through public responses.

**ACA-IAM-REG-013**  
When the invitee already has an account in the same Academy, the verified invitation SHALL associate the existing account rather than create a duplicate account.

**ACA-IAM-REG-014**  
Instructor role assignment SHALL be governed by Academy authorization policy.

**ACA-IAM-REG-015**  
Instructor onboarding SHALL create or update the Instructor Profile through the People module.

**ACA-IAM-REG-016**  
Instructor onboarding SHALL NOT automatically remove an existing Student role.

**ACA-IAM-REG-017**  
An account MAY simultaneously hold Student and Instructor roles.

**ACA-IAM-REG-018**  
Instructor profile creation SHALL NOT automatically create teaching assignments.

### 9.3 Multiple Experiences

**ACA-IAM-REG-019**  
The system SHALL support accounts with multiple independently assigned roles.

**ACA-IAM-REG-020**  
The system SHALL expose only experiences authorized by the account's current role assignments and policies.

**ACA-IAM-REG-021**  
Users with both Student and Instructor access MAY switch between authorized experiences.

**ACA-IAM-REG-022**  
Removing one role SHALL NOT automatically remove another independent role.

**ACA-IAM-REG-023**  
Role history SHALL be preserved for reporting and audit purposes.

## 10. People Integration

### 10.1 Ownership Boundaries

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- Person lifecycle.
- PersonAccountLink.

Academy IAM owns:

- Account.
- Credentials.
- Account lifecycle.
- Membership.
- Roles.
- Permissions.
- Role assignments.
- Authentication and authorization.

**ACA-IAM-PEOPLE-001**  
Academy IAM SHALL reference Person through explicit People integration contracts.

**ACA-IAM-PEOPLE-002**  
Academy IAM SHALL NOT own Person or specialized profile persistence.

**ACA-IAM-PEOPLE-003**  
People SHALL NOT store authentication credentials or password hashes.

**ACA-IAM-PEOPLE-004**  
PersonAccountLink SHALL associate at most one Person with one Academy account.

**ACA-IAM-PEOPLE-005**  
An account MAY exist without a PersonAccountLink during onboarding.

**ACA-IAM-PEOPLE-006**  
A Person MAY exist without an account.

**ACA-IAM-PEOPLE-007**  
Association SHALL be verified and auditable.

**ACA-IAM-PEOPLE-008**  
Account suspension SHALL NOT automatically change Person or profile lifecycle.

**ACA-IAM-PEOPLE-009**  
Role removal SHALL NOT automatically delete StudentProfile or InstructorProfile.

**ACA-IAM-PEOPLE-010**  
Account and Person lifecycle operations SHALL NOT cascade-delete academic history.

## 11. Academy Administration

**ACA-IAM-ADMIN-001**  
Authorized Academy administrators SHALL be able to manage Academy-local accounts.

**ACA-IAM-ADMIN-002**  
Authorized administrators SHALL be able to invite users.

**ACA-IAM-ADMIN-003**  
Authorized administrators SHALL be able to activate, suspend, and revoke memberships.

**ACA-IAM-ADMIN-004**  
Authorized administrators SHALL be able to assign and revoke roles within their delegation authority.

**ACA-IAM-ADMIN-005**  
Administrators SHALL NOT be able to manage accounts belonging to another Academy.

**ACA-IAM-ADMIN-006**  
Administrative operations SHALL be audited.

**ACA-IAM-ADMIN-007**  
The system SHALL enforce protected ownership and recovery constraints.

**ACA-IAM-ADMIN-008**  
Academy administrators SHALL NOT modify Tenant or Platform IAM identities.

## 12. Security Requirements

**ACA-IAM-SEC-001**  
Every authenticated request SHALL be associated with a trusted Academy context.

**ACA-IAM-SEC-002**  
Academy context resolution SHALL NOT rely solely on client-supplied identifiers.

**ACA-IAM-SEC-003**  
The system SHALL validate that every account, membership, role assignment, and requested resource belongs to the resolved Academy.

**ACA-IAM-SEC-004**  
The system SHALL prevent Broken Object Level Authorization.

**ACA-IAM-SEC-005**  
The system SHALL prevent privilege escalation through client-controlled role or scope values.

**ACA-IAM-SEC-006**  
The system SHALL apply rate limits to authentication, recovery, and invitation operations.

**ACA-IAM-SEC-007**  
Sensitive operations SHALL require appropriate authorization and, where configured, step-up authentication.

**ACA-IAM-SEC-008**  
Credentials, recovery codes, raw invitation tokens, and refresh tokens SHALL NOT be written to ordinary logs.

**ACA-IAM-SEC-009**  
The system SHALL maintain security audit records for authentication and privileged authorization changes.

**ACA-IAM-SEC-010**  
The system SHALL invalidate applicable authorization caches after account, membership, or role assignment changes.

**ACA-IAM-SEC-011**  
Authorization SHALL fail closed when authoritative identity or scope information cannot be established.

**ACA-IAM-SEC-012**  
Academy IAM SHALL NOT trust authorization decisions supplied by another Academy.

**ACA-IAM-SEC-013**  
Academy IAM SHALL NOT expose authentication secrets to the Control Plane.

## 13. Integration Requirements

### 13.1 Tenancy

**ACA-IAM-INT-001**  
Academy IAM SHALL receive trusted Academy context from the platform's Academy resolution mechanism.

**ACA-IAM-INT-002**  
Academy IAM SHALL validate Academy operational availability through an authoritative contract where required.

**ACA-IAM-INT-003**  
Academy IAM SHALL NOT own Academy lifecycle.

### 13.2 People

**ACA-IAM-INT-004**  
Academy IAM SHALL use People contracts for Person association and profile-related workflows.

### 13.3 Notification

**ACA-IAM-INT-005**  
Invitation, confirmation, and recovery notifications SHALL use the Notification integration contract.

### 13.4 Audit

**ACA-IAM-INT-006**  
Security-sensitive operations SHALL publish or persist auditable events.

### 13.5 Control Plane

**ACA-IAM-INT-007**  
Academy IAM SHALL NOT depend on Tenant IAM for local authentication.

**ACA-IAM-INT-008**  
Control Plane projections SHALL NOT become authoritative for Academy authentication or authorization.

**ACA-IAM-INT-009**  
The Control Plane MAY receive approved, minimized account-directory events for management and analytics.

**ACA-IAM-INT-010**  
Directory synchronization failure SHALL NOT invalidate local Academy account operations.

## 14. Data and Persistence Requirements

**ACA-IAM-DATA-001**  
Each Academy SHALL persist its own IAM data within its Academy database.

**ACA-IAM-DATA-002**  
Academy IAM SHALL own its Identity persistence and migrations.

**ACA-IAM-DATA-003**  
Academy IAM SHALL maintain referential integrity for its local identity and authorization records.

**ACA-IAM-DATA-004**  
External module references SHALL use explicit identifiers and contracts rather than cross-module database ownership.

**ACA-IAM-DATA-005**  
The system SHALL maintain concurrency protection for sensitive authorization changes.

**ACA-IAM-DATA-006**  
The system SHALL preserve role assignment history according to retention policy.

**ACA-IAM-DATA-007**  
The system SHALL support independent Academy database backup and restoration.

**ACA-IAM-DATA-008**  
Restoring one Academy database SHALL NOT require restoring another Academy database.

**ACA-IAM-DATA-009**  
The system SHALL NOT assume distributed ACID transactions across Academy modules or the Control Plane.

**ACA-IAM-DATA-010**  
Reliable asynchronous integration SHALL use idempotent message processing and reconciliation where required.

## 15. Non-Functional Requirements

### 15.1 Performance

- Authentication and authorization must meet the platform's defined API latency objectives.
- Authorization evaluation should avoid unnecessary database round trips.
- Caching may improve performance but must not become the source of truth.
- Cache staleness for revocation-sensitive decisions must be bounded.

### 15.2 Availability

- Academy IAM failures must not silently grant access.
- Temporary notification failures must not corrupt account or invitation state.
- Integration failures must be observable and recoverable.
- Local account operations should remain available when non-critical Control Plane projections fail.

### 15.3 Scalability

- IAM data must remain isolated per Academy.
- Indexes must support account lookup, membership resolution, role evaluation, and audit queries.
- The architecture must support future dedicated Academy infrastructure without changing identity ownership.

### 15.4 Maintainability

- Domain rules must remain independent of ASP.NET Core Identity implementation details.
- Authorization policies must be testable independently.
- Module contracts must be explicit.
- Security-sensitive operations must have automated tests.

### 15.5 Privacy

- Only approved identity fields may be projected to the Control Plane.
- Credentials and authentication secrets must never be projected.
- Personal information must be minimized in audit and operational logs.
- Retention and erasure behavior must follow approved privacy policy.

## 16. Initial Acceptance Criteria

The initial Academy IAM capability is acceptable when:

1. Every Academy has an independent Identity population.
2. Accounts cannot authenticate across Academies.
3. Account and membership lifecycles are independent.
4. Multiple roles can coexist on one account.
5. Scoped authorization works for Academy, Branch, and Resource.
6. Student self-registration follows Academy policy.
7. Instructor onboarding requires authorized invitation.
8. Existing accounts can accept verified invitations without duplication.
9. Student and Instructor roles can coexist.
10. People integration preserves ownership boundaries.
11. Role assignment and delegation are constrained.
12. Authentication and privileged changes are auditable.
13. Cross-Academy access is denied by default.
14. Required security and integration tests pass.

## 17. Open Decisions

The following decisions require explicit resolution before their respective implementation phases:

1. Whether an Academy Account may have more than one AcademyMembership in the initial model. The current preferred model is one membership per account per Academy.
2. Whether Academy ownership is represented by a protected ownership record, a protected role assignment, or both.
3. How the initial Academy Owner is established during Academy provisioning.
4. Whether custom roles are supported in the first release.
5. Whether role assignment requires dual approval for selected privileged roles.
6. Default MFA requirements for administrators and instructors.
7. Whether student self-registration requires email verification, manual approval, or both.
8. Whether instructor invitations may be issued to an existing account without requiring a new email confirmation when the account is already verified.
9. Whether a user can hold multiple Branch-scoped assignments for the same role.
10. Whether Branch-level access is inherited from Academy-level roles by default. The preferred default is explicit permission-based inheritance, not implicit unrestricted access.
11. Whether Academy IAM supports external identity providers in the initial release.
12. Session duration, refresh-token rotation, and step-up authentication policies.
13. Account deletion, retention, and privacy erasure rules.
14. How Academy Owner recovery works when no active owner remains.
15. Which account-directory fields may be projected to the Control Plane.

Open decisions must be recorded and resolved through the appropriate ADR or requirements update before implementation makes them permanent.

---

**End of Document**
