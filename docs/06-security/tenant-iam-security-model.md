# Tenant Administration IAM — Security Model and Threat Analysis

**Document ID:** COH-SEC-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio  
**Security Classification:** Internal Architecture

---

## 1. Purpose

This document defines the security model and threat analysis for Tenant Administration IAM.

Tenant IAM manages customer-side administrative identities operating within the Cohesio Control Plane.

Its security responsibilities include:

- Tenant administrator authentication.
- Tenant membership validation.
- Scoped authorization.
- Role assignment and delegation.
- Tenant administrator invitations.
- Academy administrator provisioning requests.
- Tenant security policy enforcement.
- Administrative auditability.
- Protection against cross-Tenant privilege escalation.

The document establishes security boundaries, threat scenarios, mandatory controls, and security requirements for implementation.

---

## 2. Security Objectives

The security design MUST preserve the following objectives.

### 2.1 Identity Isolation

Tenant administrator identities MUST remain separate from Platform Operator identities and Academy-local identities.

### 2.2 Tenant Isolation

A Tenant administrator MUST NOT access another Tenant's administrative resources without an explicit authorized relationship.

### 2.3 Least Privilege

Administrative authority MUST be limited to the permissions and scopes explicitly assigned to the active Tenant Membership.

### 2.4 Secure Provisioning

Tenant administrators may request Academy administrator invitations, but Academy IAM remains responsible for validating and creating Academy-local invitations and accounts.

### 2.5 Credential Protection

Passwords, MFA secrets, recovery codes, and authentication tokens MUST be protected by the relevant Identity infrastructure and MUST NOT leak through domain objects, logs, audit records, or integration messages.

### 2.6 Accountability

Security-sensitive administrative actions MUST be attributable to an authenticated actor and recorded in durable audit infrastructure.

### 2.7 Fail-Closed Authorization

If the system cannot establish the required identity, membership, scope, or authorization state, protected operations MUST be denied.

---

## 3. Security Architecture Context

Cohesio maintains three separate identity contexts:

| Identity context | Managed population | Operating boundary |
|---|---|---|
| Platform IAM | Cohesio operators | Control Plane |
| Tenant Administration IAM | Customer Tenant administrators | Control Plane |
| Academy IAM | Individual Academy users | Academy Data Plane |

Tenant IAM MUST NOT share authentication credentials or authorization state with the other contexts.

The initial implementation uses ASP.NET Core Identity with independent identity configurations and persistence boundaries.

The same database server MAY host Platform IAM and Tenant IAM persistence, but they MUST NOT share a user store.

Academy IAM persists its identity population in the corresponding Academy database.

---

## 4. Trust Boundaries

### 4.1 External Client Boundary

Browsers, mobile applications, API clients, and other external clients are untrusted.

Client-supplied values such as:

- Tenant IDs.
- Academy IDs.
- Role IDs.
- Permission IDs.
- Resource IDs.
- Account identifiers.
- Scope identifiers.

MUST be treated as requested targets, not authorization evidence.

### 4.2 Tenant IAM Boundary

Tenant IAM is authoritative for:

- Tenant Account lifecycle.
- Tenant Membership lifecycle.
- Tenant roles and permissions.
- Role assignments.
- Delegations.
- Tenant administrator invitations.
- Tenant administrative authorization decisions.

### 4.3 Tenancy Boundary

Tenancy is authoritative for:

- Tenant identity.
- Academy identity.
- Tenant–Academy ownership.
- Tenant and Academy lifecycle.
- Domain registration and resolution.

Tenant IAM MUST obtain authoritative ownership and lifecycle information through supported contracts.

### 4.4 Subscription and Billing Boundary

Subscription and Billing is authoritative for commercial status and entitlements.

Tenant IAM MUST NOT independently modify subscription state or infer commercial eligibility from stale client data.

### 4.5 Academy IAM Boundary

Academy IAM is authoritative for Academy-local identities, credentials, invitations, roles, and authorization.

Tenant IAM MUST NOT bypass this boundary.

### 4.6 Integration Boundary

Cross-module commands and events MUST be authenticated, validated, versioned, and protected against unauthorized modification.

---

## 5. Threat Modeling Method

Threat analysis considers:

