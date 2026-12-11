# Platform IAM — Security Architecture and Threat Model

**Document ID:** COH-SEC-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the security architecture and threat model for Platform IAM.

It establishes controls for:

- Platform Operator authentication.
- Identity assurance and MFA.
- Session and token security.
- Authorization enforcement.
- Privileged operations.
- Customer-data access.
- Emergency access.
- Internal service communication.
- Audit protection.
- Security monitoring.
- Incident response.

The objective is to protect the Cohesio Control Plane and prevent unauthorized access to customer-owned Academy environments and information.

## 2. Security Objectives

Platform IAM must preserve the following security properties:

1. Only authorized Platform Operators can authenticate into the Platform context.
2. Platform and customer identity contexts remain independent.
3. Every privileged operation requires explicit authorization.
4. Authorization is scoped and evaluated using trusted server-side state.
5. Customer academic data remains inaccessible without an explicit authorization grant.
6. Emergency access is limited, temporary, and auditable.
7. Sensitive operations require appropriate authentication assurance.
8. Revoked privileges cannot continue to be exercised through stale sessions or cached authorization.
9. Security events remain available for investigation.
10. Failures in authorization or security validation deny access.

## 3. Security Boundaries

Cohesio contains several distinct security boundaries.

```mermaid
flowchart TB
    OP[Platform Operator]
    CP[Control Plane]
    PI[Platform IAM]
    TI[Tenant Administration IAM]
    SEC[Platform Security and Audit]
    G[Customer Data Access Gateway]
    A1[Academy A Data Plane]
    A2[Academy B Data Plane]

    OP --> CP
    CP --> PI
    CP --> TI
    PI --> SEC
    PI --> G
    G --> A1
    G --> A2
```

### 3.1 Platform Identity Boundary

Contains:

- Platform Operator identity.
- Platform authentication.
- Platform roles and permissions.
- Role assignments and delegations.
- Platform sessions.

### 3.2 Tenant Administration Boundary

Contains customer-side administrative identities and permissions.

Platform IAM must not treat Tenant administrators as Platform Operators.

### 3.3 Academy Boundary

Each Academy has its own:

- Identity accounts.
- Credentials.
- Roles and permissions.
- People records.
- Academic records.

Platform IAM must not authenticate Academy users or manage their credentials.

### 3.4 Privileged Data Access Boundary

Customer-data access is enforced through a dedicated application-level gateway and a trusted internal authorization mechanism.

A valid Platform Operator session alone is insufficient.

## 4. Authentication Security

### 4.1 Authentication Foundation

ASP.NET Core Identity is the initial authentication foundation.

The authentication implementation must provide:

- Secure password hashing.
- Password reset and recovery.
- Account lockout.
- MFA support.
- Security stamp validation.
- Session invalidation.
- Authentication event recording.

Authentication mechanisms must be implemented through supported security libraries rather than custom cryptographic implementations.

### 4.2 Password Security

Requirements:

1. Passwords must never be stored in plaintext.
2. Password hashing must use ASP.NET Core Identity's supported password hasher.
3. Password reset must use short-lived, single-use verification mechanisms.
4. Password recovery must not disclose whether an operator account exists.
5. Password changes must invalidate relevant existing authentication sessions.
6. Passwords and recovery secrets must never appear in logs.
7. Compromised credentials must be revocable.

The exact password policy is a platform security configuration, not a hard-coded business rule.

### 4.3 Multi-Factor Authentication

MFA is mandatory for Platform Operators.

The initial implementation should support:

- Authenticator-based TOTP.
- Single-use recovery codes.

Recovery codes must be stored securely and must not be retrievable in plaintext after generation.

High-risk operations require recent authentication assurance.

Future options include:

- Passkeys.
- FIDO2 security keys.
- Hardware-backed authentication.

MFA enrollment must be completed before an operator receives privileged access.

MFA reset is itself a sensitive operation. It must require an independently verified recovery procedure, produce an audit event, and invalidate affected sessions.

### 4.4 Authentication Assurance

Authentication assurance is evaluated separately from authorization.

A valid permission does not eliminate the need for stronger authentication when an operation is sensitive.

The initial assurance levels are:

| Level | Meaning | Typical use |
|---|---|---|
| AAL1 | Authenticated primary credential | Restricted, low-risk account operations |
| AAL2 | Primary credential plus MFA | Normal Platform Operator access |
| Step-up | Recent re-authentication with required MFA | Privileged and critical operations |

