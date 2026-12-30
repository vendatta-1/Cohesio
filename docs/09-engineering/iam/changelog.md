# Cohesio IAM Implementation Changelog

**Document ID:** COH-ENG-IAM-CHANGELOG  
**Maintained Under:** [Documentation Governance](../../00-governance/documentation-governance.md)

All notable changes to the **IAM module** (`src/IAM/Cohesio.IAM.*`) — including additions, business-rule modifications, authentication/security adjustments, schema changes, and removals — must be documented here with **what changed, why it changed, and how it was implemented**.

---

## v1.7 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Mandatory Email Confirmation & Welcome Emails + Plan User-Seat Quota Enforcement
- **Verification:** `Cohesio.IAM.*.Tests`, `Cohesio.Billing.*.Tests`, `Cohesio.Tenancy.*.Tests`, `Cohesio.Api` build, and `frontend/` Vite build — **0 errors**

### Added — Mandatory Email Confirmation & Welcome Verification Emails Across All 3 IAM Planes (`Application` + `Infrastructure` + `Presentation`)
- **What:**
  - Added `RequireEmailConfirmation = true` to `ProvisionPlatformOperatorCommand`, `ProvisionTenantAccountCommand`, and `ProvisionAcademyAccountCommand` (while `DevelopmentIamSeeder` explicitly passes `requireEmailConfirmation: false` for local Day-0 admin accounts).
  - Enforced `user.EmailConfirmed` during sign-in across Platform, Tenant, and Academy IAM (`IamAuthErrors.EmailNotVerified()`, HTTP `403`).
  - Added `VerifyPlatformEmailCommand`, `ResendPlatformEmailVerificationCommand`, `VerifyTenantEmailCommand`, `ResendTenantEmailVerificationCommand`, and `ResendAcademyEmailVerificationCommand` + handlers and rate-limited anonymous endpoints:
    - Platform: `POST /api/platform/v1/auth/email/verify`, `POST /api/platform/v1/auth/email/resend`
    - Tenant: `POST /api/v1/tenant-iam/auth/email/verify`, `POST /api/v1/tenant-iam/auth/email/resend`
    - Academy: `POST /api/v1/academy/iam/academies/{academyId}/auth/email/resend` (alongside existing `/email/verify`)
  - Updated `AuthEmailTemplateRenderer` to send a welcome + confirmation email with a direct link to `{FrontendBaseUrl}/verify-email?context=...&email=...&token=...` (routed to Mailpit at `http://localhost:8025` locally).
- **Why:** Ensure every newly created user confirms email ownership via Outbox-backed transactional email before signing in.

### Added — Commercial Plan User-Quota Enforcement (`Infrastructure`)
- **What:** Injected optional `ITenantEntitlementChecker` (and `IAcademyTenantLookup` for Academy IAM) into `TenantAuthenticationService` and `AcademyAuthenticationService` so account provisioning and student registration check `MaxUsers` before creating accounts (`IamAuthErrors.PlanLimitExceeded`).
- **Why:** Enforce commercial subscription seat limits cleanly across module boundaries without coupling IAM to Billing tables.

### Fixed — Frontend 1-Based Domain Enum Status Mapping (`frontend/`)
- **What:** Replaced the single 0-based `STATUS_LABELS` map with typed 1-based maps (`ACCOUNT_STATUS_LABELS`, `ACADEMY_ACCOUNT_STATUS_LABELS`, `MEMBERSHIP_STATUS_LABELS`, `ASSIGNMENT_STATUS_LABELS`, `ROLE_STATUS_LABELS`) and `resolveStatusLabel(...)`.
- **Why:** Eliminate false "Suspended" badges on newly created `Active` (`2`) accounts and align role/membership/assignment lifecycle actions with exact C# enum values.

---

## v1.6 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Production React IAM Governance Console & Read-List Endpoint Completion
- **Verification:** `Cohesio.IAM.*.Tests` — **40 passed, 0 failed** · `Cohesio.slnx` full build — **0 errors** · `frontend` Vite production build — **0 errors** · **0 multi-type `.cs` files**