- Spoofing.
- Tampering.
- Repudiation.
- Information disclosure.
- Denial of service.
- Elevation of privilege.

Threat severity MUST be evaluated according to:

- Likelihood.
- Impact.
- Exposure.
- Existing mitigations.
- Residual risk.

The risk labels in this document are initial qualitative classifications and MUST be reviewed during implementation and security testing.

---

## 6. Threat Register

### T-01: Tenant Context Manipulation

**Threat:** An authenticated administrator changes a Tenant ID in a request to access another Tenant.

**Impact:** Cross-Tenant information disclosure or unauthorized administration.

**Required controls:**

- Resolve the authenticated Tenant Account from Tenant IAM authentication.
- Validate an active Tenant Membership for the requested Tenant.
- Evaluate permissions within that membership.
- Never trust a client-selected Tenant ID as proof of access.
- Include Tenant context in authorization decisions.
- Deny requests when membership validation fails.

**Initial severity:** Critical.

### T-02: Academy Scope Manipulation

**Threat:** An administrator submits an Academy ID belonging to another Tenant.

**Impact:** Unauthorized Academy administration.

**Required controls:**

- Validate Academy ownership through Tenancy.
- Verify that the active Tenant Membership belongs to the Academy's owning Tenant.
- Validate the role assignment scope.
- Deny access if ownership cannot be established.
- Test cross-Tenant Academy identifier substitution.

**Initial severity:** Critical.

### T-03: Broken Object-Level Authorization

**Threat:** A caller changes a resource identifier to access another Tenant's or Academy's administrative resource.

**Impact:** Unauthorized access or modification.

**Required controls:**

- Perform resource ownership validation.
- Require the resource-owning module to enforce its business authorization policies.
- Use Tenant and Academy context as part of the resource authorization decision.
- Do not rely only on route-level authentication.
- Test identifier substitution across Tenants and Academies.

**Initial severity:** Critical.

### T-04: Privilege Escalation Through Role Assignment

**Threat:** An administrator assigns themselves or another account a more privileged role.

**Impact:** Unauthorized control of Tenant administration.

**Required controls:**

- Require a dedicated role-assignment permission.
- Validate delegation authority.
- Restrict assignable roles and scopes.
- Prevent self-escalation unless explicitly permitted by a protected policy.
- Protect ownership and other critical roles.
- Audit every privileged assignment.
- Enforce concurrency control for competing administrative changes.

**Initial severity:** Critical.

### T-05: Delegation Abuse

**Threat:** A delegated administrator assigns authority outside the delegation's allowed role, scope, or validity period.

**Impact:** Privilege expansion.

**Required controls:**

- Validate delegation at assignment time.
- Restrict roles and scopes explicitly.
- Enforce delegation expiration at request time.
- Prevent broader scope assignment.
- Audit delegation use.
- Revoke or expire delegation authority promptly.

**Initial severity:** High.

### T-06: Tenant Account Takeover

**Threat:** An attacker gains control of a Tenant administrator account through stolen credentials, phishing, weak recovery, or session theft.

**Impact:** Administrative compromise of a customer Tenant.

**Required controls:**

- Apply secure password policies.
- Support MFA according to the approved security policy.
- Use secure password reset and account recovery flows.
- Apply rate limiting to authentication and recovery endpoints.
- Protect sessions and refresh tokens.
- Support account lockout or adaptive abuse controls.
- Notify administrators of important security events.
- Provide session revocation and account suspension mechanisms.

**Initial severity:** Critical.

### T-07: Invitation Token Theft or Replay

**Threat:** An attacker obtains or reuses a Tenant administrator invitation token.

**Impact:** Unauthorized membership creation.

**Required controls:**

- Generate cryptographically secure, high-entropy tokens.
- Store only a secure token hash or equivalent protected representation.
- Bind invitations to their intended recipient and Tenant.
- Enforce expiration and revocation.
- Enforce single-use acceptance.
- Require recipient verification according to policy.
- Never log raw invitation tokens.
- Make acceptance idempotent and concurrency-safe.

**Initial severity:** Critical.

### T-08: Invitation Enumeration

**Threat:** An attacker uses invitation or registration endpoints to discover whether an email address already belongs to an account.

**Impact:** Personal information disclosure and account targeting.

**Required controls:**

