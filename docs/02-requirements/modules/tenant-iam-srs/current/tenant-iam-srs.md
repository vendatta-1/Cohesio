# Tenant Administration IAM — Software Requirements Specification

**Document ID:** COH-SRS-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio  
**Deployment Boundary:** Control Plane

---

## 1. Purpose

This document defines the functional and non-functional requirements for Tenant Administration IAM.

Tenant Administration IAM manages the identities, authentication, authorization, role assignments, and administrative access of customer-side administrators operating within Cohesio Tenants.

It provides a secure administrative identity boundary between Cohesio platform operators and the educational organizations using the platform.

Tenant Administration IAM is responsible for customer-side administrative access to the Control Plane. It is not responsible for Academy user authentication or academic authorization.

## 2. Scope

### 2.1 In Scope

- Tenant administrator identities and accounts.
- Tenant administrator authentication.
- Account activation, suspension, and deactivation.
- Tenant-scoped role definitions and assignments.
- Explicit permission management.
- Scope-aware authorization.
- Administrative delegation.
- Tenant administrator invitations.
- Initial Academy Administrator provisioning requests.
- Tenant-level security policies.
- Tenant administrative sessions and recovery.
- Tenant administrative audit events.
- Integration with Tenancy, Subscription and Billing, and Academy IAM.
- Secure access to Tenant-owned administrative capabilities.

### 2.2 Out of Scope

- Cohesio employee and operator identities.
- Platform IAM roles and permissions.
- Academy user accounts and credentials.
- Academy-local role assignments.
- Student and Instructor identities.
- Academic business permissions.
- Academy operational authorization.
- Subscription payment processing.
- Platform emergency access.
- Direct access to Academy databases.

These responsibilities belong to their respective bounded contexts.

## 3. Architectural Context

Cohesio maintains three independent identity contexts:

1. Platform IAM — Cohesio operators in the Control Plane.
2. Tenant Administration IAM — customer-side Tenant administrators in the Control Plane.
3. Academy IAM — users belonging to an individual Academy and stored in that Academy's database.

Tenant Administration IAM must not reuse Platform IAM accounts or Academy IAM accounts as its identity source.

A Tenant administrator operates within one or more explicitly authorized Tenant scopes.

A Tenant may own multiple Academies. Tenant administrators may receive permissions at Tenant scope or narrower Academy scopes.

Tenant Administration IAM may initiate an Academy Administrator invitation. The target Academy IAM remains responsible for creating and activating the actual Academy account.

## 4. Terminology

| Term | Definition |
|---|---|
| Tenant Administrator | A customer-side identity authorized to administer a Tenant. |
| Tenant Account | Authentication account used by a Tenant administrator in the Control Plane. |
| Tenant Membership | Association between a Tenant account and a Tenant. |
| Tenant Role | Named collection of Tenant Administration permissions. |
| Permission | Explicit capability that can be granted through a role. |
| Scope | Boundary within which an authorization assignment applies. |
| Role Assignment | Association of an identity, role, and scope. |
| Delegation | Authority granted to an administrator to assign eligible roles or scopes. |
| Academy Provisioning Invitation | A controlled request to invite an administrator into a specific Academy. |
| Control Plane | Central Cohesio administrative environment. |
| Academy IAM | Identity and authorization context owned by an individual Academy. |

## 5. Actors

### 5.1 Tenant Owner

The customer-side authority responsible for the Tenant's administrative ownership.

The Tenant Owner may perform initial administrative setup and assign eligible administrative responsibilities.

Ownership must not automatically imply unrestricted access to every platform capability.

### 5.2 Tenant Administrator

A customer-side administrator with explicitly assigned permissions within a Tenant or one of its Academies.

### 5.3 Tenant Billing Administrator

An administrator with permissions related to subscription visibility, billing records, and commercial administration.

This role does not automatically grant academic or security administration permissions.

### 5.4 Academy Provisioning Administrator

An administrator permitted to initiate and manage Academy Administrator invitations for Academies within an authorized Tenant scope.