### Added — Complete IAM Directory & Permission Catalog Read-List Endpoints (`Application` + `Infrastructure` + `Presentation`)
- **What:** Added 9 single-type CQRS read-list queries/handlers/DTOs + `RemovePermissionFromAcademyRoleCommand` and exposed 10 thin `[FromServices] ISender` Minimal API endpoints across Platform, Tenant, and Academy IAM:
  - Platform: `GET /api/platform/v1/permissions`
  - Tenant: `GET /api/v1/tenant-iam/accounts`, `GET /api/v1/tenant-iam/memberships`, `GET /api/v1/tenant-iam/roles`, `GET /api/v1/tenant-iam/permissions`
  - Academy: `GET /api/v1/academy/iam/academies/{academyId}/accounts`, `GET .../memberships`, `GET .../roles`, `GET .../permissions`, `DELETE .../roles/{roleId}/permissions/{permissionId}`
- **Why:** Eliminate manual GUID entry in administrative UIs and achieve full feature parity across all three identity planes (including revoking permissions from Academy roles).
- **How:** Added C# default-implemented `List*Async` methods on 9 IAM repository interfaces (preserving compatibility with existing test fakes) and implemented real EF Core queries in all 9 repositories.

### Added — Production IAM Governance Console (`frontend/`)
- **What:** Built a standalone, component-based IAM-only React 19 + Vite + Redux Toolkit + Axios + Bootstrap 5 + Bootstrap Icons + React Router v7 application under `frontend/` covering all three IAM planes (`Platform IAM`, `Tenant IAM`, `Academy IAM`):
  - Split-screen Auth Portal (`Sign In`, `TOTP MFA` challenge, `Forgot/Reset Password`, `Academy Student Registration & Email Verification`, live `/health` indicator).
  - Security Overview Dashboard with live KPIs and decoded read-only JWT Claims Inspector.
  - Identities & Memberships directory with live search/status filters, `ProvisionUserModal` (context-aware password strength meter), and `UserDetailDrawer` (account lifecycle, membership lifecycle/creation, live role assignments + inline assign/revoke with confirmation modals).
  - Master-detail Roles & Interactive Permission Matrix Studio (`CreateRoleModal`, role lifecycle toggle, live grouped Bootstrap switches mutating database permissions).
  - Scoped Access Control & Time-Bounded Delegations wizard (dropdown-driven role assignments with optional expiration & branch/academy/tenant scopes, plus delegation creation/revocation).
  - Live fail-closed Authorization Policy Simulator (`POST .../authorization/evaluate`) with server verdict and evaluation trace.
  - Account Security center (TOTP MFA Enrollment/Confirm/Recovery Codes/Disable wizard, Change Password with strength validation, and Active Sessions manager with User-Agent parsing, instant Redis revocation, and Sign Out All Devices).
- **Why:** Provide a real, production-grade administrative interface for governing Cohesio's three isolated IAM planes without exposing tokens to `localStorage` (in-memory Bearer JWT + `HttpOnly; SameSite=Strict` refresh cookie + single-flight silent 401 refresh + `Idempotency-Key` headers).

---

## v1.5.1 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Presentation Test Strict DI Validation Audit
- **Verification:** `Cohesio.IAM.Presentation.Tests` — **3 passed, 0 failed** under `ValidateScopes = true` & `ValidateOnBuild = true`

### Fixed — Explicit `[FromServices]` on IAM Authorization Endpoints (`Presentation` + `Presentation.Tests`)
- **What:** Added explicit `[FromServices]` attributes to `authorizationService` parameters in `PlatformAuthorizationEndpoints`, `TenantAuthorizationEndpoints`, and `AcademyAuthorizationEndpoints`, and refactored `IamPresentationTests` to register a dedicated `NoOpSender : ISender` stub under `ValidateScopes = true` & `ValidateOnBuild = true` instead of calling `AddIamApplication()`.
- **Why:** Eliminate hidden coupling between Presentation route tests and Application handler / Infrastructure registrations, and prevent Minimal API parameter inference failures when endpoints are mapped without Application DI registration.

