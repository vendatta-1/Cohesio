# Academy IAM — Security Model and Threat Analysis

**Document ID:** COH-SEC-ACADEMY-IAM
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the security model and threat controls for Academy IAM.

Academy IAM is responsible for authentication and authorization within an individual Academy.

It protects:

- Academy accounts and credentials.
- Authentication and recovery workflows.
- Academy memberships.
- Roles, permissions, and scoped assignments.
- Administrative delegation.
- Invitations and account activation.
- Authentication sessions.
- Academy-local security configuration.
- Integration boundaries involving identity and authorization.

The security model must preserve independent Academy identity boundaries and prevent unauthorized access across Academies.

## 2. Security Objectives

The security objectives are:

1. Preserve confidentiality of Academy identity data.
2. Prevent unauthorized account access.
3. Prevent privilege escalation.
4. Enforce Academy isolation.
5. Enforce scoped authorization.
6. Protect account recovery and invitation workflows.
7. Preserve reliable security audit records.
8. Minimize sensitive data shared across modules.
9. Detect and respond to suspicious authentication and authorization activity.
10. Maintain secure behavior during integration and infrastructure failures.

## 3. Security Boundaries

### 3.1 Academy Boundary

Each Academy is an independent identity and authorization security boundary.

Academy IAM MUST use the identity store associated with the trusted Academy execution context.

An account in one Academy MUST NOT authenticate or authorize access in another Academy by default.

### 3.2 Identity Context Boundaries

Cohesio maintains three independent identity contexts:

| Context | Responsibility | Persistence |
|---|---|---|
| Platform IAM | Cohesio operators | Control Plane |
| Tenant IAM | Customer-side Tenant administrators | Control Plane |
| Academy IAM | Academy-local users | Individual Academy database |

Credentials, sessions, role assignments, and authorization decisions MUST NOT be implicitly shared between these contexts.

### 3.3 Module Boundaries

Academy IAM owns identity and authorization state.

Other modules own their respective business data and resource-specific policies.

No module may bypass these boundaries through direct database access.

### 3.4 Trust Boundaries

The system MUST distinguish:

- Untrusted client input.
- Authenticated Academy account identity.
- Trusted Academy execution context.
- Trusted internal service identity.
- Validated role assignment.
- Resource-specific authorization decision.

A client-provided Academy ID, Branch ID, role, permission, or resource identifier is data to validate, not proof of authority.

## 4. Authentication Security

### 4.1 Authentication Authority

ASP.NET Core Identity is the initial authentication framework.

Each Academy has independent Identity persistence.

The resolved Academy database is authoritative for local account authentication.

### 4.2 Password Security

The implementation MUST:

- Use a maintained password hashing implementation provided by ASP.NET Core Identity.
- Never store plaintext passwords.
- Never log passwords.
- Never expose password hashes through APIs.
- Use secure password reset and change workflows.
- Apply configurable password policy.
- Prevent password reset tokens from being reused.
- Avoid exposing whether an email address exists through public responses.

Password policy must be documented and configurable at the Academy security-policy level where supported.

### 4.3 Authentication Responses

Public authentication endpoints MUST avoid account enumeration.

For example, registration, recovery, and account lookup responses must not reveal whether an account exists unless the caller is authorized for an administrative lookup.

Authentication failures MUST avoid disclosing internal account state or credential details.

### 4.4 Login Abuse Protection

Authentication endpoints MUST support:

- Rate limiting.
- Repeated failure detection.
- Account lockout policy.
- Abuse monitoring.
- Secure error responses.
- Suspicious activity logging.

Lockout and account suspension are different states.

Lockout is an authentication protection mechanism.

Suspension is an administrative account lifecycle decision.

## 5. Account Lifecycle Security

### 5.1 Account States

The initial lifecycle includes:

- PendingActivation.
- Active.
- Suspended.
- Locked.
- Deactivated.

Only eligible account states may authenticate.

### 5.2 State Enforcement

Suspended and deactivated accounts MUST be denied access.

Locked accounts MUST follow the configured lockout policy.

Pending accounts MUST complete required activation or verification before ordinary access.

### 5.3 Membership Enforcement

Authentication alone does not grant Academy participation.

An account MUST have an active Academy membership before performing ordinary protected operations.

Suspended or revoked membership MUST deny ordinary access even if authentication succeeds.

### 5.4 Lifecycle Independence

Account suspension MUST NOT automatically delete or detach the People-owned Person record.

Removing an Instructor role MUST NOT delete an InstructorProfile or teaching history.

Removing a Student role MUST NOT delete enrollment, attendance, assessment, or financial history.

## 6. Authorization Security

### 6.1 Authorization Model

