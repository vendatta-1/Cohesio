# Cohesio IAM Authentication & HTTP API Reference

**Document ID:** COH-ENG-IAM-AUTH-API  
**Version:** 1.5  
**Status:** Under Review  
**Date:** 2026-12-30  
**Module:** IAM (`Cohesio.IAM.Application`, `Cohesio.IAM.Infrastructure`, `Cohesio.IAM.Presentation`)  
**Related Standards:** [API Authentication Security Standard](../../../06-security/technical-baseline/api-authentication-security-standard.md), [External Authentication Provider Standard](../../../06-security/technical-baseline/external-authentication-provider-standard.md), [ADR-0024](../../../03-architecture/decisions/ADR-0024-iam-isolated-identity-and-jwt-authentication.md)

---

## 1. Authentication Architecture

### 1.1 Two-Layer Verification Model
Successful password verification in ASP.NET Core Identity is **never** sufficient on its own to issue a token:

1. **Identity Layer (`UserManager<TIdentityUser>`):**
   - Verifies password hash, lockout state (`MaxFailedAccessAttempts = 5`, `15 min` lockout), security stamp, email confirmation, TOTP codes, and recovery codes.
2. **Domain Lifecycle Layer:**
   - **Platform:** Requires `PlatformOperator.Status == Active`.
   - **Tenant:** Requires `TenantAccount.Status == Active` AND an active `TenantMembership` for the requested (or default) `TenantId`.
   - **Academy:** Requires `AcademyAccount.IsEligibleForAuthentication` (`Status == Active`, rejecting `PendingActivation`, `Locked`, `Suspended`, `Deactivated`) AND `AcademyMembership.IsEligibleForAuthorization` (`Status == Active`).

All public sign-in failures return generic anti-enumeration errors (`IamAuth.InvalidCredentials`) so callers cannot probe account existence or status.

### 1.2 Isolated JWT Bearer Schemes, AAL2 & Dynamic Permission Policies

| Context | Authentication Scheme | Base Policy | MFA Step-Up Policy (`amr == "mfa"`) | Dynamic Catalog Permission Policy |
|---|---|---|---|---|
| **Platform** | `Cohesio.Platform.Bearer` | `Cohesio.IAM.PlatformAuthenticated` | `Cohesio.IAM.PlatformAal2` | `IamPermission:Platform:{permissionCode}` |
| **Tenant (self-service)** | `Cohesio.Tenant.Bearer` | `Cohesio.IAM.TenantAuthenticated` | `Cohesio.IAM.TenantAal2` | `IamPermission:Tenant:{permissionCode}` |
| **Tenant (management)** | `Cohesio.Platform.Bearer`, `Cohesio.Tenant.Bearer` | `Cohesio.IAM.ControlPlaneAuthenticated` | — | `IamPermission:Tenant:{permissionCode}` (Platform actors require `platform.tenants.manage`) |
| **Academy** | `Cohesio.Academy.Bearer` | `Cohesio.IAM.AcademyAuthenticated` | `Cohesio.IAM.AcademyAal2` | `IamPermission:Academy:{permissionCode}` (enforces route `academyId` match + optional `branchId` scope) |

Dynamic permission policies are resolved by `IamPermissionPolicyProvider` and evaluated server-side (fail-closed) by `IamPermissionAuthorizationHandler` using `IPlatformAuthorizationService`, `ITenantAuthorizationService`, and `IAcademyAuthorizationService`.

All three JWT Bearer schemes pin `ValidAlgorithms = [SecurityAlgorithms.HmacSha256]`, `RequireSignedTokens = true`, `RequireExpirationTime = true`, and execute `JwtBearerEvents.OnTokenValidated` against `ITokenRevocationStore` (backed by Redis via `RedisTokenRevocationStore`) so revoked sessions (`sid`) or revoked actors (`iat <= revokedBeforeUtc`) are rejected immediately even before the 15-minute access token expires.

