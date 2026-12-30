# Cohesio IAM — Implemented Application Use Cases & Workflows

**Document ID:** COH-APP-IAM-WORKFLOWS  
**Version:** 1.5  
**Status:** Under Review  
**Date:** 2026-12-30  
**Module:** `Cohesio.IAM.Application` (`src/IAM/Cohesio.IAM.Application/`)  
**Related Specs:**
- [IAM Implementation Guide](../09-engineering/iam/current/iam-implementation-guide.md)
- [IAM Authentication & HTTP API Reference](../09-engineering/iam/current/iam-authentication-and-api.md)
- [IAM Implemented Database Schema](../08-data/iam-implemented-database-schema.md)
- [IAM Changelog](../09-engineering/iam/changelog.md)

---

## 1. Execution Pipeline (Applies to Every Use Case)

Every MediatR `ICommand` / `IQuery` dispatched from `Cohesio.IAM.Presentation` flows through:

1. **HTTP Middleware & Endpoint Filters (`Cohesio.BuildingBlocks.Presentation`):**
   - `CorrelationIdMiddleware` (`X-Correlation-Id`, `X-Request-Id`)
   - `GlobalExceptionHandler` (RFC 7807 `ProblemDetails`, never leaks stack traces)
   - `UseSerilogRequestLogging()` (Console + Rolling File + Seq)
   - `UseRateLimiter()` (`Cohesio.IAM.PublicAuth` / `Cohesio.IAM.PasswordRecovery` on public auth routes)
   - `UseAuthentication()` & `UseAuthorization()` (context-isolated JWT Bearer scheme with `HS256` algorithm pinning, `OnTokenValidated` Redis revocation check, `AAL2` policies, and declarative `IamPermissionPolicyProvider` + `IamPermissionAuthorizationHandler` server-side catalog permission enforcement)
   - `RequestLoggingEndpointFilter`, `TenantContextHeaderEndpointFilter` (Tenant routes), and `IdempotencyEndpointFilter` (`Idempotency-Key` header on all 15 retryable creation/provisioning routes)
2. **MediatR Behaviors (`AddBuildingBlocksApplication`):**
   - `LoggingBehavior` → `PerformanceBehavior` → `ValidationBehavior` (FluentValidation short-circuits invalid requests with `400`)
3. **Actor Guard & Domain Logic:**
   - Every protected handler verifies context via `PlatformActorGuard`, `TenantActorGuard`, or `AcademyActorGuard`.
   - Every time-sensitive transition injects `IClock` and passes `clock.UtcNow` into Domain aggregates.
   - Domain events are dispatched transactionally inside `UnitOfWork<TContext>.SaveChangesAsync`.
   - All 32 credential-bearing authentication, provisioning, and external OAuth commands override `ToString()` to emit `[REDACTED]`.

---

## 2. Platform IAM Use Cases (36 Commands & Queries + 1 Evaluator)

### 2.1 Platform Authentication, Provisioning, MFA, Password & Sessions (14)