- Use generic public responses where account existence is not meant to be disclosed.
- Apply rate limiting.
- Avoid exposing internal account lookup results.
- Require authorized administrative context for sensitive lookup operations.
- Log suspicious enumeration patterns.

**Initial severity:** Medium to High.

### T-09: Academy Administrator Provisioning Abuse

**Threat:** A Tenant administrator requests an unauthorized Academy role or targets an Academy outside their Tenant.

**Impact:** Unauthorized Academy account provisioning.

**Required controls:**

- Validate Tenant Membership and provisioning permission.
- Validate Tenant–Academy ownership through Tenancy.
- Validate the requested role against delegation and Tenant policy.
- Require Academy IAM to independently validate the request.
- Use authenticated integration messages.
- Use idempotency keys and correlation identifiers.
- Audit request and result.
- Do not create Academy credentials in Tenant IAM.

**Initial severity:** Critical.

### T-10: Forged Internal Provisioning Message

**Threat:** An attacker or compromised component submits a forged provisioning message to Academy IAM.

**Impact:** Unauthorized Academy invitations or privilege escalation.

**Required controls:**

- Authenticate service-to-service messages.
- Validate producer identity and allowed message type.
- Validate payload schema and version.
- Verify request integrity.
- Apply replay protection and idempotency.
- Validate target Academy and requested role.
- Reject unexpected or unauthorized producers.
- Record security-relevant rejections.

**Initial severity:** Critical.

### T-11: Stale Authorization Cache

**Threat:** A revoked membership or role assignment remains effective through a stale cache entry.

**Impact:** Continued unauthorized access.

**Required controls:**

- Define bounded cache freshness.
- Invalidate affected cache entries after authorization changes.
- Enforce assignment validity periods at request time.
- Use authoritative state for high-risk operations.
- Fail closed when cache freshness cannot be established.
- Test revocation under concurrent requests.

**Initial severity:** High.

### T-12: Tenant Lifecycle Bypass

**Threat:** An administrator continues performing operations against a suspended or archived Tenant.

**Impact:** Unauthorized administrative activity.

**Required controls:**

- Validate Tenant lifecycle restrictions.
- Enforce restrictions in application services and authorization policies.
- Do not rely solely on background event propagation.
- Keep Tenant IAM membership history independent of Tenant lifecycle.
- Deny operations prohibited by current Tenant state.

**Initial severity:** High.

### T-13: Academy Lifecycle Bypass

**Threat:** An administrator performs prohibited operations against a suspended or archived Academy.

**Impact:** Unauthorized Academy administration.

**Required controls:**

- Validate Academy lifecycle through Tenancy.
- Enforce Academy-specific operation restrictions.
- Avoid relying exclusively on cached lifecycle projections.
- Revalidate state for sensitive operations.

**Initial severity:** High.

### T-14: Cross-Context Privilege Confusion

**Threat:** Platform, Tenant, and Academy roles are interpreted as interchangeable.

**Impact:** Privilege escalation between identity contexts.

**Required controls:**

- Maintain separate identity populations.
- Use distinct authentication schemes and authorization policies.
- Keep role and permission catalogs context-specific.
- Validate issuer, audience, and intended authentication context.
- Never infer Tenant permissions from Platform or Academy roles.
- Test token substitution across contexts.

**Initial severity:** Critical.

### T-15: Audit Tampering or Repudiation

**Threat:** An administrator or compromised component alters or suppresses security audit records.

**Impact:** Loss of accountability and incident investigation capability.

**Required controls:**

- Restrict audit write and administrative access.
- Use durable append-oriented audit storage.
- Record actor, target, scope, outcome, and correlation information.
- Protect audit integrity.
- Monitor audit delivery failures.
- Define retention and access policies.
- Prevent ordinary Tenant administrators from modifying audit history.

**Initial severity:** High.

### T-16: Sensitive Data Leakage Through Logs

**Threat:** Credentials, invitation tokens, recovery codes, or personal information appear in logs or events.

**Impact:** Account compromise and privacy exposure.

**Required controls:**

- Structured logging with explicit allowlisted fields.
- Redaction of sensitive headers and payload properties.
- Never log raw authentication or invitation tokens.
- Exclude passwords, MFA secrets, and recovery codes.
- Review exception serialization.
- Test logging and telemetry redaction.

