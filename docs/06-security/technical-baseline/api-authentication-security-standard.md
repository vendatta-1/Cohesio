# API Authentication and Security Standard

**Status:** Accepted baseline  
**Security criticality:** High

## 1. Purpose

Define Cohesio's authentication, token issuance, external identity, authorization enforcement, rate limiting, secrets, session security and security audit requirements.

## 2. Security architecture

Cohesio uses three distinct identity contexts:

1. Platform IAM.
2. Tenant Administration IAM.
3. Academy IAM.

These contexts must not be collapsed into a single global role model.

ASP.NET Core Identity manages user accounts and credentials within the relevant identity store.

OpenIddict provides OAuth 2.0 and OpenID Connect protocol capabilities for Cohesio-issued tokens.

ASP.NET Core Authorization enforces access to API resources.

The existing scoped RBAC model remains the authority for permissions.

## 3. Authentication responsibilities

### ASP.NET Core Identity

Responsible for:
- Local account management.
- Password hashing.
- Password verification.
- Lockout and account security.
- Email confirmation.
- Password reset.
- MFA support.
- External login association.
- Security stamps and supported account security workflows.

Do not implement custom password hashing or custom credential storage.

### OpenIddict

Responsible for the OAuth 2.0 / OpenID Connect authorization-server capabilities selected for Cohesio.

It must not become the source of truth for Academy membership or business permissions.

Cohesio remains responsible for identity-context validation and authorization decisions.

### ASP.NET Core Authorization

Responsible for:
- Authentication policy integration.
- Permission checks.
- Resource authorization.
- Scope enforcement.
- Denial of unauthorized access.

## 4. Token architecture

Cohesio issues its own tokens.

External provider access tokens must not be treated as Cohesio API access tokens.

Use short-lived access tokens and controlled refresh-token lifecycle management.

Token design must define:
- Issuer.
- Audience.
- Subject.
- Identity context.
- Context identifier where applicable.
- Token identifier.
- Issued-at and expiry.
- Allowed scopes.
- Authentication strength where relevant.

Do not place large, frequently changing permission lists in tokens.

Current server-side authorization assignments remain authoritative. A valid token does not guarantee that a role assignment is still active.

## 5. OAuth2 / OIDC flows

For browser-based first-party clients, use Authorization Code Flow with PKCE.

Do not use the Resource Owner Password Credentials grant.

Do not invent a custom OAuth protocol.

Client types and redirect URIs must be registered and validated.

Redirect URIs must use exact registered values. Wildcard redirect URIs are prohibited for production clients.

Token endpoints and authorization endpoints must use HTTPS in production.

## 6. Identity context selection

Authentication must establish which Cohesio identity context is being used.

A user may have different identities or memberships in different contexts.

A request must not silently switch context based only on a client-provided TenantId or AcademyId.

The server must validate:
- The authenticated subject.
- The selected identity context.
- The context's active status.
- The subject's membership or administrative assignment.
- The requested resource's ownership chain.

A Platform identity must not automatically become an Academy identity.

A Tenant Administrator must not automatically become an Academy Administrator.

An Academy user must not gain access to another Academy.

## 7. Authorization

Use the established contextual scoped RBAC model.

Authorization requirements:
- Explicit permission IDs.
- Scoped role assignments.
- Delegation limits.
- Resource ownership checks.
- Fail-closed behavior.
- Current server-side assignment validation.
- Cross-Academy denial by default.

Authentication answers who the caller is. Authorization answers what the caller may do.

Never treat a role name, email address, provider name or client-supplied context identifier as sufficient authorization.

## 8. External authentication providers

Initial supported external providers:
- Google.
- GitHub.

Microsoft may be considered as a later provider.

External provider authentication is an alternative way to prove control of an external account. It does not create Cohesio business permissions.

Provider integration must use maintained ASP.NET Core authentication handlers and the supported OAuth/OIDC protocol.

### Google

Use Google's OpenID Connect-compatible authentication integration.

Validate the provider's identity response and stable subject identifier.

Request only the scopes necessary for authentication and basic profile information.

### GitHub

Use GitHub OAuth authentication.

Use the stable GitHub user identifier as the external provider key.

Email addresses may be unavailable, private or changed. Do not use email as the provider's stable identity key.

Request only the minimum scopes required for sign-in.

### External identity persistence

Store:
- Cohesio user identifier.
- Provider name.
- Stable provider subject/user identifier.
- Provider association metadata required for account management.
- Creation and last-used timestamps where appropriate.

Do not store provider passwords.

Provider access tokens must not be retained unless a separately approved feature requires them. If retained, encrypt them and define purpose, scope, expiry and revocation behavior.

## 9. Account linking

Account linking must be an explicit authenticated workflow.

Rules:
- Require an authenticated Cohesio session before linking a provider to an existing account.
- Require a fresh provider authentication challenge.
- Validate provider callback state and correlation.
- Verify the provider subject identifier.
- Prevent the same external identity from being linked to multiple Cohesio users.
- Do not automatically link accounts solely because email addresses match.
- Require explicit confirmation and appropriate reauthentication before unlinking.
- Prevent removal of the final usable sign-in method unless a safe recovery method is established.

If a provider returns a verified email matching an existing account, the application may offer a secure linking or recovery workflow. It must not silently merge accounts.

## 10. MFA and privileged access

MFA must be supported for local accounts.

Require stronger authentication for:
- Platform operators.
- Tenant administrators with high-impact privileges.
- Academy administrators with high-impact privileges.
- Security-sensitive account changes.