| Use Case (`Platform/Authentication/`) | Type | Guard / Policy | Validator | Core Behavior & Side Effects |
|---|---|---|---|---|
| `SignInPlatformOperatorCommand` | Command | Public (`PublicAuth` rate limit) | Email + Password | Verifies `PlatformIdentityUser` password & lockout + `PlatformOperator.Status == Active`; returns `MfaRequired` (hashed challenge) if 2FA enabled, else issues `Platform` JWT + SHA-256 refresh session. Generic anti-enumeration error. |
| `VerifyPlatformMfaCommand` | Command | Public (`PublicAuth` rate limit) | ChallengeId + Code | Verifies hashed challenge (5 min TTL, unconsumed) + TOTP or hyphen-preserved recovery code; consumes challenge; issues `Aal2` JWT + session. |
| `RefreshPlatformSessionCommand` | Command | Public (`PublicAuth` rate limit) | RefreshToken | Looks up SHA-256 hash; detects replay of previously rotated token (revokes entire `TokenFamilyId`!); re-checks `PlatformOperator.Status == Active` & lockout; rotates refresh token. |
| `ForgotPlatformPasswordCommand` | Command | Public (`PasswordRecovery` rate limit) | Email | Revokes prior unused reset tokens; generates 48-byte `Base64Url` token; stores SHA-256 hash (15 min `IClock` TTL); dispatches out-of-band via `IAuthNotificationDispatcher`. Always succeeds (anti-enumeration). |
| `ResetPlatformPasswordCommand` | Command | Public (`PasswordRecovery` rate limit) | Token + NewPassword (≥12) | Verifies SHA-256 hash, unconsumed/unrevoked state & `IClock` expiry (no email needed); runs internal Identity password reset; marks `ConsumedAtUtc`; rotates `SecurityStamp`; revokes all active operator sessions. |
| `SignOutPlatformOperatorCommand` | Command | `PlatformActorGuard` / `PlatformAuthenticated` | — | Revokes specified `SessionId` or all active sessions for the caller. |
| `GetCurrentPlatformOperatorQuery` | Query | `PlatformActorGuard` / `PlatformAuthenticated` | — | Returns safe operator summary (`OperatorId`, `Email`, `Status`, `MfaEnabled`, informational active permission codes). |
| `ChangePlatformPasswordCommand` | Command | `PlatformActorGuard` / `PlatformAuthenticated` | Current + New (≥12, distinct) | Verifies current password via Identity; updates hash; rotates `SecurityStamp`; revokes all active sessions. |
| `BeginPlatformMfaEnrollmentCommand` | Command | `PlatformActorGuard` / `PlatformAuthenticated` | — | Generates/retrieves Base32 TOTP key and `otpauth://totp/` URI. |
| `ConfirmPlatformMfaEnrollmentCommand` | Command | `PlatformActorGuard` / `PlatformAuthenticated` | VerificationCode | Verifies live 6-digit TOTP; enables 2FA; generates 10 single-display recovery codes. |
| `DisablePlatformMfaCommand` | Command | `PlatformActorGuard` / `PlatformAuthenticated` | CurrentPassword + Code | Verifies password AND TOTP/recovery code; disables 2FA; resets authenticator key; rotates `SecurityStamp`. |
| `ListPlatformSessionsQuery` | Query | `PlatformActorGuard` / `PlatformAuthenticated` | — | Lists credential-free session metadata ordered by `IssuedAtUtc` descending. |
| `RevokePlatformSessionCommand` | Command | `PlatformActorGuard` / `PlatformAuthenticated` | — | Revokes a single session owned by the authenticated operator (`404` if not owned) and pushes `sid` revocation to Redis. |
| `ProvisionPlatformOperatorCommand` | Command | `PlatformActorGuard` / `PlatformPermission(OperatorsCreate)` | Email + DisplayName + Password (≥12) | Atomically creates `PlatformIdentityUser` (hashed password) + `PlatformOperator` domain aggregate (optionally activated immediately). Redacts password in `ToString()`. |

### 2.2 Platform Operators (7 — Vertical Slices under `Platform/Operators/`)

| Use Case | Type | Guard | Domain Transition / Behavior |
|---|---|---|---|
| `CreatePlatformOperatorCommand` | Command (`Create/`) | `PlatformActorGuard` | Validates unique `PlatformIdentityUserId`; creates `PlatformOperator` in `PendingActivation`; emits `PlatformOperatorCreated`. |
| `GetPlatformOperatorByIdQuery` | Query (`GetById/`) | `PlatformActorGuard` | Retrieves `PlatformOperatorDto` by ID (`404` if missing). |
| `ListPlatformOperatorsQuery` | Query (`List/`) | `PlatformActorGuard` | Returns `PagedResult<PlatformOperatorDto>` filtered optionally by `PlatformOperatorStatus`. |
| `ActivatePlatformOperatorCommand` | Command (`Activate/`) | `PlatformActorGuard` | `PendingActivation` → `Active`; sets `ActivatedAtUtc`; emits `PlatformOperatorActivated`. |
| `SuspendPlatformOperatorCommand` | Command (`Suspend/`) | `PlatformActorGuard` / `PlatformPermission(OperatorsSuspend)` | `Active` → `Suspended`; sets `SuspendedAtUtc`; emits `PlatformOperatorSuspended`; revokes all active actor JWTs in Redis. |
| `ReactivatePlatformOperatorCommand` | Command (`Reactivate/`) | `PlatformActorGuard` / `PlatformPermission(OperatorsReactivate)` | `Suspended` → `Active`; emits `PlatformOperatorReactivated` (blocks `Deactivated`). |
| `DeactivatePlatformOperatorCommand` | Command (`Deactivate/`) | `PlatformActorGuard` / `PlatformPermission(OperatorsDeactivate)` | Terminal transition → `Deactivated`; sets `DeactivatedAtUtc`; emits `PlatformOperatorDeactivated`; revokes all active actor JWTs in Redis. |