**Initial severity:** High.

### T-17: Outbox or Inbox Replay

**Threat:** Replayed or duplicated messages create duplicate memberships, invitations, or provisioning operations.

**Impact:** Inconsistent administrative state and unintended access.

**Required controls:**

- Use unique event identifiers.
- Persist Inbox deduplication records.
- Enforce operation-specific idempotency.
- Apply unique database constraints.
- Make state transitions concurrency-safe.
- Reconcile unknown outcomes.

**Initial severity:** High.

### T-18: Denial of Service Against Authentication

**Threat:** Attackers overwhelm login, recovery, invitation, or authorization endpoints.

**Impact:** Tenant administration becomes unavailable.

**Required controls:**

- Apply rate limits.
- Protect expensive authentication operations.
- Monitor abnormal request patterns.
- Use bounded retry policies.
- Prevent unbounded background message processing.
- Apply infrastructure-level protection where appropriate.

**Initial severity:** High.

### T-19: Insecure Tenant Domain or Host Resolution

**Threat:** An attacker manipulates Host headers, forwarded headers, or domain resolution to influence Tenant context.

**Impact:** Cross-Tenant routing confusion or authorization bypass.

**Required controls:**

- Resolve domains through verified Tenancy records.
- Trust forwarded headers only from configured proxies.
- Validate hostnames and canonicalization rules.
- Never treat a domain as authorization evidence.
- Resolve and authorize Tenant context independently.
- Prevent unverified aliases from selecting an administrative Tenant context.

**Initial severity:** High.

### T-20: Last Owner Removal

**Threat:** An administrator removes or disables the last authorized Tenant owner or protected administrator.

**Impact:** Loss of Tenant administrative control.

**Required controls:**

- Enforce last-owner protection transactionally.
- Require explicit ownership transfer where applicable.
- Require stronger authorization for protected ownership operations.
- Audit ownership changes.
- Provide a controlled recovery process.

**Initial severity:** High.

---

## 7. Authentication Security Controls

### 7.1 Identity Configuration

Tenant IAM MUST use its own ASP.NET Core Identity configuration and persistence boundary.

It MUST NOT reuse Platform Operator or Academy identity records.

### 7.2 Password Security

Password handling MUST use ASP.NET Core Identity's supported password hashing and validation mechanisms.

Passwords MUST NOT be stored or logged in plaintext.

Custom cryptographic password storage MUST NOT be introduced without a separately reviewed security requirement.

### 7.3 Multi-Factor Authentication

MFA SHOULD be mandatory for privileged Tenant administrators.

The final policy MUST define:

- Required administrator categories.
- Supported authenticators.
- Recovery procedures.
- Enrollment requirements.
- MFA reset authorization.
- Step-up authentication requirements.
- Session behavior after MFA changes.

The exact MFA policy remains an open decision.

### 7.4 Session Security

The implementation MUST define:

- Access token or cookie lifetime.
- Refresh token rotation if refresh tokens are used.
- Session revocation.
- Concurrent session policy.
- Idle timeout.
- Absolute session lifetime.
- Reauthentication for sensitive operations.
- Secure cookie attributes where cookie authentication is used.

Session revocation MUST be effective within the documented security freshness guarantee.

### 7.5 Authentication Error Handling

Public authentication endpoints SHOULD avoid disclosing whether an account exists.

Authentication failures MUST be rate-limited and monitored.

---

## 8. Authorization Security Controls

### 8.1 Server-Side Authorization

Tenant IAM MUST evaluate current server-side membership, assignment, scope, and lifecycle state.

A token MUST NOT be the sole authority for administrative permission decisions.

### 8.2 Scope Enforcement

Every protected operation MUST define its required scope.

The system MUST validate:

- Tenant ownership.
- Academy ownership.
- Resource ownership.
- Assignment scope.
- Required permission.
- Assignment validity.

### 8.3 Deny by Default

If no valid assignment grants the required permission, access MUST be denied.

Unknown scope types MUST be rejected.

Unsupported permissions MUST NOT be treated as granted.

### 8.4 Privileged Operations

The following operations require stronger authorization controls:

- Tenant ownership transfer.
- Privileged role assignment.
- Delegation management.
- Tenant security policy changes.
- Academy administrator provisioning.
- Administrator recovery and MFA reset.
- Membership revocation of protected administrators.