### 5.5 Academy Administrator

An identity created and managed by the target Academy's own IAM.

An Academy Administrator is not a Tenant Administration IAM account merely because their invitation originated from a Tenant administrator.

### 5.6 Cohesio Platform Operator

A Cohesio employee or authorized operator managed by Platform IAM.

Platform operators are outside the scope of this specification.

## 6. Identity and Membership Requirements

### 6.1 Account Identity

**TEN-IAM-IDENTITY-001**  
The system shall maintain a Tenant Administration identity population independent of Platform IAM and Academy IAM.

**TEN-IAM-IDENTITY-002**  
The system shall maintain a distinct Tenant Account for each registered Tenant administrator identity.

**TEN-IAM-IDENTITY-003**  
The system shall support a Tenant Membership association between a Tenant Account and a Tenant.

**TEN-IAM-IDENTITY-004**  
A Tenant Account shall not gain access to a Tenant merely because the account exists.

**TEN-IAM-IDENTITY-005**  
Access to a Tenant shall require an active Tenant Membership and applicable authorization assignments.

**TEN-IAM-IDENTITY-006**  
The system shall support one Tenant Account having explicitly authorized memberships in multiple Tenants, subject to the platform's account-linking and security policies.

**TEN-IAM-IDENTITY-007**  
A Tenant Membership shall retain its own lifecycle independently of the Tenant Account lifecycle.

**TEN-IAM-IDENTITY-008**  
Suspending one Tenant Membership shall not automatically suspend the same account's other authorized Tenant Memberships.

**TEN-IAM-IDENTITY-009**  
Tenant administrator login identifiers shall be unique within the Tenant Administration identity population.

**TEN-IAM-IDENTITY-010**  
Tenant contact information shall be distinguishable from authentication identifiers.

### 6.2 Account Lifecycle

**TEN-IAM-IDENTITY-011**  
The system shall support PendingActivation, Active, Suspended, and Deactivated account states.

**TEN-IAM-IDENTITY-012**  
Newly invited Tenant administrators shall remain PendingActivation until the required activation and verification steps are completed.

**TEN-IAM-IDENTITY-013**  
Suspended accounts shall not authenticate successfully.

**TEN-IAM-IDENTITY-014**  
Deactivated accounts shall not authenticate successfully.

**TEN-IAM-IDENTITY-015**  
Account lifecycle changes shall be auditable.

**TEN-IAM-IDENTITY-016**  
Account suspension shall not silently delete Tenant Memberships or historical administrative records.

### 6.3 Tenant Membership Lifecycle

**TEN-IAM-IDENTITY-017**  
The system shall support Pending, Active, Suspended, and Revoked membership states.

**TEN-IAM-IDENTITY-018**  
A membership shall identify the Tenant to which it belongs.

**TEN-IAM-IDENTITY-019**  
A membership shall not grant access to another Tenant.

**TEN-IAM-IDENTITY-020**  
Membership activation and revocation shall be authorized and audited operations.

**TEN-IAM-IDENTITY-021**  
The system shall prevent ordinary administrators from removing the final required Tenant ownership or administrative authority without an approved transfer or recovery process.

## 7. Authentication Requirements

**TEN-IAM-AUTH-001**  
The system shall use ASP.NET Core Identity for Tenant Administration authentication.

**TEN-IAM-AUTH-002**  
Tenant Administration credentials shall be stored separately from Platform IAM and Academy IAM credentials.

**TEN-IAM-AUTH-003**  
The system shall support secure password-based authentication.

**TEN-IAM-AUTH-004**  
The system shall support configurable password policies.

**TEN-IAM-AUTH-005**  
The system shall support email verification where required by the account activation policy.

**TEN-IAM-AUTH-006**  
The system shall support password recovery through verified recovery channels.

**TEN-IAM-AUTH-007**  
Password recovery shall not disclose whether a particular account exists.

**TEN-IAM-AUTH-008**  
The system shall support configurable account lockout and failed-login protection.