### 2.3 Platform Roles, Assignments, Delegations & Authorization (15 + Evaluator)

| Area | Use Cases | Core Rules Enforced |
|---|---|---|
| **Roles (`Platform/Roles/`)** | `CreatePlatformRoleCommand`, `GetPlatformRoleByIdQuery`, `ListPlatformRolesQuery`, `AddPermissionToPlatformRoleCommand`, `RemovePermissionFromPlatformRoleCommand`, `DeactivatePlatformRoleCommand`, `ReactivatePlatformRoleCommand` | Unique role code; permissions validated against active `platform.*` catalog; version incremented on mutation. |
| **Role Assignments (`Platform/RoleAssignments/`)** | `AssignPlatformRoleCommand`, `ListOperatorRoleAssignmentsQuery`, `ActivatePlatformRoleAssignmentCommand`, `SuspendPlatformRoleAssignmentCommand`, `ReactivatePlatformRoleAssignmentCommand`, `RevokePlatformRoleAssignmentCommand` | Requires eligible operator & active role; validates `PlatformAuthorizationScope` (`Platform`/`Tenant`/`Academy`/`Resource`); supports effective windows (`EffectiveFromUtc`/`EffectiveUntilUtc`) and delegation reference. |
| **Delegations (`Platform/Delegations/`)** | `CreatePlatformDelegationCommand`, `RevokePlatformDelegationCommand` | Enforces distinct delegator/delegate, valid role & scope, effective window, and explicit revocation reason. |
| **Authorization (`Platform/Authorization/`)** | `IPlatformAuthorizationService` / `PlatformAuthorizationService` | Fail-closed evaluation checking `PlatformOperator.Status == Active`, effective assignments at `clock.UtcNow`, active role & permission, and scope compatibility (`Platform` covers subordinate scopes). |

---

## 3. Tenant Administration IAM Use Cases (41 Commands & Queries + 1 Evaluator)

### 3.1 Tenant Authentication, Provisioning, Verified External Auth, MFA, Password & Sessions (19)

| Use Case (`Tenant/Authentication/`) | Type | Guard / Policy | Core Behavior & Side Effects |
|---|---|---|---|
| `SignInTenantAccountCommand` | Command | Public (`PublicAuth`) | Verifies `TenantIdentityUser` + `TenantAccount.Status == Active` + resolves active `TenantMembership` (for `RequestedTenantId` or first active membership); handles MFA or issues `Tenant` JWT bound to `ActiveTenantId`. |
| `SignInTenantWithExternalProviderCommand` | Command | Public (`PublicAuth`) | Requires `EmailVerified == true`; matches strictly by immutable Google `sub` / GitHub user ID (`identity_user_logins`); verifies active account & Tenant membership. |
| `LinkTenantExternalLoginCommand` | Command | `TenantActorGuard.RequireTenantActor` / `TenantAuthenticated` | Requires `EmailVerified == true`; prevents linking an external subject already owned by another account (`409 Conflict`). |
| `VerifyTenantMfaCommand` | Command | Public (`PublicAuth`) | Completes hashed MFA challenge with TOTP/recovery code; issues `Aal2` Tenant JWT bound to verified active Tenant. |
| `RefreshTenantSessionCommand` | Command | Public (`PublicAuth`) | Rotates refresh token with token-family replay detection AND supports switching `ActiveTenantId` only when the account holds an active `TenantMembership` in the target Tenant (`403 MembershipRequired` otherwise). |
| `ForgotTenantPasswordCommand` / `ResetTenantPasswordCommand` | Commands | Public (`PasswordRecovery`) | Hashed opaque single-use reset token (15 min `IClock` TTL); revokes prior unused tokens; resets password via Identity & revokes all active sessions. |
| `SignOutTenantAccountCommand`, `GetCurrentTenantAccountQuery`, `ChangeTenantPasswordCommand`, `BeginTenantMfaEnrollmentCommand`, `ConfirmTenantMfaEnrollmentCommand`, `DisableTenantMfaCommand`, `ListTenantSessionsQuery`, `RevokeTenantSessionCommand` | Commands & Queries | `TenantActorGuard.RequireTenantActor` / `TenantAuthenticated` | Self-service profile (with all Tenant memberships), password change, MFA lifecycle, and session management (with instant Redis token revocation). |
| `ProvisionTenantAccountCommand` | Command | `TenantActorGuard.RequireControlPlaneActor` / `TenantPermission(MembersInvite)` | Atomically creates `TenantIdentityUser`, `TenantAccount`, and optional initial `TenantMembership` (optionally active immediately). Redacts password in `ToString()`. |
| `SignInTenantWithGoogleCommand` / `SignInTenantWithGitHubCommand` | Commands | Public (`PublicAuth`) | Pass 2 server-side Google OIDC JWKS verification (`RS256`) and GitHub OAuth 2.0 Code + PKCE + Redis CSRF `state` exchange; signs in linked Tenant account. |
| `LinkTenantVerifiedExternalProviderCommand` | Command | `TenantActorGuard.RequireTenantActor` / `TenantAuthenticated` | Verifies Google ID token or GitHub OAuth code server-side and links immutable subject to the authenticated Tenant account. |