---

## v1.5 — 2026-12-30

- **Status:** Under Review
- **Snapshot:** [versions/v1.5.md](versions/v1.5.md)
- **Related ADRs & Standards:** ADR-0024, [Outbox & Inbox Standard](../../03-architecture/outbox-and-inbox-implementation-standard.md), [BuildingBlocks Changelog v1.4](../building-blocks/changelog.md)
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **175 passed, 0 failed, 0 skipped** · 3 real PostgreSQL migrations generated

### Added — Per-Context Outbox, Inbox & HTTP Idempotency (`Infrastructure` + `Presentation`)
- **What:** Added `outbox_messages`, `inbox_messages`, and `idempotency_records` tables to `PlatformIamDbContext`, `TenantIamDbContext`, and `AcademyIamDbContext` with three PostgreSQL EF Core migrations (`AddPlatformOutboxInboxAndIdempotency`, `AddTenantOutboxInboxAndIdempotency`, `AddAcademyOutboxInboxAndIdempotency`), registered background Outbox workers and keyed idempotency stores per context, and attached `.WithIdempotency(...)` (`Idempotency-Key` header) to all 15 retryable IAM creation/provisioning endpoints.
- **Why:** Guarantee atomic at-least-once outbound messaging/email delivery, consumer deduplication, and retry-safe mutation endpoints without duplicate writes.

### Added — Outbox-Backed Transactional Email Delivery & Local Mailpit Capture (`Infrastructure` + `API` + `Docker`)
- **What:** Added `AuthEmailOptions`, `AuthNotificationEmailOutboxPayload` (`iam.auth.notification.v1`), `AuthEmailTemplateRenderer`, `OutboxAuthNotificationDispatcher`, `AuthNotificationOutboxProcessor`, and a local `axllent/mailpit:latest` container (`127.0.0.1:1025` SMTP, `http://localhost:8025` Web UI) in `docker-compose.yml`.
- **Why:** Deliver real HTML + plain-text emails for email verification, password reset, and replay-attack security alerts with Outbox retry/dead-letter resilience and instant local Mailpit inspection.

### Security & Added — Pass 2 Server-Side Google OIDC JWKS & GitHub OAuth 2.0 Code + PKCE Verification
- **What:** Added `IExternalIdentityVerifier`, `ExternalIdentityVerifier`, `ExternalAuthOptions` (`GoogleExternalAuthOptions`, `GitHubExternalAuthOptions`), 6 verified external commands/validators/handlers with redacted `ToString()`, and exposed `/auth/external/{state,google,github,link}` on Tenant and Academy IAM.
- **Why:** Enable production-safe Google and GitHub login/linking by cryptographically verifying Google `RS256` ID tokens via live JWKS discovery and exchanging GitHub authorization codes (+ PKCE + single-use Redis CSRF `state` + redirect-URI allow-list) strictly server-side.

---

## v1.4 — 2026-12-30

- **Status:** Under Review
- **Snapshot:** [versions/v1.4.md](versions/v1.4.md)
- **Related ADRs:** ADR-0024, ADR-0025
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **169 passed, 0 failed, 0 skipped** · `dotnet build src/API/Cohesio.Api/Cohesio.Api.csproj --no-restore` — **0 errors** · **0 multi-type `.cs` files**