### 1.3 Minimal Token Claims
Access tokens intentionally omit permission lists (permissions are evaluated server-side by the authorization services):
- `sub` — Identity User ID
- `jti` — Unique JWT ID
- `iat` — Issued-at Unix timestamp (from `IClock`)
- `sid` — Persisted Auth Session ID
- `amr` — `"pwd"` (`Aal1`) or `"mfa"` (`Aal2`)
- `cohesio:actor_id` — Domain actor ID (`PlatformOperatorId`, `TenantAccountId`, or `AcademyAccountId`)
- `cohesio:actor_type` — `Human`
- `cohesio:identity_context` — `Platform`, `Tenant`, or `Academy`
- `cohesio:context_id` — Active `TenantId` or `AcademyId` (omitted for Platform)

### 1.4 Refresh Token Rotation, Replay Detection, Concurrency Cap & Cookie Transport
- Raw refresh tokens (`48` cryptographic random bytes, Base64Url) are returned **once** to the client; only their **SHA-256 hex digest** is persisted.
- Each actor is capped at `MaxConcurrentSessions` (default **5**) active sessions per context; signing in beyond the cap automatically evicts the oldest active session in PostgreSQL and revokes its `sid` in Redis.
- Refreshing a valid session revokes the previous session (`RevokedAtUtc`, `ReplacedBySessionId`), revokes its `sid` in Redis, and issues a replacement session inside the same `TokenFamilyId`.
- If a previously rotated refresh token is presented again (`RevokedAtUtc != null && ReplacedBySessionId != null`), the service treats it as a **token theft / replay attack**, immediately revokes **every active session in that `TokenFamilyId`** in PostgreSQL and Redis, dispatches an `AuthNotificationType.SecurityAlert`, and returns `IamAuth.RefreshTokenReplayDetected` (`401`).
- **XSS-Safe Browser Cookie Transport (`RefreshTokenCookieHelper`):** Browser SPAs may send header `X-Auth-Transport: cookie` on sign-in/refresh/MFA verify; the API then sets an `HttpOnly; SameSite=Strict` cookie (`cohesio_platform_rt`, `cohesio_tenant_rt`, `cohesio_academy_rt`) scoped strictly to that context's `/auth` path, redacts `refreshToken` from the JSON response body, accepts the cookie automatically on `/auth/refresh`, and clears it on sign-out. Native/Scalar clients continue to use JSON tokens by default.

### 1.5 Multi-Factor Authentication (TOTP + Recovery Codes)
1. `POST .../auth/mfa/enrollment` generates/retrieves a Base32 shared key and `otpauth://totp/...` provisioning URI.
2. `POST .../auth/mfa/enrollment/confirm` validates a live 6-digit RFC 6238 TOTP code, enables 2FA, and returns **10 single-use recovery codes** (displayed once, never retrievable later).
3. Subsequent sign-in returns `Status = MfaRequired` with an opaque short-lived `MfaChallengeId` (hashed in `mfa_challenges`, 5-minute TTL).
4. `POST .../auth/mfa/verify` accepts either a TOTP code or a single-use recovery code (preserving hyphen formatting) and upgrades the session to `Assurance = Aal2`.
5. Disabling MFA requires **both** the current password and a valid TOTP or recovery code, and rotates the security stamp.