Academy IAM uses scoped role-based access control.

Authorization requires:

- Valid Academy context.
- Authenticated account.
- Eligible account status.
- Active membership.
- Applicable active role assignment.
- Required permission.
- Compatible scope.
- Valid delegation for privileged assignment operations.
- Resource-specific policy approval where required.

### 6.2 Least Privilege

The system MUST grant only the permissions required for the user's responsibilities.

Default behavior MUST deny access.

Roles MUST contain explicit permissions.

Role assignments MUST have explicit scopes.

### 6.3 Privileged Operations

The following operations are security-sensitive:

- Assigning or revoking roles.
- Creating or modifying delegations.
- Suspending or reactivating accounts.
- Changing Academy security policy.
- Creating administrator invitations.
- Managing privileged membership.
- Performing account recovery for another user.

These operations MUST require explicit authorization and audit records.

### 6.4 Self-Elevation

Users MUST NOT grant themselves additional privileges unless a separately approved policy explicitly permits the operation.

An administrator MUST NOT assign authority outside their delegation.

Protected Academy ownership MUST NOT be created through ordinary role assignment.

### 6.5 JWT and Token Claims

Tokens MAY contain identity and contextual claims required for request processing.

However:

- Token claims MUST NOT replace server-side account-state validation.
- JWT role claims MUST NOT be the sole authority for current permissions.
- Revoked or suspended assignments MUST stop authorizing requests within the defined consistency boundary.
- Client-modifiable claims MUST NOT establish Academy context or privilege.
- Tokens MUST be validated for issuer, audience, signature, and lifetime.

### 6.6 Resource Authorization

The owning business module MUST validate resource ownership and business restrictions.

A valid permission does not automatically authorize access to every resource of that type.

Resource authorization failures MUST fail closed.

## 7. Academy Isolation Controls

### 7.1 Database Routing

Academy database selection MUST use trusted server-side Academy registration metadata.

The system MUST NOT select a database directly from an unvalidated request header, route parameter, query string, or client claim.

### 7.2 Context Consistency

Once an Academy execution context is established, it MUST remain consistent throughout the request.

A request MUST NOT switch between Academy databases during execution.

Background jobs and message consumers MUST explicitly carry and validate Academy context.

### 7.3 Query Isolation

All Academy-local data access MUST use the current Academy database.

Cross-Academy database access MUST NOT be implemented through ordinary Academy IAM repositories.

No implicit cross-Academy joins or shared Identity tables are permitted.

### 7.4 Failure Behavior

If trusted Academy resolution fails, the request MUST be rejected.

If the Academy database is unavailable, the system MUST NOT fall back to another Academy database or an untrusted source.

## 8. Invitation Security

### 8.1 Invitation Creation

Only authorized administrators may create invitations.

The inviter MUST have permission and delegation for:

- The target invitation type.
- The requested role.
- The requested scope.
- The invitation operation.

### 8.2 Invitation Tokens

Invitation tokens MUST:

- Be generated using cryptographically secure randomness.
- Be stored securely, preferably as a hash.
- Be bound to the invitation and Academy.
- Have an expiration time.
- Be single-use.
- Be invalidated on revocation.
- Be protected against replay.

Tokens MUST NOT appear in application logs, audit payloads, analytics, or ordinary error responses.

### 8.3 Invitation Acceptance

Acceptance MUST revalidate:

- Invitation status.
- Expiration.
- Academy context.
- Inviter authority where policy requires it.
- Requested role eligibility.
- Account verification requirements.
- Current membership and account state.

An expired or revoked invitation MUST NOT be accepted.

### 8.4 Existing Accounts

When an invitation targets an existing Academy account:

- The existing account MUST be verified before reuse.
- Existing credentials MUST be preserved.
- Existing roles MUST NOT be silently removed.
- The requested role assignment MUST be evaluated independently.
- Duplicate account creation MUST be prevented.

An invitation MUST NOT become an implicit password reset mechanism.

## 9. Registration Security

### 9.1 Student Self-Registration

Student self-registration is controlled by Academy registration policy.

The Student role MUST be granted by server-side policy, not by a client-supplied role value.

Registration MUST NOT allow arbitrary role selection.

### 9.2 Instructor Onboarding

Instructor onboarding requires an authorized invitation.

Public self-registration MUST NOT permit users to create Instructor privileges.

### 9.3 Account Enumeration

Public registration responses MUST not reveal whether the submitted email already belongs to an Academy account.

Existing-account matching MUST occur only through a secure, authorized workflow.

### 9.4 Person Association

Account association with People records MUST follow verified identity and People-owned association rules.

Email equality alone MUST NOT establish Person identity.