### Security — Instant Redis Access-Token Revocation, JWT Algorithm Pinning & Refresh-Token Hardening
- **What:** Added distributed instant access-token revocation via `ITokenRevocationStore` (`RedisTokenRevocationStore` + `JwtBearerEvents.OnTokenValidated`), strict JWT algorithm pinning (`HS256` only, `RequireSignedTokens`, `RequireExpirationTime`), per-actor `MaxConcurrentSessions` eviction (default `5`), replay-attack `SecurityAlert` notifications + Redis family revocation, and opt-in XSS-safe `HttpOnly; SameSite=Strict` refresh-token cookie transport (`X-Auth-Transport: cookie`).
- **Why:** Eliminate the 15-minute revocation gap for stateless JWTs after sign-out, password reset/change, suspension, or token theft; prevent algorithm confusion attacks; cap session sprawl; and protect browser refresh tokens from XSS exfiltration.
- **How:**
  - Created `ITokenRevocationStore`, `RedisTokenRevocationStore`, `NullTokenRevocationStore`, and `RefreshTokenCookieHelper`.
  - Updated `JwtTokenService`, `IamContextJwtOptions`, `AddIamAuthentication(...)`, all three `*AuthenticationService` classes, all three `*AuthEndpoints` classes, and all 6 `Suspend` / `Deactivate` command handlers.

### Security — Closed Unsafe Public Raw External-Claims Endpoints
- **What:** Removed `/auth/external/sign-in`, `/auth/external/login`, and `/auth/external/link` from `TenantAuthEndpoints` and `AcademyAuthEndpoints` pending Pass 2 server-side Google OIDC JWKS verification and GitHub OAuth Authorization Code + PKCE exchange.
- **Why:** Never trust client-supplied raw external provider claims over a public HTTP endpoint.

### Added — Declarative Policies, Server-Side Catalog Permission Enforcement & `AAL2` Policies
- **What:** Added `AAL2` (`amr == "mfa"`) authorization policies and dynamic server-side permission policies (`IamPermission:Platform:*`, `IamPermission:Tenant:*`, `IamPermission:Academy:*`) enforced via `IamPermissionPolicyProvider` + fail-closed `IamPermissionAuthorizationHandler`, wired onto every Platform, Tenant, and Academy management endpoint.
- **Why:** Enforce exact least-privilege catalog permissions directly at the HTTP boundary while still evaluating live Domain role/membership/delegation state server-side instead of trusting static JWT role claims.
- **How:** Added `IamPermissionRequirement`, `IamPermissionPolicyProvider`, `IamPermissionAuthorizationHandler`, `IamPermissionEndpointExtensions`, and applied `.RequirePlatformPermission(...)`, `.RequireTenantPermission(...)`, and `.RequireAcademyPermission(...)` across all 12 management endpoint modules.

### Added — Day-0 Development Bootstrap Seeder & Credential-Aware Provisioning Endpoints
- **What:** Added `ProvisionPlatformOperatorCommand`, `ProvisionTenantAccountCommand`, `ProvisionAcademyAccountCommand` (`POST .../provision` routes), plus opt-in Development-only `DevelopmentIamSeeder` and `DevelopmentAuthNotificationDispatcher` in `Cohesio.Api`.
- **Why:** Enable frictionless Day-0 local testing in Scalar (seeding all three permission catalogs, system admin roles, and starter Platform/Tenant/Academy accounts, plus printing verification/reset tokens to Console/Seq in Development only) and allow authenticated admins to provision real credentialed users via API.
- **How:** Added `DevelopmentSeedOptions`, `DevelopmentIamSeeder`, `DevelopmentAuthNotificationDispatcher` under `src/API/Cohesio.Api/Development/`, wired strictly behind `Environment.IsDevelopment()` in `Program.cs`, and added `Provision*` commands/validators/handlers/endpoints.

---

## v1.3 — 2026-12-30

- **Status:** Under Review
- **Snapshot:** [versions/v1.3.md](versions/v1.3.md)
- **Related Docs:** [Implemented DB Schema & ER Diagrams](../../08-data/iam-implemented-database-schema.md), [Implemented Application Use Cases & Backlog](../../04-application/iam-application-workflows.md), [BuildingBlocks Changelog](../building-blocks/changelog.md), [Local Development Guide](../../12-operations/local-development-guide.md)
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **161 passed, 0 failed** · All Docker images (`postgres:18-alpine`, `redis:7.4-alpine`, `datalust/seq:2024.3`, `cohesio-api`) verified working