### 1.6 External Authentication Providers (Pass 2 — Google OIDC JWKS & GitHub OAuth 2.0 + PKCE)
- Available for **Tenant IAM** and **Academy IAM** (Platform Operators remain strictly controlled).
- **Zero-Trust Server-Side Verification (`IExternalIdentityVerifier` / `ExternalIdentityVerifier`):**
  - **Google OIDC:** Validates ID tokens against Google's live OIDC discovery JWKS (`ConfigurationManager<OpenIdConnectConfiguration>`), pinning `RS256`, issuer (`https://accounts.google.com`), configured `ClientId` audience, and lifetime, and rejecting `email_verified != true` (`IamAuth.ExternalEmailUnverified`).
  - **GitHub OAuth 2.0 + PKCE:** Requires a server-issued single-use CSRF `state` nonce (`POST .../auth/external/state`, stored in Redis with 10-min TTL and bound to `(IdentityContext, Provider, ContextId)`), validates `redirectUri` against `AllowedRedirectUris`, exchanges `code` (+ optional PKCE `code_verifier`) directly with GitHub, and fetches the immutable numeric GitHub user ID (`/user`) and primary verified email (`/user/emails`).
- Matches accounts **exclusively** by immutable provider subject ID stored in `identity_user_logins` — never blind email auto-linking — and prevents linking one external subject to multiple accounts (`IamAuth.ExternalLoginConflict`).
- Raw client-supplied claims endpoints (`/auth/external/sign-in`, `/auth/external/login`) remain permanently closed.

### 1.7 Hashed Opaque Single-Use Password Reset Tokens
- Initiating password recovery revokes any previously issued unused reset tokens for that user, generates a 48-byte cryptographic `Base64Url` token, stores only its **SHA-256 hash** in `password_reset_tokens` with a short `IClock`-controlled TTL (default **15 minutes**), and dispatches the raw token out-of-band via `IAuthNotificationDispatcher`.
- Resetting a password requires only `{ "token", "newPassword" }` (no email needed), validates hash, unconsumed/unrevoked state, and `IClock` expiration, executes an internal server-side ASP.NET Core Identity reset, marks `ConsumedAtUtc`, rotates `SecurityStamp`, and revokes all active sessions.
- ASP.NET Core Identity's `DataProtectionTokenProviderOptions.TokenLifespan` is tightened to **30 minutes** (down from the 24-hour framework default).

### 1.8 Secret Redaction & Public Endpoint Rate Limiting
- All 23 credential-bearing auth commands override `ToString()` to emit `[REDACTED]` for passwords, tokens, refresh tokens, MFA challenges, and codes so secrets never leak into logs or exception diagnostics.
- Public authentication endpoints declare ASP.NET Core rate-limiting policies registered in `AddIamAuthentication(...)` returning `429 Too Many Requests`:
  - `Cohesio.IAM.PublicAuth` (20 requests / 1 min per IP): sign-in, external login, MFA verify, session refresh.
  - `Cohesio.IAM.PasswordRecovery` (5 requests / 5 min per IP): forgot-password, reset-password, student self-registration, email verification.

### 1.9 Outbox-Backed Transactional Email Delivery (`IAuthNotificationDispatcher` + `IEmailSender`)
Password-reset, email-verification, and replay-attack security alerts are never returned inside public HTTP responses. `OutboxAuthNotificationDispatcher` persists every `AuthNotificationMessage` into the originating context's `outbox_messages` table (`iam.auth.notification.v1`), where `OutboxBackgroundWorker<TContext>` claims it outside an open DB transaction and `AuthNotificationOutboxProcessor` renders HTML + plain-text emails (`AuthEmailTemplateRenderer`) and sends them via `SmtpEmailSender` (capturable locally in **Mailpit** at `http://localhost:8025`, and also logged in Development when `Cohesio:Iam:Email:LogTokensInDevelopment = true`).

### 1.10 Retry-Safe HTTP Idempotency (`Idempotency-Key`)
All 15 IAM resource creation and provisioning endpoints (`POST .../operators`, `/provision`, `/accounts`, `/memberships`, `/roles`, `/role-assignments`, `/delegations`) attach `.WithIdempotency(IdempotencyScope.*, ...)`. Sending `Idempotency-Key: <unique-key>` stores the SHA-256 request hash and replays identical retries (`Idempotency-Replayed: true`) while rejecting mismatched payloads with `409 Conflict` (`Idempotency.KeyConflict`).