### 3.2 Tenant Accounts, Memberships, Roles, Assignments, Delegations & Authorization (22 + Evaluator)

| Area | Use Cases | Core Rules Enforced |
|---|---|---|
| **Accounts (`Tenant/Accounts/`)** | `CreateTenantAccountCommand`, `GetTenantAccountByIdQuery`, `ActivateTenantAccountCommand`, `SuspendTenantAccountCommand`, `ReactivateTenantAccountCommand`, `DeactivateTenantAccountCommand` | Control Plane guard (`Platform` or `Tenant`, rejects `Academy`); unique `TenantIdentityUserId`; normalized contact email; lifecycle invariants. |
| **Memberships (`Tenant/Memberships/`)** | `CreateTenantMembershipCommand`, `GetTenantMembershipByIdQuery`, `ActivateTenantMembershipCommand`, `SuspendTenantMembershipCommand`, `ReactivateTenantMembershipCommand`, `RevokeTenantMembershipCommand` | One `TenantAccount` may join multiple Tenants; prevents duplicate active/pending membership per `(AccountId, TenantId)`; independent lifecycle from account. |
| **Roles (`Tenant/Roles/`)** | `CreateTenantRoleCommand`, `GetTenantRoleByIdQuery`, `AddPermissionToTenantRoleCommand`, `RemovePermissionFromTenantRoleCommand`, `DeactivateTenantRoleCommand` | `SystemDefined` (`TenantId == null`) vs. `TenantDefined` (`TenantId == Guid`); enforces `tenant.*` permissions; prevents assigning a Tenant's custom role inside another Tenant. |
| **Role Assignments (`Tenant/RoleAssignments/`)** | `AssignTenantRoleCommand`, `ListTenantMembershipRoleAssignmentsQuery`, `RevokeTenantRoleAssignmentCommand` | Bound strictly to `TenantMembershipId` (not `TenantAccountId`); scopes: `Tenant`, `Academy`, `Resource`. |
| **Delegations (`Tenant/Delegations/`)** | `CreateTenantDelegationCommand`, `RevokeTenantDelegationCommand` | Scoped administrative delegation between active memberships inside the same Tenant. |
| **Authorization (`Tenant/Authorization/`)** | `ITenantAuthorizationService` / `TenantAuthorizationService` | Fail-closed evaluation requiring active `TenantAccount`, active `TenantMembership` in target `TenantId`, effective assignment, active role & permission, and compatible `Tenant`/`Academy`/`Resource` scope. |

---

## 4. Academy IAM Use Cases (39 Commands & Queries + 1 Evaluator)

### 4.1 Academy Authentication, Provisioning, Verified External Auth, Student Registration, MFA & Sessions (21)