### Added — Structured Logging (Serilog Console + Rolling File + Seq) & Docker Hardening
- **What:** Added Serilog (`Serilog.AspNetCore` `10.0.0`, `Serilog.Sinks.File` `7.0.0`, `Serilog.Sinks.Seq` `9.2.0`), added optional `datalust/seq:2024.3` container and `cohesio_api_logs` volume in `docker-compose.yml`, fixed PostgreSQL 18 volume mount path (`/var/lib/postgresql`), and added `.dockerignore` excluding host `bin/`/`obj/` and stray backslash directories (`**/bin?Debug/`).
- **Why:** Provide structured local observability with `CorrelationId`/`RequestId` enrichment without blocking API startup when Seq is offline, and guarantee reproducible clean container builds on Linux with PostgreSQL 18+.
- **How:** Configured named `WriteTo` sinks (`Console`, `File`, `Seq`) in `appsettings.json`/`appsettings.Development.json`, wired `UseSerilog` + `UseSerilogRequestLogging` in `Cohesio.Api/Program.cs`, and created `/app/logs` for `$APP_UID` in `Cohesio.Api/Dockerfile`.

### Changed — Adopted BuildingBlocks `v1.3` (`AddBuildingBlocksApplication` & Public Auditing Fix)
- **What:** Switched `Cohesio.Api/Program.cs` to `AddBuildingBlocksApplication(...)`, aligned `Cohesio:Performance` keys in `appsettings.json`, and gained `AuditingSaveChangesInterceptor` support for Domain-populated `System` audit metadata on unauthenticated public endpoints (such as Academy student self-registration and email verification).
- **Why:** Centralize shared validator/behavior DI registration and prevent runtime auditing exceptions during public registration flows.
- **How:** Updated `Cohesio.Api/Program.cs`, `appsettings.json`, and `Cohesio.BuildingBlocks.*` (see [BuildingBlocks Changelog v1.3](../building-blocks/changelog.md)).

### Added — Complete Implemented Database Schema & Application Use-Case Documentation
- **What:** Published [iam-implemented-database-schema.md](../../08-data/iam-implemented-database-schema.md) (exact 41 PostgreSQL tables, Mermaid ER diagrams, physical FKs vs. DDD Aggregate-by-ID relations, and all indexes from the 3 generated migrations) and [iam-application-workflows.md](../../04-application/iam-application-workflows.md) (all 107 implemented Commands & Queries, 3 Authorization Evaluators, and prioritized P1–P3 backlog).
- **Why:** Maintain a single code-verified source of truth for what has been built, how every database relationship and use case works, and what remains to build next.

---

## v1.2 — 2026-12-29

- **Status:** Under Review
- **Snapshot:** [versions/v1.2.md](versions/v1.2.md)
- **Related Docs:** [Local Development Guide](../../12-operations/local-development-guide.md), [BuildingBlocks Changelog](../building-blocks/changelog.md)

### Added — `Cohesio.Api` Host, Scalar UI, Real PostgreSQL Migrations & Docker Compose
- **What:** Created the `Cohesio.Api` composition root under `/src/API/Cohesio.Api`, wired Scalar (`Scalar.AspNetCore` `3.6.0` + `Microsoft.AspNetCore.OpenApi` `10.0.16`), added live PostgreSQL + Redis health checks, attached BuildingBlocks endpoint filters to IAM route groups, added Docker Compose (`postgres:18-alpine` + `redis:7.4-alpine`), and generated initial PostgreSQL EF Core migrations for all three IAM `DbContext`s.
- **Why:** Transition Cohesio from unit/in-memory testing to a runnable real application backed by isolated Control Plane and Academy PostgreSQL databases and distributed Redis caching.
- **How:**
  - Created `src/API/Cohesio.Api/` (`Program.cs`, `Dockerfile`, `BearerSecuritySchemeTransformer`, `ConfigurationAcademyConnectionStringProvider`, `HostAcademyBranchValidator`, `PostgreSqlHealthCheck`, `RedisHealthCheck`, `appsettings*.json`).
  - Added `RequestLoggingEndpointFilter` to Platform, Tenant, and Academy endpoint groups and `TenantContextHeaderEndpointFilter` to Tenant IAM in `IamEndpointRouteBuilderExtensions`.
  - Added `docker-compose.yml`, `.env.example`, and `docker/postgres/init-databases.sql` initializing both `cohesio_control_plane` and `cohesio_academy_dev`.
  - Generated real initial migrations under `Platform/Persistence/Migrations/`, `Tenant/Persistence/Migrations/`, and `Academy/Persistence/Migrations/`.

