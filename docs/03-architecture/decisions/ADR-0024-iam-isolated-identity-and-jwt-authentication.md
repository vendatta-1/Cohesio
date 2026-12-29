# ADR-0024: Isolated ASP.NET Core Identity Stores and Context-Bound JWT Authentication

- **Status:** Proposed
- **Date:** 2026-12-29
- **Related ADRs:** ADR-0003, ADR-0013, ADR-0017, ADR-0019, ADR-0021, ADR-0023
- **Related Standards:** [API Authentication Security Standard](../../06-security/technical-baseline/api-authentication-security-standard.md), [External Authentication Provider Standard](../../06-security/technical-baseline/external-authentication-provider-standard.md)

## 1. Context

Cohesio enforces strict isolation across three identity contexts (Platform IAM, Tenant Administration IAM, and Academy IAM) as established in ADR-0003, ADR-0017, ADR-0019, ADR-0021, and ADR-0023.

When implementing the IAM module's authentication layer (`v1.0`), the system required:

- Authoritative password hashing, lockout, email verification, password reset tokens, TOTP MFA, recovery codes, security stamps, and external provider logins (Google / GitHub) owned by ASP.NET Core Identity.
- Complete database and schema separation across Platform (`platform_iam`), Tenant (`tenant_iam`), and per-Academy Data Plane databases (`academy_iam`).
- Context-isolated HTTP token authentication that guarantees a token issued in one identity context can never authenticate requests in another context.
- Minimal claims compatible with `BuildingBlocks` `CurrentActor` and `ActorClaimTypes`, without embedding mutable permission lists in JWTs.

## 2. Problem

1. Using a single ASP.NET Core Identity `IdentityDbContext` or shared user table would violate Control Plane vs. Academy Data Plane isolation and risk cross-context credential leakage.
2. Using `IdentityDbContext<TUser, IdentityRole<Guid>, Guid>` would create `AspNetRoles` and `AspNetUserRoles` tables that conflict with Cohesio's domain-owned scoped RBAC roles and delegations.
3. Implementing a full OpenIddict OAuth2/OIDC authorization server in the initial IAM module pass would couple the core IAM module directly to host-level OAuth2/OIDC client/consent storage before the API Host and frontend clients are assembled.

## 3. Decision

### 3.1 Three Isolated `IdentityUserContext<TUser, Guid>` Stores
Each identity context owns a distinct ASP.NET Core Identity user CLR type and inherits `IdentityUserContext<TUser, Guid>` (which provides `Users`, `UserClaims`, `UserLogins`, and `UserTokens` **without** `AspNetRoles` or `AspNetUserRoles`):

- `PlatformIamDbContext : IdentityUserContext<PlatformIdentityUser, Guid>` (`platform_iam` schema)
- `TenantIamDbContext : IdentityUserContext<TenantIdentityUser, Guid>` (`tenant_iam` schema)
- `AcademyIamDbContext : IdentityUserContext<AcademyIdentityUser, Guid>` (`academy_iam` schema in each Academy's isolated database)

Because each context registers `AddIdentityCore<TUser>()` with a distinct CLR user type, ASP.NET Core DI keeps `UserManager<TUser>`, `IUserStore<TUser>`, password policies, lockout settings, and token providers completely independent across contexts.

### 3.2 Three Context-Isolated JWT Bearer Schemes & Authorization Policies
Each context uses its own JWT `Issuer`, `Audience`, `SigningKey`, and ASP.NET Core authentication scheme:

- `Cohesio.Platform.Bearer` → Policy `Cohesio.IAM.PlatformAuthenticated`
- `Cohesio.Tenant.Bearer` → Policies `Cohesio.IAM.TenantAuthenticated` (self-service) and `Cohesio.IAM.ControlPlaneAuthenticated` (management routes allowing Platform or Tenant actors while rejecting Academy tokens)
- `Cohesio.Academy.Bearer` → Policy `Cohesio.IAM.AcademyAuthenticated`

Access tokens are short-lived (default 15 minutes) and carry only minimal identity/context claims (`sub`, `jti`, `iat`, `sid`, `amr`, `cohesio:actor_id`, `cohesio:actor_type`, `cohesio:identity_context`, `cohesio:context_id`).

### 3.3 Rotatable Refresh Tokens, Replay Detection & Hashed Opaque Reset Tokens
Each context persists its own `auth_sessions`, `mfa_challenges`, and `password_reset_tokens` tables storing only **SHA-256 hashes** of opaque `Base64Url` tokens. Rotating a refresh token revokes the prior session and records `ReplacedBySessionId`. Replaying an already-rotated token immediately revokes all active sessions sharing the same `TokenFamilyId` and returns `IamAuth.RefreshTokenReplayDetected`. Requesting a new password reset immediately revokes any prior unused reset tokens and enforces a short `IClock`-driven TTL (default 15 minutes) with single-use consumption (`ConsumedAtUtc`). Public auth and recovery endpoints enforce ASP.NET Core rate-limiting policies (`IamRateLimitPolicies`), and all credential-bearing commands redact sensitive fields in `ToString()`.

### 3.4 Two-Layer Sign-In & Out-of-Band Token Dispatch
Authentication verifies both ASP.NET Core Identity credentials/lockout/MFA and the owning Domain aggregate lifecycle (`PlatformOperator`, `TenantAccount` + active `TenantMembership`, or `AcademyAccount` + active `AcademyMembership`), emitting generic anti-enumeration errors on public failure paths. Password-reset and email-verification tokens are dispatched out-of-band via `IAuthNotificationDispatcher`.

## 4. Alternatives Considered

1. **Single shared ASP.NET Core Identity database for all contexts:** Rejected — violates ADR-0003, ADR-0013, and ADR-0021.
2. **Full OpenIddict server inside `Cohesio.IAM.Infrastructure` in v1.0:** Deferred — OpenIddict remains compatible as a future OAuth2/OIDC front-channel (Authorization Code + PKCE) layer in the API Host without changing IAM Domain, Application use cases, or the three isolated `IdentityUserContext` stores.
3. **Stateless JWTs without server-side session tracking:** Rejected — cannot support immediate session revocation, logout-all, or refresh-token replay detection required by Cohesio's security baseline.

## 5. Consequences

### Positive
- Complete cryptographic, DI, and database isolation between Platform, Tenant, and Academy authentication.
- Zero `AspNetRoles` table pollution alongside Cohesio's scoped RBAC tables.
- Immediate support for login, TOTP MFA + recovery codes, refresh rotation with replay detection, password recovery/change, Google/GitHub immutable subject matching, and Academy student self-registration.
- Seamlessly resolves `CurrentActor` in `Cohesio.BuildingBlocks.Infrastructure`.

### Trade-offs
- Browser SPAs that later require full OAuth2/OIDC Authorization Code + PKCE or BFF cookie sessions will layer OpenIddict or a BFF gateway on top of these isolated Identity stores and Application authentication services.
- Symmetric HMAC-SHA256 signing keys require careful secret rotation per context; migrating to asymmetric RSA/ECDSA keys (`JWKS`) is isolated to `JwtTokenService` and `AddIamAuthentication`.