These labels are internal assurance classifications, not a claim of formal certification.

Step-up authentication must be required for operations such as:

- Creating or modifying privileged roles.
- Assigning high-risk roles.
- Changing platform security policies.
- Approving customer-data access.
- Activating emergency access.
- Modifying sensitive billing records.
- Resetting another operator's MFA.

The required authentication assurance and maximum authentication age must be configurable.

## 5. Session and Token Security

### 5.1 Session Model

The initial browser-based Platform interface should use secure server-managed authentication sessions.

Session security requirements:

1. Use HTTPS for all authenticated communication.
2. Set authentication cookies as Secure and HttpOnly.
3. Use an appropriate SameSite policy.
4. Rotate session identifiers after authentication and privilege changes.
5. Enforce idle and absolute session expiration.
6. Support explicit logout and server-side session revocation.
7. Invalidate sessions after account suspension or deactivation.
8. Invalidate relevant sessions after password or MFA recovery.
9. Protect state-changing requests against CSRF.
10. Never place long-lived credentials in browser local storage.

### 5.2 Session Registry

Platform IAM must maintain enough server-side session information to support:

- Session identification.
- Operator association.
- Authentication time.
- MFA assurance.
- Creation time.
- Last activity.
- Expiration.
- Revocation status.
- Relevant device and client metadata.

Session metadata must be minimized and protected.

### 5.3 Token Use

If access tokens are required for API or service communication:

- Tokens must have short lifetimes.
- Issuer and audience must be validated.
- Signing keys must be managed securely.
- Token algorithms must be explicitly configured.
- Sensitive claims must not be included unnecessarily.
- Refresh-token rotation and reuse detection must be implemented where refresh tokens are used.
- Revocation-sensitive authorization must not rely exclusively on token claims.

Platform authorization state remains authoritative on the server.

### 5.4 Authorization Freshness

Role assignments, operator status, and security grants may change while a session is active.

Therefore:

- Sensitive authorization decisions must use current server-side state.
- Permission caches must have bounded lifetimes.
- Revocation must invalidate relevant caches.
- Security-critical actions must not rely on stale authorization snapshots.
- Authorization cache failure must not cause an allow decision.

## 6. Authorization Enforcement

### 6.1 General Enforcement

Platform authorization follows the authorization catalog.

Each protected operation must evaluate:

1. Authenticated Platform identity.
2. Active Platform Operator status.
3. Requested permission.
4. Effective role assignments.
5. Role lifecycle.
6. Assignment lifecycle and effective period.
7. Scope compatibility.
8. Delegation restrictions where relevant.
9. Resource ownership.
10. Additional business policies.
11. Additional security grants where applicable.

Failure to establish any required condition results in denial.

### 6.2 Server-Side Authority

The following are not authoritative by themselves:

- Client-supplied role names.
- Client-supplied permission lists.
- Client-supplied Tenant or Academy identifiers.
- UI visibility.
- Hidden form fields.
- URL parameters.
- Unvalidated token claims.

The server must independently resolve the requested resource and verify that the operator's assignment covers it.

### 6.3 Module-Owned Policies

Platform IAM owns:

- Platform identity.
- Platform role definitions.
- Platform permission definitions.
- Platform assignments.
- Delegation.
- Customer-data access grants.
- Emergency access authorization.

Other modules own their business invariants.

For example:

- Tenancy owns Tenant and Academy lifecycle rules.
- Subscription and Billing owns subscription and payment rules.
- Provisioning infrastructure owns provisioning execution constraints.
- Platform IAM owns whether an operator is authorized to request an operation.

A permission does not bypass the target module's business validation.

### 6.4 Cross-Context Isolation

Platform IAM must not grant permissions in:

- Tenant Administration IAM.
- Academy IAM.
- Individual Academy role catalogs.

Platform Operator authorization and customer administrative authorization remain separate.

## 7. Privileged Operation Protection

### 7.1 Privileged Operations

The following operations require elevated protection:

- Creating or deactivating Platform Operators.
- Changing privileged role composition.
- Assigning or revoking high-risk roles.
- Creating or modifying authorization delegations.
- Changing platform security policies.
- Approving customer-data access.
- Activating emergency access.
- Managing signing or encryption key configuration.
- Modifying audit retention policies.

### 7.2 Required Controls