| Use Case (`Academy/Authentication/`) | Type | Guard / Policy | Core Behavior & Side Effects |
|---|---|---|---|
| `LoginAcademyAccountCommand` | Command | Public (`PublicAuth`) | Lookup by email or username inside current Academy DB; verifies lockout + `AcademyAccount.IsEligibleForAuthentication` (`Active`, rejecting `PendingActivation`/`Locked`/`Suspended`/`Deactivated`) + `AcademyMembership.IsEligibleForAuthorization`; handles MFA or issues `Academy` JWT (`cohesio:context_id = AcademyId`). |
| `LoginAcademyWithExternalProviderCommand` | Command | Public (`PublicAuth`) | Requires `EmailVerified == true`; matches immutable Google/GitHub subject in current Academy DB; enforces account + membership eligibility. |
| `LinkAcademyExternalLoginCommand` | Command | `AcademyActorGuard` / `AcademyAuthenticated` | Links verified external subject to authenticated Academy account; rejects conflicts (`409`). |
| `RegisterAcademyStudentCommand` | Command | Public (`PasswordRecovery`) | Anti-enumeration public student self-registration; creates `AcademyIdentityUser` + `PendingActivation` `AcademyAccount` + `Pending` `AcademyMembership` (using `ActorType.System`); dispatches email verification token via `IAuthNotificationDispatcher`. Client can never pick a role. |
| `VerifyAcademyEmailCommand` | Command | Public (`PasswordRecovery`) | Confirms Identity email token; calls `AcademyAccount.ConfirmEmail`, activates pending `AcademyAccount` and pending `AcademyMembership` using `ActorType.System`. |
| `VerifyAcademyMfaCommand`, `RefreshAcademySessionCommand`, `ForgotAcademyPasswordCommand`, `ResetAcademyPasswordCommand` | Commands | Public (`PublicAuth` / `PasswordRecovery`) | MFA verification (`Aal2`), refresh rotation with replay-attack family revocation, and hashed opaque 15-min single-use password reset (scoped strictly to `AcademyId`). |
| `LogoutAcademyAccountCommand`, `GetCurrentAcademyAccountQuery`, `ChangeAcademyPasswordCommand`, `BeginAcademyMfaEnrollmentCommand`, `ConfirmAcademyMfaEnrollmentCommand`, `DisableAcademyMfaCommand`, `ListAcademySessionsQuery`, `RevokeAcademySessionCommand` | Commands & Queries | `AcademyActorGuard` / `AcademyAuthenticated` | Academy-scoped self-service profile (with membership status), password change, MFA lifecycle, and session management (with instant Redis token revocation). |
| `ProvisionAcademyAccountCommand` | Command | `AcademyActorGuard` / `AcademyPermission(AccountsUpdate)` | Atomically creates `AcademyIdentityUser`, `AcademyAccount`, and `AcademyMembership` inside the current Academy DB for staff/instructor/admin onboarding. Redacts password in `ToString()`. |
| `LoginAcademyWithGoogleCommand` / `LoginAcademyWithGitHubCommand` | Commands | Public (`PublicAuth`) | Pass 2 server-side Google OIDC JWKS verification (`RS256`) and GitHub OAuth 2.0 Code + PKCE + Academy-bound Redis CSRF `state` exchange; logs in linked Academy account. |
| `LinkAcademyVerifiedExternalProviderCommand` | Command | `AcademyActorGuard` / `AcademyAuthenticated` | Verifies Google ID token or GitHub OAuth code server-side and links immutable subject to the authenticated Academy account. |

### 4.2 Academy Accounts, Memberships, Roles, Assignments, Delegations & Authorization (18 + Evaluator)

| Area | Use Cases | Core Rules Enforced |
|---|---|---|
| **Accounts (`Academy/Accounts/`)** | `CreateAcademyAccountCommand`, `GetAcademyAccountByIdQuery`, `ActivateAcademyAccountCommand`, `SuspendAcademyAccountCommand`, `ReactivateAcademyAccountCommand`, `DeactivateAcademyAccountCommand` | Strictly `Academy` actor matching `AcademyId`; domain also supports `Lock` / `ClearLockout` (distinct from administrative `Suspended`). |
| **Memberships (`Academy/Memberships/`)** | `CreateAcademyMembershipCommand`, `ActivateAcademyMembershipCommand`, `SuspendAcademyMembershipCommand`, `RevokeAcademyMembershipCommand` | 1:1 per Academy DB (`UNIQUE(academy_account_id)`); lifecycle independent of account credentials. |
| **Roles (`Academy/Roles/`)** | `CreateAcademyRoleCommand`, `GetAcademyRoleByIdQuery`, `AddPermissionToAcademyRoleCommand` | Rejects `platform.*` & `tenant.*` permissions; supports `IsProtected` system roles. |
| **Role Assignments (`Academy/RoleAssignments/`)** | `AssignAcademyRoleCommand`, `ListAcademyMembershipRoleAssignmentsQuery`, `RevokeAcademyRoleAssignmentCommand` | Bound to `AcademyMembershipId` (ADR-0025); validates `Branch` ownership via `IAcademyBranchValidator` before granting Branch-scoped roles. |
| **Delegations (`Academy/Delegations/`)** | `CreateAcademyDelegationCommand`, `RevokeAcademyDelegationCommand` | Supports `Academy` and `Branch` scoped delegation (validates Branch ownership via `IAcademyBranchValidator`). |
| **Authorization (`Academy/Authorization/`)** | `IAcademyAuthorizationService` / `AcademyAuthorizationService` | Fail-closed evaluation enforcing active account + active membership + strict **Branch isolation** (Branch A assignment never authorizes Branch B) with optional Academy-wide inheritance. |