Automatic Person merging is prohibited.

## 10. Session and Token Security

The implementation MUST define:

- Session expiration.
- Refresh-token lifetime where applicable.
- Refresh-token rotation.
- Refresh-token revocation.
- Logout behavior.
- Password-change session invalidation.
- Account suspension session invalidation.
- Role-change authorization consistency.
- Concurrent-session policy.
- Device/session visibility where supported.

Refresh tokens MUST be stored securely and MUST NOT be logged.

Sensitive authentication cookies, where used, MUST have appropriate:

- Secure.
- HttpOnly.
- SameSite.

Cookie and token storage choices must be documented for each supported client type.

A session belonging to one Academy MUST NOT authenticate another Academy.

## 11. Multi-Factor Authentication

The architecture MUST support MFA as an independent security capability.

The initial implementation should use ASP.NET Core Identity-compatible MFA mechanisms.

Security-sensitive actions MAY require stronger authentication or step-up verification.

The following policies remain configurable or open:

- Whether MFA is mandatory for Academy administrators.
- Whether MFA is mandatory for all users.
- Which MFA methods are supported.
- Recovery and lost-device procedures.
- Step-up authentication requirements.
- Trusted-device policy.

MFA secrets and recovery codes MUST remain in the owning Academy identity store.

## 12. Account Recovery Security

Account recovery MUST:

- Verify control of an approved recovery channel.
- Use short-lived, single-use tokens.
- Avoid account enumeration.
- Record security-relevant events.
- Invalidate affected sessions where policy requires it.
- Prevent recovery tokens from being logged or exposed.

Administrative recovery MUST require explicit authority and audit.

Recovery of a privileged Academy account MUST have stronger controls than ordinary account recovery.

## 13. Audit and Security Monitoring

### 13.1 Auditable Events

The system MUST record relevant security events, including:

- Authentication successes and failures.
- Lockout events.
- Account activation.
- Account suspension and reactivation.
- Membership changes.
- Role assignment and revocation.
- Delegation changes.
- Invitation creation and acceptance.
- Password and recovery operations.
- MFA changes.
- Security policy changes.
- Privileged administrative actions.
- Sensitive authorization denials.

### 13.2 Audit Data Minimization

Audit records MUST NOT contain:

- Passwords.
- Password hashes.
- Authentication tokens.
- Refresh tokens.
- MFA secrets.
- Recovery codes.
- Unnecessary personal data.

### 13.3 Correlation

Security events SHOULD include:

- Academy ID.
- Actor account ID where available.
- Action.
- Target reference.
- Outcome.
- Timestamp.
- Correlation ID.
- Reason code where applicable.

### 13.4 Monitoring

Security monitoring SHOULD detect:

- Repeated authentication failures.
- Unusual invitation activity.
- Privileged role assignment patterns.
- Unexpected authorization denials.
- Repeated account recovery attempts.
- Suspicious session behavior.
- Cross-Academy access attempts.
- Abnormal administrative activity.

Alerts and incident response procedures will be defined in the Operations documentation.

## 14. Integration Security

### 14.1 Tenancy

Academy context and database routing must come from trusted Tenancy infrastructure.

Academy IAM MUST validate Academy and Branch relationships.

### 14.2 People

People receives only required account references.

Academy IAM MUST NOT share credentials or authentication secrets with People.

### 14.3 Notification

Notification is a delivery mechanism, not an authorization authority.

Notification failure MUST NOT silently grant or revoke account access.

### 14.4 Audit

Security-sensitive operations MUST produce durable audit records according to the defined criticality policy.

### 14.5 Control Plane Directory

The directory is a projection only.

Directory data MUST NOT be used as proof of account authentication or authorization.

### 14.6 Tenant IAM

Tenant IAM may request initial Academy administrator provisioning through trusted orchestration.

It MUST NOT directly create Academy accounts or assign Academy roles.

Provisioning requests MUST be authenticated, authorized, idempotent, and audited.

## 15. Threat Analysis

| Threat | Impact | Primary Controls |
|---|---|---|
| Academy database selection manipulation | Cross-Academy data exposure | Trusted routing and context validation |
| Account enumeration | Privacy and targeted attacks | Generic public responses and rate limiting |
| Credential theft | Account compromise | Secure hashing, MFA, session controls |
| Invitation replay | Unauthorized account activation | Hashed, expiring, single-use tokens |
| Privilege escalation | Unauthorized administration | Scoped RBAC and delegation |
| Stale JWT permissions | Continued access after revocation | Server-side authorization state |
| Branch scope manipulation | Unauthorized organizational access | Trusted Branch ownership validation |
| Resource IDOR | Unauthorized resource access | Business-module resource authorization |
| Refresh-token theft | Session compromise | Rotation, secure storage, revocation |
| Recovery abuse | Account takeover | Verified recovery, rate limiting, auditing |
| Directory projection manipulation | Misleading central reporting | Source-of-truth ownership and reconciliation |
| Duplicate message processing | Repeated security side effects | Idempotency and inbox processing |
| Audit loss | Reduced accountability | Durable outbox and monitoring |
| Cross-module database access | Boundary bypass | Module-owned persistence and contracts |
| Administrator self-elevation | Privilege escalation | Delegation and protected ownership rules |