Depending on operation risk, controls include:

- Strong authentication.
- Recent MFA verification.
- Explicit permission.
- Explicit scope.
- Approval workflow.
- Separation of duties.
- Detailed audit event.
- Notification to relevant security personnel.

The operation must not proceed if required approval or assurance is missing.

### 7.3 Separation of Duties

The normal workflow must prevent:

- Self-approval of customer-data access.
- Self-approval of high-risk role assignments.
- Unauthorized changes to the approval policy by the person benefiting from the change.
- Modification of historical audit records by the operator being audited.

Emergency exceptions must be explicit and independently reviewed.

## 8. Customer-Data Access Security

### 8.1 Default Deny

Platform Operators do not automatically receive access to customer academic data.

Platform roles such as Support Operator, Security Operator, or Platform Administrator are insufficient by themselves.

### 8.2 Access Grant Requirements

A CustomerDataAccessGrant must establish:

- Requesting operator.
- Target Tenant.
- Target Academy where applicable.
- Requested data boundary.
- Business purpose.
- Access justification.
- Permitted operations.
- Approval record.
- Effective time.
- Expiration time.
- Revocation state.

The grant must be limited to the minimum data and operations necessary.

### 8.3 Access Gateway

Customer-data access must use a controlled application-level gateway.

The gateway must:

1. Authenticate the calling Platform service.
2. Validate the trusted access context.
3. Validate the grant state and expiration.
4. Validate the target Tenant and Academy.
5. Enforce the approved data boundary.
6. Enforce permitted operations.
7. Record access activity.
8. Reject expired, revoked, malformed, or mismatched grants.

A caller must not be able to expand its grant by changing request parameters.

### 8.4 Academy-Side Enforcement

The Academy Data Plane must validate trusted internal access context.

The trusted context must be protected against:

- Forgery.
- Replay.
- Cross-Academy substitution.
- Scope expansion.
- Expiration bypass.

The exact signed or cryptographically bound protocol will be defined in the integration contract.

### 8.5 Prohibited Access Patterns

Ordinary Platform support workflows must not provide:

- Direct unrestricted Academy database credentials.
- Arbitrary SQL execution against Academy databases.
- General database administration through the support interface.
- Unrestricted browsing of customer academic records.
- Credential or secret extraction.

Exceptional infrastructure recovery must use separately controlled operational procedures.

### 8.6 Data Minimization

The gateway should return only the information necessary for the approved purpose.

Access to one Academy must not imply access to another Academy belonging to the same Tenant.

Access to Tenant metadata must not imply access to Academy academic records.

## 9. Emergency Access Security

### 9.1 Purpose

Emergency access exists for exceptional incidents where normal authorization workflows cannot provide timely access.

It is not a convenient alternative to ordinary customer-data access approval.

### 9.2 Activation Requirements

Emergency access must require:

- A documented incident or emergency reason.
- An identified operator.
- A specific target.
- A defined access boundary.
- A permitted operation set.
- A limited duration.
- An authorization decision.
- An auditable activation event.

Where the normal approval workflow cannot be used, the exceptional procedure must be explicitly defined and subject to independent review.

### 9.3 Emergency Access Restrictions

Emergency access must:

- Expire automatically.
- Be revocable immediately.
- Be limited to the specified target.
- Be limited to approved operations.
- Produce detailed audit events.
- Trigger appropriate security notifications.
- Require post-event review.

Emergency access must never become a permanent role assignment.

## 10. Secrets and Cryptographic Material

### 10.1 Secret Storage

The following must never be stored in source control:

- Database passwords.
- Signing keys.
- Encryption keys.
- API secrets.
- Payment-provider credentials.
- Recovery secrets.
- Internal service credentials.

Production secrets must be stored in an appropriate secret-management facility.

Development configuration must use local secrets or environment-specific secure configuration.

### 10.2 Key Management

Cryptographic keys must have:

- Defined ownership.
- Controlled access.
- Rotation procedures.
- Revocation procedures.
- Secure backup where appropriate.
- Auditable administrative changes.

Signing-key rotation must support a controlled transition period without accepting untrusted keys.

### 10.3 Encryption

Sensitive information must be protected in transit using TLS.

Sensitive data at rest must use appropriate database, storage, or application-level encryption according to the data classification and infrastructure threat model.

Application-level encryption keys must be managed separately from encrypted data.