---

## 2. Complete HTTP Endpoint Catalog

### 2.1 Platform IAM (`/api/platform/v1`)

| Group | Method & Route | Access | Purpose |
|---|---|---|---|
| **Auth (Public)** | `POST /auth/sign-in` | `AllowAnonymous` | Primary Platform Operator sign-in |
| | `POST /auth/mfa/verify` | `AllowAnonymous` | Complete MFA challenge (TOTP or recovery code) |
| | `POST /auth/refresh` | `AllowAnonymous` | Rotate refresh token & issue new access token |
| | `POST /auth/password/forgot` | `AllowAnonymous` | Anti-enumeration password recovery initiation |
| | `POST /auth/password/reset` | `AllowAnonymous` | Reset password with single-use token & revoke sessions |
| **Auth (Protected)** | `POST /auth/sign-out` | `PlatformAuthenticated` | Revoke current or all sessions |
| | `GET /auth/me` | `PlatformAuthenticated` | Safe profile & informational UI permissions |
| | `POST /auth/password/change` | `PlatformAuthenticated` | Change password & revoke active sessions |
| | `POST /auth/mfa/enrollment` | `PlatformAuthenticated` | Begin TOTP enrollment |
| | `POST /auth/mfa/enrollment/confirm` | `PlatformAuthenticated` | Confirm TOTP & generate recovery codes |
| | `POST /auth/mfa/disable` | `PlatformAuthenticated` | Disable MFA (requires password + second factor) |
| **Sessions** | `GET /sessions` | `PlatformAuthenticated` | List operator sessions (no secrets) |
| | `POST /sessions/{sessionId}/revoke` | `PlatformAuthenticated` | Revoke a specific operator session |
| **Operators** | `POST /operators`, `POST /operators/provision`, `GET /operators`, `GET /operators/{operatorId}` | `PlatformPermission(...)` | Create, atomically provision (with credentials), & query Platform Operators |
| | `POST /operators/{operatorId}/{activate\|suspend\|reactivate\|deactivate}` | `PlatformPermission(...)` | Operator lifecycle transitions (`suspend`/`deactivate` also revoke Redis tokens) |
| **Roles** | `POST /roles`, `GET /roles`, `GET /roles/{roleId}`, `POST /roles/{roleId}/permissions`, `DELETE /roles/{roleId}/permissions/{permissionId}`, `POST /roles/{roleId}/deactivate`, `POST /roles/{roleId}/reactivate` | `PlatformPermission(...)` | Manage Platform roles & permissions |
| **Assignments** | `POST /role-assignments`, `GET /operators/{operatorId}/role-assignments`, `POST /role-assignments/{assignmentId}/{activate\|suspend\|reactivate\|revoke}` | `PlatformPermission(...)` | Manage scoped Platform role assignments |
| **Delegations** | `POST /delegations`, `POST /delegations/{delegationId}/revoke` | `PlatformPermission(...)` | Manage Platform authorization delegations |
| **Authorization** | `POST /authorization/evaluate` | `PlatformAuthenticated` | Evaluate Platform permission at target scope |

### 2.2 Tenant Administration IAM (`/api/v1/tenant-iam`)