**TEN-IAM-AUTH-009**  
The system shall support configurable multi-factor authentication policies.

**TEN-IAM-AUTH-010**  
The system shall support session expiration and revocation.

**TEN-IAM-AUTH-011**  
The system shall revoke or invalidate affected sessions when an account is suspended or deactivated.

**TEN-IAM-AUTH-012**  
Authentication shall not itself imply authorization to administer a Tenant.

**TEN-IAM-AUTH-013**  
The system shall record security-relevant authentication events.

**TEN-IAM-AUTH-014**  
The system shall protect against credential stuffing, brute-force attempts, and session fixation.

## 8. Authorization Requirements

### 8.1 Permission Model

**TEN-IAM-AUTHZ-001**  
The system shall use role-based authorization with explicit permission identifiers.

**TEN-IAM-AUTHZ-002**  
A Tenant Role shall represent a named collection of permissions.

**TEN-IAM-AUTHZ-003**  
Permissions shall represent explicit administrative capabilities.

**TEN-IAM-AUTHZ-004**  
Role assignments shall identify the assigned account, Tenant Membership, role, scope, assigner, and lifecycle.

**TEN-IAM-AUTHZ-005**  
The system shall support multiple simultaneous role assignments for the same Tenant administrator.

**TEN-IAM-AUTHZ-006**  
The system shall not rely on a single global Tenant administrator role property.

**TEN-IAM-AUTHZ-007**  
The system shall evaluate authorization using the requested resource, operation, active membership, applicable assignments, and current scope.

**TEN-IAM-AUTHZ-008**  
Authorization shall be enforced server-side.

**TEN-IAM-AUTHZ-009**  
Client-supplied Tenant or Academy identifiers shall never independently establish authorization.

**TEN-IAM-AUTHZ-010**  
The system shall deny access when the required authorization context cannot be established.

### 8.2 Supported Scopes

The initial Tenant Administration authorization model shall support:

- Tenant.
- Academy.
- Resource.

Tenant scope applies to authorized Tenant-level administration.

Academy scope applies only to a specific Academy belonging to the relevant Tenant.

Resource scope applies to a specific resource where resource-level authorization is required.

Branch-specific permissions and additional hierarchy levels may be introduced through a future authorization extension.

**TEN-IAM-AUTHZ-011**  
An Academy-scoped assignment shall not authorize operations against another Academy.

**TEN-IAM-AUTHZ-012**  
An Academy-scoped assignment shall require the target Academy to belong to the Tenant associated with the active Tenant Membership.

**TEN-IAM-AUTHZ-013**  
The system shall validate Tenant-to-Academy ownership through trusted Tenancy data.

**TEN-IAM-AUTHZ-014**  
The system shall not interpret a Tenant-scoped assignment as permission to perform every possible operation within the Tenant.

**TEN-IAM-AUTHZ-015**  
Resource-level business policies shall remain owned by the module responsible for the resource.

### 8.3 Initial Permission Categories

The initial permission catalog shall distinguish:

| Category | Example capabilities |
|---|---|
| Tenant administration | View and manage Tenant administrative settings. |
| Tenant administrators | Invite, view, suspend, and manage Tenant administrators. |
| Role administration | View roles and manage eligible assignments. |
| Academy administration | View and manage Academies within authorized scope. |
| Academy provisioning | Initiate and manage Academy provisioning requests and invitations. |
| Domain administration | View and manage Academy domain configuration where permitted. |
| Subscription administration | View subscription and commercial status. |
| Billing administration | View billing records and permitted billing operations. |
| Audit access | View authorized Tenant administrative audit records. |
| Security administration | Manage permitted Tenant-level security settings. |

**TEN-IAM-AUTHZ-016**  
The system shall maintain a stable permission catalog with explicit identifiers.

**TEN-IAM-AUTHZ-017**  
The system shall distinguish commercial entitlements from authorization permissions.

**TEN-IAM-AUTHZ-018**  
Subscription entitlements shall not independently grant administrative permissions.