The implementation SHOULD support step-up authentication or additional approval for selected high-impact operations.

---

## 9. Invitation Security

Tenant administrator invitations MUST:

- Use cryptographically secure tokens.
- Store token hashes or equivalent protected values.
- Have explicit expiration.
- Be revocable.
- Be single-use.
- Be bound to the intended Tenant.
- Be bound to the intended recipient.
- Enforce recipient verification.
- Prevent concurrent duplicate acceptance.
- Record creation, delivery, acceptance, and revocation events.

Resending an invitation MUST NOT silently create an additional independent membership.

Invitation acceptance MUST execute within a transaction that protects membership creation and invitation state transition.

---

## 10. Academy Provisioning Security

Academy administrator provisioning is a privileged cross-context operation.

The workflow MUST preserve the following rules:

1. Tenant IAM validates the initiating administrator.
2. Tenant IAM validates Tenant Membership and permission.
3. Tenancy validates Tenant–Academy ownership.
4. Tenant IAM validates the requested role and delegation authority.
5. The provisioning request is persisted with an Outbox message.
6. Academy IAM authenticates and validates the incoming request.
7. Academy IAM validates the requested role against Academy-local policy.
8. Academy IAM owns invitation creation and account activation.
9. Tenant IAM receives and records the outcome.
10. Every transition is auditable.

A Tenant IAM failure MUST NOT result in direct Academy database modification.

An Academy IAM failure MUST NOT be interpreted as successful account provisioning.

Unknown outcomes MUST be reconciled using the original request identifier.

---

## 11. Data Protection

### 11.1 Sensitive Data Classification

Tenant IAM MUST classify data at minimum as:

- Public.
- Internal.
- Confidential.
- Restricted.

Authentication secrets, invitation tokens, recovery material, and sensitive security information are Restricted.

### 11.2 Encryption

Sensitive data MUST be protected in transit using approved secure transport.

Sensitive stored data MUST use appropriate encryption and key-management controls.

ASP.NET Core Data Protection keys and other cryptographic keys MUST be managed according to deployment security policy.

### 11.3 Data Minimization

Tenant IAM SHOULD store only the personal and administrative information required for its responsibilities.

Academy academic data MUST NOT be copied into Tenant IAM.

### 11.4 Backup Protection

Backups containing identity or security data MUST receive protection equivalent to the source data.

Backup access MUST be restricted and auditable.

---

## 12. Audit and Security Monitoring

Security-sensitive events MUST be durably recorded.

Minimum audit categories:

- Authentication and account security.
- Membership lifecycle.
- Role assignment.
- Delegation.
- Invitation lifecycle.
- Academy provisioning.
- Ownership operations.
- Security policy changes.
- Authorization denials for sensitive operations.
- Administrative recovery.

Security monitoring SHOULD detect:

- Repeated authentication failures.
- Abnormal invitation activity.
- Repeated denied cross-Tenant access attempts.
- Privileged role assignment spikes.
- Unusual delegation patterns.
- Provisioning requests to unexpected Academies.
- Repeated provisioning failures.
- Changes to protected administrator accounts.
- Audit pipeline failures.

Monitoring MUST avoid recording secrets or excessive personal information.

---

## 13. Availability and Failure Security

Security-sensitive operations MUST fail safely.

| Dependency failure | Required security behavior |
|---|---|
| Tenant Identity unavailable | Authentication and protected operations unavailable |
| Membership store unavailable | Deny Tenant administrative operations |
| Authorization store unavailable | Deny protected operations |
| Tenancy unavailable | Deny operations requiring ownership or lifecycle validation |
| Subscription service unavailable | Deny operations requiring current entitlement confirmation |
| Academy IAM unavailable | Retain provisioning request and retry |
| Audit persistence unavailable | Do not silently discard mandatory security audit events |
| Outbox unavailable | Do not report asynchronous provisioning as durably accepted |
| Notification unavailable | Retain invitation and retry delivery |
| Authorization cache uncertain | Revalidate or fail closed |

The system MUST distinguish between:

- Authentication success.
- Authorization success.
- Command acceptance.
- Asynchronous processing completion.
- Invitation delivery.
- Invitation acceptance.
- Academy account activation.