| Group | Method & Route | Access | Purpose |
|---|---|---|---|
| **Auth (Public)** | `POST /auth/sign-in` | `AllowAnonymous` | Primary Tenant Account sign-in with active Tenant binding (supports `X-Auth-Transport: cookie`) |
| | `POST /auth/external/state` | `AllowAnonymous` | Issue single-use Redis-backed OAuth CSRF `state` nonce |
| | `POST /auth/external/google` | `AllowAnonymous` | Sign in with server-verified Google OIDC ID token (JWKS) |
| | `POST /auth/external/github` | `AllowAnonymous` | Sign in via server-side GitHub OAuth 2.0 code + PKCE + state exchange |
| | `POST /auth/mfa/verify` | `AllowAnonymous` | Complete MFA challenge |
| | `POST /auth/refresh` | `AllowAnonymous` | Rotate refresh token (body or cookie) & optionally switch active Tenant |
| | `POST /auth/password/forgot` | `AllowAnonymous` | Anti-enumeration password recovery initiation |
| | `POST /auth/password/reset` | `AllowAnonymous` | Reset password & revoke sessions |
| **Auth (Protected)** | `POST /auth/sign-out` | `TenantAuthenticated` | Revoke current or all sessions (DB + Redis + clear cookie) |
| | `GET /auth/me`, `GET /me` | `TenantAuthenticated` | Safe account profile & Tenant memberships |
| | `POST /auth/external/link` | `TenantAuthenticated` | Link server-verified Google ID token or GitHub OAuth code to account |
| | `POST /auth/password/change` | `TenantAuthenticated` | Change password & revoke active sessions |
| | `POST /auth/mfa/enrollment`, `/confirm`, `/disable` | `TenantAuthenticated` | TOTP MFA lifecycle |
| **Sessions** | `GET /sessions`, `POST /sessions/{sessionId}/revoke` | `TenantAuthenticated` | List & revoke Tenant sessions |
| **Accounts** | `POST /accounts`, `POST /accounts/provision`, `GET /accounts/{accountId}`, `POST /accounts/{accountId}/{activate\|suspend\|reactivate\|deactivate}` | `TenantPermission(...)` | Tenant account management & credential provisioning (`suspend`/`deactivate` revoke Redis tokens) |
| **Memberships** | `POST /memberships`, `GET /memberships/{membershipId}`, `POST /memberships/{membershipId}/{activate\|suspend\|reactivate\|revoke}` | `TenantPermission(...)` | Tenant membership lifecycle |
| **Roles** | `POST /roles`, `GET /roles/{roleId}`, `POST /roles/{roleId}/permissions`, `DELETE /roles/{roleId}/permissions/{permissionId}`, `POST /roles/{roleId}/deactivate` | `TenantPermission(...)` | System-defined & Tenant-defined role management |
| **Assignments** | `POST /role-assignments`, `GET /memberships/{membershipId}/role-assignments`, `POST /role-assignments/{assignmentId}/revoke` | `TenantPermission(...)` | Membership-bound scoped role assignments |
| **Delegations** | `POST /delegations`, `POST /delegations/{delegationId}/revoke` | `TenantPermission(...)` | Tenant & Academy scope delegations |
| **Authorization** | `POST /authorization/evaluate` | `ControlPlaneAuthenticated` | Evaluate Tenant/Academy permission |

### 2.3 Academy IAM (`/api/v1/academy/iam/academies/{academyId}`)