---

## 5. Backlog — What Needs to Be Done Next

This explicit backlog tracks completed milestones and every remaining capability so nothing is forgotten as Cohesio grows:

| Priority | Status | Area | Scope / What Remains | Why / Dependency |
|---|---|---|---|---|
| **P1** | **Done (`v1.4`)** | **Day-0 Bootstrap & Credential Provisioning** | Opt-in Development-only `DevelopmentIamSeeder`, `DevelopmentAuthNotificationDispatcher`, and `ProvisionPlatformOperator` / `ProvisionTenantAccount` / `ProvisionAcademyAccount` endpoints | Enables instant local login in Scalar and atomic credential+domain provisioning. |
| **P1** | **Done (`v1.4`)** | **Declarative Policies, Permissions & Instant Redis Token Revocation** | `IamPermissionPolicyProvider` + fail-closed `IamPermissionAuthorizationHandler`, `AAL2` policies, `RedisTokenRevocationStore` (`OnTokenValidated`), `MaxConcurrentSessions` cap, `HttpOnly; SameSite=Strict` cookie transport, and automatic Redis actor revocation on `Suspend`/`Deactivate` | Enforces exact catalog permissions at the HTTP boundary and closes the 15-minute JWT revocation window. |
| **P1** | **Done (`v1.5`)** | **Real Third-Party OAuth/OIDC Verification (Pass 2: Google + GitHub)** | Server-side Google OIDC ID-token JWKS validation (`RS256`) + GitHub OAuth 2.0 Authorization Code + PKCE + single-use Redis CSRF `state` + redirect-URI allow-list (`/auth/external/{state,google,github,link}`) | Zero-trust server-side external identity verification. |
| **P1** | **Done (`v1.5`)** | **Outbox, Inbox, HTTP Idempotency & SMTP/Mailpit Transactional Email** | BuildingBlocks `Outbox`/`Inbox`/`IdempotencyEndpointFilter` wired into all 3 IAM `DbContext`s (+ 3 PostgreSQL migrations), `OutboxAuthNotificationDispatcher` + `SmtpEmailSender` + local Mailpit container | Guaranteed at-least-once email/event delivery and retry-safe mutation APIs. |
| **P1** | **Done** | **Tenancy Module Integration** | Implemented `Cohesio.Tenancy` (`tenancy` schema) replacing `HostAcademyBranchValidator` with live `TenancyAcademyBranchValidator` and wiring `IAcademyDatabaseResolver` | Authoritative Branch ownership checks and Academy discovery. |
| **P2** | **Done** | **People, Catalog, Offerings, Billing & Learning Modules** | Implemented `Cohesio.People` (`PersonAccountAssociation`), `Cohesio.Catalog`, `Cohesio.Offerings`, `Cohesio.Billing` (`ITenantEntitlementChecker`), and lean `Cohesio.Learning` (Cohort Enrollment & Lesson Progress) + React CORS & Day-1 LMS Dev Seeder | Complete end-to-end React-ready LMS backend. |
| **P2 (Next)** | **Planned** | **Redis Read-Caching for Authorization Metadata** | Cache read-mostly active role/permission lookups via `ICacheService` using strict context-prefixed keys (`platform:`, `tenant:{tenantId}:`, `academy:{academyId}:`) with write invalidation | Reduces repeated DB queries on high-traffic authorization checks while keeping sessions/tokens in PostgreSQL. |
| **P2** | **Planned** | **Invitation Workflows** | Implement Tenant Admin invitations & Academy Staff/Instructor invitations (using BuildingBlocks `IdempotencyStore` & hashed tokens) | Documented in Tenant & Academy IAM API contracts. |
| **P3** | **Planned** | **Advanced Platform & OAuth2 Capabilities** | Platform emergency access ("break-glass"), customer-data access grants, OpenIddict OAuth2/OIDC front-channel (Authorization Code + PKCE), real SMTP/email `IAuthNotificationDispatcher`, and partial unique index on `tenant_iam.roles (code) WHERE tenant_id IS NULL` | Production readiness & enterprise governance. |