### 10.4 Recovery Secrets

Recovery codes and other authentication recovery material must be protected using suitable one-way or cryptographic storage mechanisms.

They must never appear in application logs, analytics, or support exports.

## 11. Internal Service Communication

### 11.1 Trust Model

Internal network location alone does not establish trust.

Services must authenticate each other using a defined service identity mechanism.

### 11.2 Service Identity

Internal service calls should use managed service credentials or workload identities where supported.

Service credentials must be:

- Scoped to the required service.
- Rotatable.
- Revocable.
- Protected from unauthorized disclosure.
- Auditable.

### 11.3 Trusted Authorization Context

Internal calls that exercise customer-data access must carry a verifiable authorization context.

The context must identify:

- Calling service.
- Original operator where applicable.
- Customer-data grant.
- Target Tenant and Academy.
- Approved purpose.
- Allowed operations.
- Expiration.
- Unique request or correlation identifier.

The receiving service must validate this context rather than trusting arbitrary forwarded headers.

### 11.4 Network Segmentation

Control Plane and Academy Data Plane communication must be restricted to necessary paths.

Database access must not be exposed publicly.

Network controls complement application authorization; they do not replace it.

## 12. Audit Security

### 12.1 Audit Events

Security-relevant events include:

- Successful and failed authentication.
- MFA enrollment, reset, and recovery.
- Session creation and revocation.
- Operator activation, suspension, and deactivation.
- Role creation and modification.
- Role assignment and revocation.
- Delegation creation and revocation.
- Customer-data access requests and decisions.
- Customer-data gateway usage.
- Emergency access activation and review.
- Security policy changes.
- Sensitive configuration changes.
- Authorization failures for high-risk operations.

### 12.2 Audit Event Content

Where applicable, an audit event should contain:

- Event identifier.
- Event type.
- Timestamp.
- Actor identity.
- Actor context.
- Target resource.
- Target scope.
- Action.
- Outcome.
- Reason or business justification.
- Correlation identifier.
- Source service.
- Relevant approval reference.

Audit records must not contain passwords, tokens, recovery codes, or unnecessary customer data.

### 12.3 Integrity and Access

Audit records must be protected from unauthorized modification and deletion.

Ordinary Platform Operators must not be able to alter historical audit events.

Audit storage should support tamper detection and restricted administrative access.

Retention and archival policies must be defined separately.

### 12.4 Audit Failure

The system must distinguish between:

- Operations that must fail if their required audit record cannot be persisted.
- Low-risk operations that may continue under a documented, monitored audit degradation policy.

Critical privileged actions must not silently proceed without their required audit evidence.

## 13. Security Monitoring and Alerting

Security monitoring should detect:

- Repeated failed authentication.
- Suspicious authentication locations or devices where detection is supported.
- Unusual MFA recovery activity.
- Privileged role assignment changes.
- Repeated authorization failures.
- Unexpected cross-Academy access attempts.
- Customer-data access outside expected patterns.
- Emergency access activation.
- Unusual internal service communication.
- Audit pipeline failures.
- Unexpected changes to security configuration.

Alerts must include enough context for investigation without exposing secrets or unnecessary customer information.

Detection rules and thresholds are operational configuration.

## 14. Threat Model

### 14.1 Threat Actors

The initial threat model considers:

- External attackers.
- Compromised Platform Operator accounts.
- Malicious or careless insiders.
- Compromised internal services.
- Compromised Academy environments.
- Unauthorized infrastructure users.
- Third-party integration compromise.

### 14.2 Threats and Mitigations

| Threat | Potential impact | Primary mitigation |
|---|---|---|
| Credential theft | Unauthorized operator access | MFA, secure recovery, lockout, monitoring |
| Session theft | Session impersonation | Secure cookies, short lifetimes, revocation |
| Privilege escalation | Unauthorized administrative control | Scoped RBAC, delegation checks, approval |
| Forged scope identifiers | Cross-Tenant or cross-Academy access | Server-side ownership resolution |
| Stale permission cache | Continued access after revocation | Bounded cache lifetime and invalidation |
| Customer-data grant forgery | Unauthorized customer-data access | Trusted grant validation and protected context |
| Replay of internal access context | Repeated unauthorized operations | Expiration, unique identifiers, replay controls |
| Compromised support operator | Customer data exposure | No implicit data access, explicit grants |
| Malicious administrator | Privilege abuse | Separation of duties, audit, monitoring |
| Audit tampering | Loss of investigation evidence | Restricted write access and integrity controls |
| Secret leakage | Service or signing-key compromise | Secret management and rotation |
| Cross-Academy routing flaw | Data isolation breach | Trusted Academy resolution and independent DB boundaries |
| Emergency access abuse | Exceptional access misuse | Time limits, narrow scope, review |
| Denial of service | Platform administration disruption | Rate limiting, resilience, monitoring |