| Group | Method & Route | Access | Purpose |
|---|---|---|---|
| **Auth (Public)** | `POST /auth/login` | `AllowAnonymous` | Academy-local login (email or username; supports `X-Auth-Transport: cookie`) |
| | `POST /auth/external/state` | `AllowAnonymous` | Issue Academy-bound single-use OAuth CSRF `state` nonce |
| | `POST /auth/external/google` | `AllowAnonymous` | Login with server-verified Google OIDC ID token (JWKS) |
| | `POST /auth/external/github` | `AllowAnonymous` | Login via server-side GitHub OAuth 2.0 code + PKCE + state exchange |
| | `POST /registration/students` | `AllowAnonymous` | Anti-enumeration student self-registration |
| | `POST /auth/email/verify` | `AllowAnonymous` | Confirm email & activate pending account/membership |
| | `POST /auth/mfa/verify` | `AllowAnonymous` | Complete MFA challenge |
| | `POST /auth/refresh` | `AllowAnonymous` | Rotate Academy refresh token (body or cookie) |
| | `POST /auth/password/recovery` | `AllowAnonymous` | Anti-enumeration password recovery initiation |
| | `POST /auth/password/reset` | `AllowAnonymous` | Reset password & revoke sessions |
| **Auth (Protected)** | `POST /auth/logout` | `AcademyAuthenticated` | Revoke current or all Academy sessions (DB + Redis + clear cookie) |
| | `GET /auth/me` | `AcademyAuthenticated` | Safe profile & Academy membership status |
| | `POST /auth/external/link` | `AcademyAuthenticated` | Link server-verified Google ID token or GitHub OAuth code to account |
| | `POST /auth/password/change` | `AcademyAuthenticated` | Change password & revoke active sessions |
| | `POST /auth/mfa/enrollment`, `/confirm`, `/disable` | `AcademyAuthenticated` | TOTP MFA lifecycle |
| **Sessions** | `GET /sessions`, `POST /sessions/{sessionId}/revoke` | `AcademyAuthenticated` | List & revoke Academy sessions |
| **Accounts** | `POST /accounts`, `POST /accounts/provision`, `GET /accounts/{accountId}`, `POST /accounts/{accountId}/{activate\|suspend\|reactivate\|deactivate}` | `AcademyPermission(...)` | Academy account lifecycle & credential provisioning (`suspend`/`deactivate` revoke Redis tokens) |
| **Memberships** | `POST /memberships`, `POST /memberships/{membershipId}/{activate\|suspend\|revoke}` | `AcademyPermission(...)` | Academy membership lifecycle |
| **Roles** | `POST /roles`, `GET /roles/{roleId}`, `POST /roles/{roleId}/permissions` | `AcademyPermission(...)` | Academy role & protected-role management |
| **Assignments** | `POST /role-assignments`, `GET /memberships/{membershipId}/role-assignments`, `POST /role-assignments/{assignmentId}/revoke` | `AcademyPermission(...)` | Academy, Branch & Resource-scoped role assignments |
| **Delegations** | `POST /delegations`, `POST /delegations/{delegationId}/revoke` | `AcademyPermission(...)` | Academy & Branch-scoped delegations |
| **Authorization** | `POST /authorization/evaluate` | `AcademyAuthenticated` | Evaluate Academy/Branch/Resource permission |

---

## 3. Standardized Authentication Error Codes

| Error Code | HTTP Status | Meaning |
|---|---|---|
| `IamAuth.InvalidCredentials` | `401` | Generic sign-in failure (bad password, unknown account, or inactive domain state) |
| `IamAuth.AccountLocked` | `401` | ASP.NET Core Identity lockout threshold reached |
| `IamAuth.MfaInvalid` | `401` | Invalid TOTP or recovery code |
| `IamAuth.ChallengeExpired` | `401` | MFA challenge missing, expired, or already consumed |
| `IamAuth.RefreshTokenInvalid` | `401` | Refresh token missing, expired, or revoked |
| `IamAuth.RefreshTokenReplayDetected` | `401` | Previously rotated refresh token replayed; entire token family revoked |
| `IamAuth.SessionNotFound` | `404` | Session ID does not exist or does not belong to caller |
| `IamAuth.PasswordPolicyFailed` | `400` | Password failed ASP.NET Core Identity complexity rules |
| `IamAuth.ResetTokenInvalid` | `400` | Password reset token invalid or expired |
| `IamAuth.EmailVerificationInvalid` | `400` | Email confirmation token invalid or expired |
| `IamAuth.MfaEnrollmentInvalid` | `400` | TOTP confirmation code did not match enrolled authenticator key |
| `IamAuth.ExternalEmailUnverified` | `403` | External provider did not verify email ownership |
| `IamAuth.ExternalLoginNotLinked` | `401` | No eligible account linked to supplied external provider subject |
| `IamAuth.ExternalLoginConflict` | `409` | External provider subject is already linked to another account |
| `IamAuth.MembershipRequired` | `403` | Account lacks an active membership in the requested Tenant or Academy |