## 16. Security Failure Policies

Security failures MUST be handled conservatively.

| Failure | Required Behavior |
|---|---|
| Academy context unavailable | Deny request |
| Academy database unavailable | Deny ordinary protected operations |
| Account state unavailable | Deny protected operation |
| Membership state unavailable | Deny protected operation |
| Authorization policy unavailable | Deny protected operation |
| Resource ownership cannot be established | Deny resource operation |
| Invitation token invalid | Reject acceptance |
| Invitation expired | Reject acceptance |
| Delegation unavailable | Reject privileged assignment |
| Audit durability unavailable | Apply security-critical operation policy |
| Directory unavailable | Continue local IAM operations without directory authority |
| Notification unavailable | Retain pending delivery and retry |
| Unknown integration event version | Quarantine or dead-letter |

The system MUST NOT convert uncertainty into permission.

## 17. Privacy and Data Protection

Academy IAM MUST collect and retain only identity information required for authentication, authorization, security, and operational needs.

The implementation MUST:

- Protect personal data in storage and transit.
- Minimize sensitive fields in logs and telemetry.
- Define retention and deletion behavior.
- Restrict access to audit records.
- Separate contact email from login identifier where required.
- Avoid automatic identity merging across Academies.
- Keep central directory projections limited to approved data.

Permanent deletion and privacy erasure policies remain subject to the platform retention and legal requirements.

## 18. Security Testing Requirements

The implementation MUST include:

### Authentication

- Invalid credentials are rejected.
- Locked, suspended, and deactivated accounts cannot authenticate.
- Public endpoints do not reveal account existence.
- Repeated failures trigger configured protection.
- Password reset tokens expire and cannot be reused.
- MFA requirements are enforced where configured.

### Authorization

- Missing membership denies access.
- Suspended membership denies access.
- Revoked assignments deny access.
- Expired assignments deny access.
- Scope mismatch denies access.
- Delegation violations deny privileged operations.
- Resource ownership violations deny access.
- JWT role claims alone cannot authorize protected actions.

### Isolation

- Academy A credentials cannot authenticate to Academy B.
- Academy A account identifiers cannot select Academy B identity records.
- Client-supplied Academy identifiers cannot override trusted routing.
- Cross-Academy resource access is denied.
- Background jobs cannot process data without explicit Academy context.

### Invitations and Recovery

- Expired invitations cannot be accepted.
- Revoked invitations cannot be accepted.
- Invitation tokens cannot be reused.
- Existing account credentials are not overwritten during invitation acceptance.
- Recovery tokens are single-use and expire.
- Unauthorized users cannot create Instructor invitations.

### Integration and Audit

- Notification failures do not activate accounts.
- Audit records contain no credentials or secrets.
- Directory failure does not grant access.
- Duplicate messages do not create duplicate role assignments.
- Provisioning requests are idempotent.
- Required security events survive transient publication failures.

### Abuse and Resilience

- Rate limits are enforced.
- Lockout policies behave correctly.
- Authorization fails closed during dependency failures.
- Refresh-token replay is detected or rejected according to the token strategy.
- Session revocation takes effect within the defined security boundary.

## 19. Open Security Decisions

The following decisions require later policy definition:

- Mandatory MFA policy by role.
- Supported MFA methods.
- Password length and composition policy.
- Session and refresh-token lifetime.
- Concurrent session limits.
- Step-up authentication policy.
- Administrator recovery procedure.
- Audit retention duration.
- Security alert thresholds.
- Rate-limit thresholds.
- Data retention and privacy erasure policy.
- Exact audit availability target.
- Security incident response procedures.

These open decisions MUST NOT weaken the baseline security controls in this document.

## 20. Final Security Position

Academy IAM is an independent security boundary for each Academy.

Authentication is local to the Academy. Authorization requires active membership, valid scoped role assignments, explicit permissions, delegation where required, and business-module resource authorization.

All uncertainty in security-sensitive decisions MUST fail closed.

No central directory, client-supplied identifier, JWT role claim, notification delivery result, or cross-module reference may independently grant Academy access.

---

**End of Document**