---

## v1.1 — 2026-12-29

- **Status:** Under Review
- **Snapshot:** [versions/v1.1.md](versions/v1.1.md)
- **Related ADRs:** ADR-0024
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **153 passed, 0 failed, 0 skipped**

### Security — Hashed Opaque Single-Use Password Reset Tokens (`Application` + `Infrastructure`)
- **What:** Replaced raw ASP.NET Core Identity password-reset token submission (`{ Email, Token, NewPassword }`) with DB-backed, SHA-256-hashed, short-lived opaque reset tokens (`{ Token, NewPassword }`) across Platform, Tenant, and Academy IAM.
- **Why:** Eliminate URL-unsafe token characters (`+`, `/`, `=`), remove the need for clients to re-submit email addresses during password reset, enforce `IClock`-controlled 15-minute expiration, ensure requesting a new reset immediately invalidates any prior unused reset token, and guarantee strict single-use consumption tracking (`ConsumedAtUtc`).
- **How:**
  - Added `PlatformPasswordResetToken`, `TenantPasswordResetToken`, and `AcademyPasswordResetToken` entities and EF Core configurations mapped to `password_reset_tokens` inside each context's isolated schema (`platform_iam`, `tenant_iam`, `academy_iam`).
  - Added `PasswordResetTokenLifetimeMinutes` (default `15`) to `IamContextJwtOptions`.
  - Updated `ForgotPasswordAsync` to revoke prior unused tokens, generate a 48-byte cryptographic `Base64Url` token, store only its SHA-256 hash, and dispatch the raw token out-of-band via `IAuthNotificationDispatcher`.
  - Updated `ResetPasswordAsync` (and `ResetPlatformPasswordCommand`, `ResetTenantPasswordCommand`, `ResetAcademyPasswordCommand` + validators/handlers) to accept `{ Token, NewPassword }`, verify hash + non-consumed + non-revoked + `IClock` expiration, execute internal server-side ASP.NET Core Identity password reset, mark `ConsumedAtUtc`, rotate `SecurityStamp`, and revoke all active sessions.

### Security — Log Redaction on All Sensitive Auth Commands (`Application`)
- **What:** Overrode `ToString()` on all 23 credential-bearing authentication commands across Platform, Tenant, and Academy IAM so passwords, reset tokens, refresh tokens, MFA challenge IDs, and verification codes always format as `[REDACTED]`.
- **Why:** Prevent accidental plaintext secret leakage via C# `record` auto-generated `ToString()` output in structured logs, pipeline behaviors, or exception diagnostics.
- **How:** Implemented explicit redacted `ToString()` overrides across all sign-in, registration, email verification, password reset/change, refresh, and MFA commands, verified by `AuthCommandRedactionTests`.

### Security — Tightened Identity Token Lifespan & Public Endpoint Rate Limiting (`Application` + `Infrastructure` + `Presentation`)
- **What:** Configured `DataProtectionTokenProviderOptions.TokenLifespan = TimeSpan.FromMinutes(30)` and attached ASP.NET Core rate-limiting policies (`IamRateLimitPolicies.PublicAuth`, `IamRateLimitPolicies.PasswordRecovery`) to all public IAM authentication, recovery, and registration endpoints.
- **Why:** Reduce ASP.NET Core Identity's default 24-hour token lifespan and protect public auth/recovery routes from credential stuffing, brute force, and email-flooding attacks (`429 Too Many Requests`).
- **How:**
  - Created `IamRateLimitPolicies` in `Cohesio.IAM.Application/Authentication/`.
  - Registered fixed-window per-IP rate limiters (`PublicAuth`: 20 req / 1 min; `PasswordRecovery`: 5 req / 5 min) and `DataProtectionTokenProviderOptions` in `AddIamAuthentication(...)`.
  - Applied `.RequireRateLimiting(...)` on all public routes in `PlatformAuthEndpoints`, `TenantAuthEndpoints`, and `AcademyAuthEndpoints`, verified in `IamPresentationTests`.