**TEN-IAM-AUTHZ-019**  
The system shall prevent Tenant administrators from assigning permissions outside their delegation authority.

## 9. Role Management and Delegation

**TEN-IAM-ROLE-001**  
The system shall support Tenant-scoped role definitions.

**TEN-IAM-ROLE-002**  
The system shall support role-permission associations.

**TEN-IAM-ROLE-003**  
The system shall support system-defined Tenant roles.

**TEN-IAM-ROLE-004**  
The system shall support controlled custom Tenant roles where permitted by platform policy.

**TEN-IAM-ROLE-005**  
The system shall prevent unauthorized modification of protected system-defined roles.

**TEN-IAM-ROLE-006**  
The system shall support role assignment states Pending, Active, Suspended, Revoked, and Expired.

**TEN-IAM-ROLE-007**  
Role assignments shall retain assignment and revocation history.

**TEN-IAM-ROLE-008**  
The system shall support effective-from and effective-until timestamps where required.

**TEN-IAM-ROLE-009**  
The system shall support administrative delegation.

**TEN-IAM-ROLE-010**  
Delegation shall constrain which roles, permissions, and scopes an administrator may assign.

**TEN-IAM-ROLE-011**  
An administrator shall not grant a role or scope beyond their own delegation authority.

**TEN-IAM-ROLE-012**  
The system shall support revocation and expiration of delegation.

**TEN-IAM-ROLE-013**  
Changes to roles, permissions, assignments, and delegation shall be audited.

**TEN-IAM-ROLE-014**  
The system shall prevent an administrator from unintentionally removing the final required Tenant administrative authority.

## 10. Tenant Administrator Invitation Requirements

**TEN-IAM-INV-001**  
The system shall allow authorized Tenant administrators to invite additional Tenant administrators.

**TEN-IAM-INV-002**  
An invitation shall identify its target Tenant.

**TEN-IAM-INV-003**  
An invitation shall identify the intended administrative role or initial role assignment.

**TEN-IAM-INV-004**  
The system shall verify that the inviter is authorized to assign the proposed role and scope.

**TEN-IAM-INV-005**  
Invitations shall use secure, single-purpose, time-limited tokens.

**TEN-IAM-INV-006**  
Invitation acceptance shall verify control of the intended communication channel.

**TEN-IAM-INV-007**  
An invitation shall not grant active administrative access before successful acceptance and required verification.

**TEN-IAM-INV-008**  
The system shall support invitation expiration, revocation, and reissuance.

**TEN-IAM-INV-009**  
The system shall audit invitation creation, delivery attempts, acceptance, expiration, and revocation.

**TEN-IAM-INV-010**  
The system shall prevent invitation replay and duplicate acceptance.

## 11. Academy Administrator Provisioning Requirements

### 11.1 Provisioning Boundary

Tenant Administration IAM may initiate an invitation for an Academy Administrator, but it shall not create or manage the resulting Academy identity.

The target Academy IAM owns the actual Academy account, credentials, authentication, roles, and permissions.

### 11.2 Requirements

**TEN-IAM-PROV-001**  
The system shall allow an authorized Tenant administrator to initiate an Academy Administrator invitation for an Academy within their authorized Tenant scope.

**TEN-IAM-PROV-002**  
The system shall verify that the target Academy belongs to the Tenant associated with the active administrative context.

**TEN-IAM-PROV-003**  
The provisioning request shall identify the target Tenant, Academy, intended invitee, inviter, and requested initial Academy administrative role.

**TEN-IAM-PROV-004**  
The requested initial Academy role shall be validated against an allowed provisioning policy.

**TEN-IAM-PROV-005**  
Tenant Administration IAM shall not create Academy credentials, password hashes, MFA secrets, or Academy authentication sessions.

**TEN-IAM-PROV-006**  
The target Academy IAM shall validate and accept the provisioning request before creating the Academy invitation or account.

**TEN-IAM-PROV-007**  
The target Academy IAM shall remain authoritative for Academy identity creation and activation.