These states MUST NOT be conflated.

---

## 14. Secure Development Requirements

Implementation MUST include:

- Input validation.
- Output encoding.
- Parameterized database access.
- Anti-forgery protection where cookie-based browser authentication is used.
- CORS restrictions.
- Secure headers.
- Rate limiting.
- Secure error handling.
- Dependency vulnerability management.
- Secret management.
- Structured logging and redaction.
- Database least privilege.
- Migration access controls.
- Security-focused code review for privileged workflows.

The implementation MUST avoid exposing internal Identity entities directly through API contracts.

---

## 15. Security Testing Requirements

Security tests MUST cover at least:

### Authentication

- Invalid credentials.
- Suspended accounts.
- Deactivated accounts.
- Session revocation.
- MFA enforcement.
- Token issuer and audience validation.
- Cross-context token substitution.

### Authorization

- Missing membership.
- Suspended membership.
- Revoked assignment.
- Expired assignment.
- Insufficient permission.
- Incorrect scope.
- Cross-Tenant identifiers.
- Cross-Academy identifiers.
- Resource ownership violations.
- Delegation boundary violations.

### Invitations

- Expired invitation.
- Revoked invitation.
- Invalid token.
- Token replay.
- Wrong recipient.
- Concurrent acceptance.
- Duplicate invitation submission.
- Account enumeration.

### Provisioning

- Unauthorized requester.
- Wrong Tenant–Academy relationship.
- Unauthorized requested role.
- Forged integration message.
- Duplicate message.
- Lost response.
- Unknown outcome reconciliation.
- Academy IAM rejection.

### Data and Operations

- Secret leakage in logs.
- Audit delivery failure.
- Outbox failure.
- Inbox replay.
- Authorization cache staleness.
- Last-owner removal.
- Tenant suspension enforcement.
- Academy suspension enforcement.

Testing MUST include negative cases, not only successful workflows.

---

## 16. Operational Security

The operational model MUST define:

- Privileged deployment access.
- Database access boundaries.
- Secret rotation.
- Identity key protection.
- Audit access restrictions.
- Backup protection.
- Security incident response.
- Account compromise response.
- Emergency Tenant administrator recovery.
- Vulnerability management.
- Security monitoring and alert ownership.

Support personnel MUST NOT gain Tenant administrator privileges merely through operational access.

Any support-assisted access MUST follow an explicit authorized workflow and MUST be audited.

---

## 17. Residual Risks and Open Decisions

The following items require explicit decisions before production:

1. MFA mandatory policy and supported methods.
2. Session and refresh token policy.
3. Tenant administrator account recovery.
4. Customer approval requirements for support access.
5. Dual approval for high-impact administrative operations.
6. Audit retention and immutability requirements.
7. Encryption and key-management standards.
8. Authorization cache freshness guarantees.
9. Invitation expiration and resend policy.
10. Security notification requirements.
11. Tenant owner recovery process.
12. Security incident escalation and response objectives.

These are not assumed to be resolved by this document.

---

## 18. Related Documents

- Tenant Administration IAM SRS.
- Tenant IAM Domain Model.
- Tenant IAM Lifecycle.
- Tenant IAM Architecture.
- Tenant IAM Integration Contracts.
- ADR-0019: Tenant Administration Identity Boundary.
- ADR-0020: Tenant Membership and Scoped Administration.
- Platform IAM Security Model.
- Platform IAM Authorization Catalog.
- Authorization Model.
- Tenancy Domain Model.
- Subscription and Billing Domain Model.

---

## 19. Security Acceptance Criteria

The Tenant IAM security design is acceptable for implementation when:

- Identity contexts are independently enforced.
- Tenant Membership is required for Tenant access.
- Scoped authorization is server-side and fail-closed.
- Tenant and Academy ownership are validated authoritatively.
- Privileged role assignment and delegation are controlled.
- Invitations are secure, expiring, revocable, and single-use.
- Academy provisioning preserves Academy IAM ownership.
- Authentication secrets are excluded from logs and integration events.
- Security audit events are durable.
- Outbox, Inbox, idempotency, and reconciliation protect asynchronous workflows.
- Negative security tests are specified.
- Residual production security decisions are explicitly tracked.