---

## v1.0 — 2026-12-29

- **Status:** Under Review
- **Snapshot:** [versions/v1.0.md](versions/v1.0.md)
- **Related ADRs:** ADR-0023, ADR-0024, ADR-0025
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **159 passed, 0 failed, 0 skipped**

### Added — Three-Context IAM Domain (`Cohesio.IAM.Domain`)
- **What:** Implemented full independent domain models for **Platform IAM**, **Tenant IAM**, and **Academy IAM** (including **Branch** scope).
- **Why:** Establish strict logical and operational isolation across the three Cohesio identity contexts (ADR-0017, ADR-0019, ADR-0021, ADR-0023) without generic cross-context account/role entities.
- **How:**
  - **Platform (`Platform/`):** `PlatformOperator`, `PlatformPermission` (`platform.*` catalog), `PlatformRole`, `PlatformAuthorizationScope` (`Platform`, `Tenant`, `Academy`, `Resource`), `PlatformRoleAssignment`, `PlatformAuthorizationDelegation`, and lifecycle domain events.
  - **Tenant (`Tenant/`):** `TenantAccount`, `TenantMembership` (1-to-many across Tenants), `TenantPermission` (`tenant.*` catalog), `TenantRole` (`SystemDefined` vs `TenantDefined`), `TenantAuthorizationScope` (`Tenant`, `Academy`, `Resource`), `TenantRoleAssignment` (bound to `TenantMembershipId`), `TenantAuthorizationDelegation`, and domain events.
  - **Academy (`Academy/`):** `AcademyAccount` (separating authentication `Locked` from administrative `Suspended`), `AcademyMembership` (1-to-1 per Academy DB), `AcademyPermission` (rejecting `platform.*` / `tenant.*`), `AcademyRole` (`IsProtected`), `AcademyAuthorizationScope` (`Academy`, `Branch`, `Resource`), `AcademyRoleAssignment` (bound to `AcademyMembershipId` per ADR-0025), `AcademyAuthorizationDelegation`, and domain events.

### Added — Application Use Cases, Guards & Fail-Closed Authorization (`Cohesio.IAM.Application`)
- **What:** Implemented CQRS commands, queries, DTOs, FluentValidation validators, actor guards, and fail-closed authorization evaluators for Platform, Tenant, and Academy IAM.
- **Why:** Enforce context isolation, server-side delegation checks, Branch ownership validation, and deterministic UTC timestamps via `IClock`.
- **How:**
  - Injected `IClock` into handlers and passed `clock.UtcNow` explicitly into Domain methods to keep Domain pure and timezone/culture-independent.
  - Built `PlatformActorGuard`, `TenantActorGuard` (`RequireControlPlaneActor` and `RequireTenantActor`), and `AcademyActorGuard`.
  - Built `PlatformAuthorizationService`, `TenantAuthorizationService`, and `AcademyAuthorizationService` (with Branch isolation, optional Academy-wide inheritance, and `IAcademyBranchValidator` port for Tenancy Branch verification).
  - Registered all MediatR handlers, validators, and authorization evaluators in `AddIamApplication()`.