**TEN-IAM-PROV-008**  
The provisioning workflow shall be asynchronous and resilient to temporary communication failures.

**TEN-IAM-PROV-009**  
Provisioning messages shall support idempotent processing.

**TEN-IAM-PROV-010**  
The system shall track provisioning request status independently of the Academy account lifecycle.

**TEN-IAM-PROV-011**  
The system shall support provisioning request states Pending, Submitted, Accepted, Rejected, Failed, Expired, and Cancelled.

**TEN-IAM-PROV-012**  
The system shall not interpret a successful request submission as proof that an Academy account has been created.

**TEN-IAM-PROV-013**  
The system shall record the result returned by the target Academy IAM without storing its credentials or authentication secrets.

**TEN-IAM-PROV-014**  
A Tenant administrator shall only view provisioning requests within their authorized Tenant and Academy scopes.

**TEN-IAM-PROV-015**  
Revoking a provisioning request shall not automatically revoke an already activated Academy account.

**TEN-IAM-PROV-016**  
Subsequent Academy account suspension, role changes, and deactivation shall be governed by Academy IAM and applicable Academy administration policies.

## 12. Tenant and Academy Administration Boundaries

**TEN-IAM-BOUND-001**  
Tenant administrators shall only administer Tenants for which they hold active membership and applicable authorization.

**TEN-IAM-BOUND-002**  
Tenant administrators shall only administer Academies belonging to an authorized Tenant.

**TEN-IAM-BOUND-003**  
Tenant administrators shall not access another Tenant's administrative data through identifier manipulation.

**TEN-IAM-BOUND-004**  
Tenant administrators shall not gain access to Academy academic records merely by holding Tenant-level administrative permissions.

**TEN-IAM-BOUND-005**  
Tenant-level management permissions shall not automatically grant Academy-local permissions.

**TEN-IAM-BOUND-006**  
Academy administrators shall not automatically become Tenant administrators.

**TEN-IAM-BOUND-007**  
Tenant Administration IAM shall not authenticate Academy users.

**TEN-IAM-BOUND-008**  
Tenant Administration IAM shall not issue Academy authorization decisions.

**TEN-IAM-BOUND-009**  
The system shall enforce Tenant and Academy lifecycle restrictions using authoritative Tenancy state.

**TEN-IAM-BOUND-010**  
A suspended Tenant shall not be administratively operated as if it were active, except for explicitly permitted recovery, billing, or support-related actions.

**TEN-IAM-BOUND-011**  
A suspended or inactive Academy shall not be treated as operationally active solely because an administrator has an active role assignment.

**TEN-IAM-BOUND-012**  
Tenant administrators shall not directly access Academy databases.

## 13. Subscription and Billing Integration

**TEN-IAM-BILL-001**  
Tenant administrators with appropriate permissions shall be able to view the subscription status of their Tenant.

**TEN-IAM-BILL-002**  
Subscription status shall be retrieved from Subscription and Billing as the authoritative source.

**TEN-IAM-BILL-003**  
Tenant administrators shall only access billing information within their authorized Tenant scope.

**TEN-IAM-BILL-004**  
Viewing subscription information shall not imply permission to modify subscriptions or initiate payments.

**TEN-IAM-BILL-005**  
Billing operations shall require explicit permissions and applicable commercial policies.

**TEN-IAM-BILL-006**  
Tenant IAM shall not own subscription lifecycle or payment state.

## 14. Security and Audit Requirements

**TEN-IAM-SEC-001**  
The system shall record security-relevant Tenant Administration events.

**TEN-IAM-SEC-002**  
Audit events shall identify the actor, Tenant context, operation, target, timestamp, and outcome where applicable.

**TEN-IAM-SEC-003**  
The system shall record denied privileged operations where appropriate.

**TEN-IAM-SEC-004**  
The system shall protect audit records against unauthorized modification.

**TEN-IAM-SEC-005**  
The system shall not store passwords, password reset tokens, MFA secrets, or other authentication secrets in audit payloads.