### 14.3 Trust Assumptions

The architecture assumes:

- Platform authentication services are protected.
- Service identities are managed securely.
- Academy database credentials are isolated.
- Internal authorization context cannot be forged.
- Security events are persisted through protected infrastructure.
- Administrative access to production infrastructure is restricted.

These assumptions must be validated during deployment and operations planning.

## 15. Security Failure Behavior

The system must fail closed when:

- Platform identity cannot be established.
- Operator lifecycle cannot be verified.
- Authorization state cannot be resolved for a protected operation.
- Required scope cannot be validated.
- Customer-data grant cannot be validated.
- Emergency authorization is missing or expired.
- Trusted internal service identity cannot be established.
- Cryptographic signature verification fails.

Temporary infrastructure failures must not cause the system to treat an unknown authorization state as permission.

Recovery and availability procedures must preserve these security guarantees.

## 16. Incident Response

The initial incident response lifecycle is:

1. Detect a suspected security incident.
2. Record and classify the incident.
3. Contain affected identities, sessions, grants, or services.
4. Revoke compromised credentials or authorizations.
5. Preserve relevant audit and investigation evidence.
6. Investigate affected resources and access boundaries.
7. Recover affected services and credentials.
8. Verify security controls before restoring normal operations.
9. Document findings and corrective actions.
10. Review the incident and update the threat model where necessary.

Platform IAM must provide mechanisms to:

- Suspend a Platform Operator.
- Revoke active sessions.
- Revoke role assignments.
- Revoke delegations.
- Revoke customer-data access grants.
- Revoke emergency access.
- Disable compromised internal service credentials through the appropriate infrastructure controls.

Incident response ownership and escalation procedures belong to the operational security model.

## 17. Security Requirements for Implementation

The initial implementation must satisfy these requirements:

1. ASP.NET Core Identity manages Platform Operator authentication.
2. Platform Operators must enroll MFA before receiving privileged access.
3. Platform and Tenant Administration identities remain separate.
4. Authentication cookies and tokens follow secure configuration.
5. Sensitive operations require explicit permission checks.
6. Authorization uses server-side role and assignment state.
7. Role assignments are scope-bound.
8. Delegation cannot exceed the delegator's authority.
9. Customer-data access requires an explicit active grant.
10. Customer-data access is mediated through a controlled gateway.
11. Emergency access has a separate lifecycle and authorization mechanism.
12. Session and privilege revocation must be enforceable.
13. Secrets must not be stored in source control or ordinary logs.
14. Security-relevant actions must produce protected audit events.
15. Authorization and grant validation failures must deny access.
16. Cross-Academy access must be denied unless explicitly authorized through an approved integration.
17. Security-sensitive operations must support correlation and investigation.
18. Security controls must be tested independently from UI behavior.

## 18. Open Security Decisions

The following decisions remain open:

1. Exact password length and complexity policy.
2. Exact idle and absolute session timeouts.
3. Maximum acceptable authentication age for each privileged operation.
4. Whether passkeys are included in the initial release.
5. Whether device registration or trusted-device policies are required.
6. Exact account lockout and throttling thresholds.
7. Exact token strategy for internal and external API clients.
8. Internal service identity mechanism.
9. Trusted customer-data authorization context format.
10. Signing-key and encryption-key management infrastructure.
11. Audit storage technology and tamper-evidence mechanism.
12. Audit retention periods.
13. Security alerting and incident escalation ownership.
14. Emergency access approval and post-event review time limits.
15. Whether customer approval is required for specific categories of customer-data access.
16. Whether customer-data access can include read-only support diagnostics in the initial release.

These decisions must be resolved before production deployment. They do not prevent defining the initial domain and application boundaries.

## 19. Related Documents

- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/iam-module-boundaries.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
- `docs/04-architecture-decisions/ADR-0018-explicit-customer-data-access.md`

## 20. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM security architecture and threat model |