Authenticator-based TOTP is the initial MFA option.

Recovery codes must be securely generated, stored and invalidated after use.

MFA enrollment, removal and recovery must generate security audit events.

External provider MFA assurance must not be assumed equivalent to Cohesio MFA without an explicit assurance policy.

## 11. Account lifecycle

Implement secure workflows for:
- Registration.
- Email confirmation.
- Invitation acceptance.
- Password reset.
- Account recovery.
- Login lockout.
- Session revocation.
- Provider linking and unlinking.
- MFA enrollment and recovery.
- Account suspension and reactivation.

Responses must avoid unnecessary account enumeration.

Invitations must be bound to their intended context and purpose, expire, and be single-use or safely idempotent.

## 12. Rate limiting

Use ASP.NET Core's built-in rate-limiting middleware.

No third-party rate-limiting package is required initially.

Define named policies for:
- Global request protection.
- Anonymous requests.
- Login.
- Registration.
- Password reset.
- OTP and MFA verification.
- Invitation and account recovery.
- Expensive query or export endpoints.
- Sensitive write operations.

Use suitable limiter algorithms:
- Fixed window or sliding window for request frequency.
- Token bucket for burst-tolerant endpoints.
- Concurrency limiter for expensive concurrent work.

Partition keys must be derived from trusted server-side values.

Possible partition dimensions:
- Remote IP address for anonymous traffic.
- Authenticated subject identifier.
- Validated identity context.
- Endpoint policy.

Never trust a client-supplied AcademyId or TenantId as the sole rate-limit identity.

Be careful with unbounded attacker-controlled partition keys because they can exhaust memory.

Configure forwarded headers only from explicitly trusted reverse proxies. Do not blindly trust arbitrary X-Forwarded-For values.

### Multi-instance behavior

The built-in ASP.NET Core limiter maintains counters in each application instance.

This is acceptable for the initial single-instance deployment.

If multiple instances require globally coordinated limits, use a shared gateway or a deliberately designed distributed limiter. Redis may be evaluated at that stage.

Rate limiting is not a substitute for DDoS protection at the network edge.

## 13. HTTP security

Production requirements:
- HTTPS.
- Secure cookie configuration where cookies are used.
- Secure, HttpOnly and appropriate SameSite cookie settings.
- Explicit CORS allowlists.
- CSRF protection for cookie-authenticated state-changing requests.
- Appropriate security headers.
- Safe redirect handling.
- Request size limits.
- Input validation.
- Output encoding by the relevant presentation technology.
- No sensitive details in error responses.

CORS is not an authorization mechanism.

## 14. Secrets and cryptographic material

Development:
- .NET User Secrets or local environment variables.
- No credentials in Git.
- No production credentials in developer settings.

Production:
- Use a managed secret store or protected deployment secret mechanism.
- Restrict access by workload identity where possible.
- Rotate secrets and signing/encryption keys.
- Protect OpenIddict signing and encryption credentials.
- Protect ASP.NET Core Data Protection keys.
- Back up key material securely.
- Document key rotation and recovery.

Do not commit OAuth client secrets for Google or GitHub.

## 15. Data Protection

Use ASP.NET Core Data Protection for supported protected application data and cookie-related purposes.

In multi-instance production deployments, persist and protect the Data Protection key ring appropriately.

Do not use Data Protection as a replacement for a dedicated encryption design for arbitrary business data.

## 16. Security audit

Record security-sensitive events, including:
- Successful and failed authentication events according to retention policy.
- Lockouts.
- Password resets.
- MFA enrollment and removal.
- Provider linking and unlinking.
- Session revocation.
- Role and permission changes.
- Privileged operations.
- Account suspension.
- Security configuration changes.

Audit records must identify actor, identity context, target, action, timestamp and relevant correlation information.

Do not record passwords, access tokens, refresh tokens, authorization codes or recovery secrets.

## 17. Security monitoring

Use OpenTelemetry-compatible tracing and metrics.

Monitor:
- Authentication failure rates.
- Rate-limit rejections.
- Lockout frequency.
- Token validation failures.
- Authorization denials.
- Suspicious account-linking attempts.
- Outbox processing failures where security notifications are involved.

Do not expose personal or secret values as metric labels.

## 18. Security testing

Required tests include:
- Cross-Academy access denial.
- Cross-Tenant access denial.
- Platform/Tenant/Academy context separation.
- Expired and revoked token handling.
- Invalid issuer and audience rejection.
- PKCE and redirect URI validation.
- External login callback validation.
- Duplicate external identity prevention.
- Account-linking security.
- MFA and recovery behavior.
- Rate-limit enforcement.
- CSRF behavior for cookie-authenticated endpoints.
- Privilege escalation attempts.

## 19. Implementation sequencing

1. Implement local Identity foundations.
2. Implement OpenIddict configuration and first-party token flow.
3. Implement identity-context resolution.
4. Integrate scoped RBAC authorization.
5. Implement MFA and account recovery.
6. Implement Google external login.
7. Implement GitHub external login.
8. Implement secure account linking and unlinking.
9. Add rate-limit policies.
10. Complete security audit and automated security tests.

Google and GitHub are part of the designed capability, but should not delay establishing the core identity and token model.

## 20. Related standards

- Platform IAM Security Model
- Authorization Model
- Exception Handling and Error Infrastructure Standard
- Configuration, Logging and Observability Standard
- Testing Infrastructure and Quality Standard