**TEN-IAM-SEC-006**  
The system shall apply least privilege to Tenant administrator permissions.

**TEN-IAM-SEC-007**  
The system shall enforce tenant isolation at every relevant application boundary.

**TEN-IAM-SEC-008**  
The system shall validate authorization using trusted server-side identity and scope context.

**TEN-IAM-SEC-009**  
The system shall prevent privilege escalation through role assignment, delegation, invitation, or provisioning workflows.

**TEN-IAM-SEC-010**  
The system shall protect sensitive administrative operations against CSRF, replay, and unauthorized concurrent execution as applicable to the chosen authentication architecture.

**TEN-IAM-SEC-011**  
The system shall maintain security-relevant audit history after membership revocation.

**TEN-IAM-SEC-012**  
The system shall support configurable security policies appropriate to customer-side administrative accounts.

## 15. Availability and Reliability Requirements

**TEN-IAM-REL-001**  
Tenant IAM shall remain logically independent of Academy database availability.

**TEN-IAM-REL-002**  
Temporary failure of an Academy provisioning integration shall not corrupt Tenant IAM state.

**TEN-IAM-REL-003**  
Provisioning requests shall support retries without duplicate Academy invitations.

**TEN-IAM-REL-004**  
Authorization-critical operations shall fail closed when authoritative membership, scope, or permission information cannot be established.

**TEN-IAM-REL-005**  
The system shall maintain reliable publication and consumption of integration events.

**TEN-IAM-REL-006**  
The system shall support reconciliation of provisioning requests whose outcomes are unknown due to communication failures.

**TEN-IAM-REL-007**  
The system shall prevent duplicate processing of invitation acceptance and provisioning commands.

## 16. Data and Privacy Requirements

**TEN-IAM-DATA-001**  
Tenant IAM shall store only identity and administrative information necessary for its responsibilities.

**TEN-IAM-DATA-002**  
Tenant IAM shall not store Academy passwords, password hashes, MFA secrets, or Academy authentication tokens.

**TEN-IAM-DATA-003**  
Tenant IAM shall not duplicate Academy People profiles as its identity source.

**TEN-IAM-DATA-004**  
Tenant IAM shall retain administrative membership and role assignment history according to the platform retention policy.

**TEN-IAM-DATA-005**  
Tenant IAM shall protect personal information and limit its exposure to authorized administrative purposes.

**TEN-IAM-DATA-006**  
Tenant IAM shall distinguish account deletion, membership revocation, and administrative history retention.

**TEN-IAM-DATA-007**  
The system shall support data export and erasure workflows where required by applicable privacy policies, without violating legitimate security and audit retention requirements.

## 17. API Requirements

**TEN-IAM-API-001**  
Tenant IAM shall expose its own module-owned Presentation endpoints.

**TEN-IAM-API-002**  
Tenant IAM endpoints shall be composed by the initial Cohesio API Host.

**TEN-IAM-API-003**  
Tenant IAM endpoints shall use explicit versioned API contracts.

**TEN-IAM-API-004**  
Administrative endpoints shall require authentication and explicit authorization.

**TEN-IAM-API-005**  
The API shall derive the effective Tenant context from trusted authenticated and server-validated context.

**TEN-IAM-API-006**  
The API shall not trust arbitrary Tenant or Academy identifiers supplied by clients.

**TEN-IAM-API-007**  
The API shall return consistent error contracts without leaking sensitive account or authorization information.

**TEN-IAM-API-008**  
Invitation and provisioning commands shall support idempotency where duplicate submission could cause side effects.

## 18. Non-Functional Requirements

### 18.1 Security

- Enforce least privilege and tenant isolation.
- Use secure credential and session management.
- Apply secure defaults to privileged operations.
- Avoid implicit cross-context identity or authorization.
- Protect sensitive administrative data.

### 18.2 Maintainability

- Keep Domain, Application, Infrastructure, and Presentation responsibilities separated.
- Keep Tenant IAM independent of Platform IAM and Academy IAM internals.
- Use explicit integration contracts.
- Keep permission identifiers stable and versioned where necessary.