### Added — Isolated Persistence & ASP.NET Core Identity Stores (`Cohesio.IAM.Infrastructure`)
- **What:** Implemented three isolated EF Core `DbContext`s, repositories, units of work, and three isolated ASP.NET Core Identity user stores with session and MFA challenge tables.
- **Why:** Enforce Control Plane (`platform_iam`, `tenant_iam`) vs. per-Academy Data Plane (`academy_iam`) storage isolation (ADR-0013, ADR-0021, ADR-0024) while letting ASP.NET Core Identity own password hashing, lockout, security stamps, and TOTP verification.
- **How:**
  - Inherited `PlatformIamDbContext`, `TenantIamDbContext`, and `AcademyIamDbContext` from `IdentityUserContext<TUser, Guid>` (explicitly excluding `AspNetRoles` so Cohesio Domain owns RBAC).
  - Mapped `identity_users`, `identity_user_claims`, `identity_user_logins`, `identity_user_tokens`, `auth_sessions`, and `mfa_challenges` inside each context's own PostgreSQL schema.
  - Wired `AcademyIamDbContext` through request-scoped `IAcademyConnectionStringProvider`.
  - Added `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (`10.0.16`) and `Microsoft.AspNetCore.Authentication.JwtBearer` (`10.0.16`).

### Added — Full Authentication, MFA, Refresh Rotation & External Login (`Application` + `Infrastructure`)
- **What:** Implemented end-to-end login, MFA (TOTP + single-use recovery codes), rotatable refresh tokens with replay detection, password forgot/reset/change, session listing/revocation, Academy student self-registration & email verification, and Google/GitHub external login support.
- **Why:** Deliver complete authentication aligned with Cohesio's API Authentication and External Authentication Provider standards (ADR-0024).
- **How:**
  - Built `JwtTokenService` issuing short-lived access tokens per context (`Cohesio.Platform.Bearer`, `Cohesio.Tenant.Bearer`, `Cohesio.Academy.Bearer`) carrying minimal `ActorClaimTypes` claims.
  - Stored SHA-256 hashes of refresh tokens and MFA challenge IDs; replaying a previously rotated refresh token revokes the entire `TokenFamilyId`.
  - Enforced two-layer login checks (ASP.NET Core Identity credentials/lockout + Domain `Active` account/membership status) with generic anti-enumeration errors.
  - Preserved hyphen formatting on recovery codes while normalizing TOTP codes across all three authentication services.
  - Added `IAuthNotificationDispatcher` port (defaulting to `LoggingAuthNotificationDispatcher`) so raw reset/verification tokens are never exposed in public HTTP responses.

### Added — Minimal API Presentation & Route Protection (`Cohesio.IAM.Presentation`)
- **What:** Exposed all management and authentication HTTP endpoints under `/api/platform/v1`, `/api/v1/tenant-iam`, and `/api/v1/academy/iam` via `MapIamEndpoints()`.
- **Why:** Provide module-owned Minimal API composition (ADR-0001) with strict per-context authentication policies applied at the HTTP boundary.
- **How:**
  - Marked public auth routes (sign-in, MFA verify, refresh, password recovery/reset, Academy student registration, email verify) `.AllowAnonymous()`.
  - Protected management and self-service routes using `PlatformAuthenticated`, `TenantAuthenticated`, `ControlPlaneAuthenticated`, and `AcademyAuthenticated`.

### Enforced — Engineering Conventions & Automated Tests
- **What:** Verified strict one-type-per-file rule across `src/IAM/` (0 multi-type files), explicit `using` imports, descriptive XML doc comments, and 159 automated tests.
- **How:** Added `IamJwtIsolationTests`, `PlatformAuthenticationServiceTests`, `TenantAuthenticationServiceTests`, `AcademyAuthenticationServiceTests`, expanded `IamPresentationTests`, and verified `Cohesio.IAM.Architecture.Tests` isolation rules.

---

## Change Entry Template (For Future Versions)

```markdown
## vX.Y.Z — YYYY-MM-DD

- **Status:** Draft | Under Review | Approved
- **Snapshot:** [versions/vX.Y.md](versions/vX.Y.md) *(for minor/major releases)*
- **Related ADRs:** ADR-XXXX
- **Verification:** `dotnet test Cohesio.slnx` — N passed, 0 failed

### Added | Changed | Fixed | Removed | Security — Short Title
- **What:** Concise summary of the change.
- **Why:** Business rule, security requirement, defect, or ADR driving the change.
- **How:** Specific layers, aggregates, endpoints, tables, or policies updated.
```