### 18.3 Reliability

- Use transactional Outbox and idempotent Inbox patterns for reliable integration.
- Support retries, failure tracking, and reconciliation.
- Avoid distributed transaction assumptions across Tenant and Academy databases.

### 18.4 Observability

- Record security and administrative events.
- Correlate provisioning workflows across Control Plane and Academy boundaries.
- Provide operational visibility without exposing credentials or sensitive data.

### 18.5 Performance

- Authorization decisions should avoid unnecessary remote calls.
- Cached authorization data must have defined invalidation and revocation behavior.
- Tenant isolation must not be weakened by caching.

## 19. Business Rules and Invariants

1. Tenant Administration IAM is independent of Platform IAM and Academy IAM.
2. A Tenant Account does not automatically belong to every Tenant.
3. A Tenant Membership does not automatically grant every administrative permission.
4. Every authorization assignment has an explicit scope.
5. Tenant scope does not imply unrestricted access to all Academy business resources.
6. Academy scope cannot cross Tenant ownership boundaries.
7. Delegation cannot exceed the delegator's authority.
8. Academy credentials and local accounts belong exclusively to Academy IAM.
9. Tenant provisioning requests do not themselves create Academy identities.
10. Tenant IAM does not own Tenant, Academy, or subscription lifecycle.
11. Subscription entitlements are not authorization permissions.
12. Membership and role history must remain auditable.
13. Revoking an invitation is not equivalent to deactivating an already created Academy account.
14. No customer-side administrator is implicitly a Cohesio platform operator.
15. No Academy user is implicitly a Tenant administrator.

## 20. Acceptance Criteria

The initial Tenant IAM capability is acceptable when:

- Tenant administrators can securely authenticate in the Control Plane.
- Tenant accounts and memberships have independent lifecycles.
- Tenant isolation is enforced.
- Administrators can only perform operations allowed by explicit role assignments and scopes.
- Delegation prevents unauthorized privilege escalation.
- Tenant administrator invitations are secure, auditable, and time-limited.
- Authorized administrators can initiate Academy Administrator provisioning.
- Academy IAM remains responsible for the resulting Academy identity.
- Subscription and Billing remains authoritative for commercial status.
- Audit events capture relevant privileged operations.
- Integration failures do not produce duplicate or inconsistent provisioning outcomes.
- Automated tests cover identity isolation, authorization, lifecycle, delegation, invitations, provisioning, and security boundaries.

## 21. Open Decisions

The following decisions require explicit resolution before implementation:

1. Whether Tenant Accounts may be linked to multiple Tenants under one global Tenant Administration identity.
2. Whether the Tenant Owner is a distinct protected ownership concept or a predefined administrative role.
3. Whether Tenant Owner transfer requires dual approval or another recovery mechanism.
4. Whether initial Tenant Owner activation is performed by Cohesio provisioning or a customer self-service process.
5. Whether Tenant administrators may create custom roles in the initial release.
6. Whether sensitive role assignments require approval by another administrator.
7. Whether MFA is mandatory for all Tenant administrators or configurable by Tenant.
8. Whether a Tenant can enforce its own password and session policies.
9. Which administrative actions require step-up authentication.
10. Whether Tenant administrators can view detailed Academy provisioning failures or only sanitized status.
11. The retention period for Tenant IAM audit events.
12. Whether Tenant-level support access requires a separate customer-consent workflow.

## 22. Related Documents

- `docs/03-architecture/architecture-overview.md`
- `docs/03-architecture/saas-operating-model.md`
- `docs/03-architecture/iam-module-boundaries.md`
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/05-domain/tenancy-domain-model.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/04-architecture-decisions/ADR-0003-separated-platform-and-academy-iam.md`
- `docs/04-architecture-decisions/ADR-0006-three-identity-contexts.md`
- `docs/04-architecture-decisions/ADR-0007-scoped-role-assignments.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
