# Cohesio IAM Implementation Guide

**Document ID:** COH-ENG-IAM-GUIDE  
**Version:** 1.5  
**Status:** Under Review  
**Date:** 2026-12-30  
**Module:** IAM (`src/IAM/Cohesio.IAM.*`)  
**Related ADRs:** ADR-0001, ADR-0003, ADR-0017, ADR-0019, ADR-0020, ADR-0021, ADR-0022, ADR-0023, ADR-0024, ADR-0025

---

## 1. Overview & Architectural Position

The Cohesio IAM module implements identity lifecycle, authentication, scoped RBAC authorization, and administrative delegation as **one physical module containing three logically and operationally independent identity contexts** (ADR-0023):

| Identity Context | Plane | Database / Schema | Identity Aggregate | Membership Model | Authorization Scopes |
|---|---|---|---|---|---|
| **Platform IAM** | Control Plane | Control Plane DB (`platform_iam`) | `PlatformOperator` | None (operator is direct subject) | `Platform`, `Tenant`, `Academy`, `Resource` |
| **Tenant IAM** | Control Plane | Control Plane DB (`tenant_iam`) | `TenantAccount` | `TenantMembership` (1 account → many Tenants) | `Tenant`, `Academy`, `Resource` |
| **Academy IAM** | Academy Data Plane | Per-Academy isolated DB (`academy_iam`) | `AcademyAccount` | `AcademyMembership` (1 account → 1 Academy) | `Academy`, `Branch`, `Resource` |

### Non-Negotiable Isolation Rules

1. **No shared identity or authorization aggregates:** Platform, Tenant, and Academy never share generic `Account`, `Membership`, `Role`, `Permission`, `RoleAssignment`, or `ScopeType` types.
2. **Strict permission namespaces:**
   - Platform permissions require `platform.*` prefix (`PlatformPermissionCatalog`).
   - Tenant permissions require `tenant.*` prefix (`TenantPermissionCatalog`).
   - Academy permissions explicitly reject `platform.*` and `tenant.*` prefixes (`AcademyPermissionCatalog`).
3. **Strict persistence isolation:** Three separate `DbContext` types (`PlatformIamDbContext`, `TenantIamDbContext`, `AcademyIamDbContext`), each with its own schema and migration history table (`__ef_migrations_history`). `AcademyIamDbContext` resolves its connection string dynamically per request via `IAcademyConnectionStringProvider`.
4. **Fail-closed authorization:** Every authorization evaluator denies access by default when an actor is missing, belongs to the wrong context, has an inactive account/membership, has expired/revoked assignments, or targets a scope outside its granted authority.

---

## 2. Project & Folder Structure

```text
src/IAM/
├── Cohesio.IAM.Domain/
│   ├── Platform/          # Operators, Permissions, Roles, Scopes, RoleAssignments, Delegations
│   ├── Tenant/            # Accounts, Memberships, Permissions, Roles, Scopes, RoleAssignments, Delegations
│   └── Academy/           # Accounts, Memberships, Permissions, Roles, Scopes, RoleAssignments, Delegations
├── Cohesio.IAM.Application/
│   ├── Authentication/    # Shared technical auth DTOs, enums, error codes, policies, notification port
│   ├── Platform/          # Abstractions, Authentication, Authorization, Delegations, Errors, Operators, RoleAssignments, Roles
│   ├── Tenant/            # Abstractions, Authentication, Authorization, Delegations, Errors, Accounts, Memberships, RoleAssignments, Roles
│   └── Academy/           # Abstractions, Authentication, Authorization, Delegations, Errors, Accounts, Memberships, RoleAssignments, Roles
├── Cohesio.IAM.Infrastructure/
│   ├── Authentication/    # IamAuthenticationSchemes, IamJwtOptions, JwtTokenService, RedisTokenRevocationStore, ExternalIdentityVerifier (Google JWKS + GitHub OAuth), OutboxAuthNotificationDispatcher, AuthNotificationOutboxProcessor, AuthEmailTemplateRenderer
│   ├── Authorization/     # IamPermissionRequirement, IamPermissionPolicyProvider, IamPermissionAuthorizationHandler
│   ├── Platform/          # Authentication (IdentityUser, Session, Challenge, ResetToken, Service) + Persistence (DbContext, Configs, UoW, Repos, Migrations)
│   ├── Tenant/            # Authentication + Persistence
│   └── Academy/           # Authentication + Persistence (per-Academy connection provider)
└── Cohesio.IAM.Presentation/
    ├── IamEndpointRouteBuilderExtensions.cs
    ├── Authentication/    # RefreshTokenCookieHelper (HttpOnly SameSite=Strict cookie transport)
    ├── Authorization/     # IamPermissionEndpointExtensions (.RequirePlatform/Tenant/AcademyPermission)
    ├── Platform/          # Auth, Operator (+ /provision), Role, RoleAssignment, Delegation, Authorization endpoints
    ├── Tenant/            # Auth, Account (+ /provision), Membership, Role, RoleAssignment, Delegation, Authorization endpoints
    └── Academy/           # Auth, Account (+ /provision), Membership, Role, RoleAssignment, Delegation, Authorization endpoints
```

---

## 3. Domain Layer Design

### 3.1 Platform IAM Domain
- **`PlatformOperator`:** States `PendingActivation`, `Active`, `Suspended`, `Deactivated`. Linked via `PlatformIdentityUserId`. Lifecycle transitions emit domain events (`PlatformOperatorCreated`, `PlatformOperatorActivated`, `PlatformOperatorSuspended`, `PlatformOperatorReactivated`, `PlatformOperatorDeactivated`).
- **`PlatformRole` & `PlatformPermission`:** Active/inactive lifecycle, validated permission codes (`platform.*`), protected role checks.
- **`PlatformRoleAssignment` & `PlatformAuthorizationScope`:** Binds a `PlatformOperatorId` to a `PlatformRoleId` at `Platform`, `Tenant`, `Academy`, or `Resource` scope with optional effective period (`EffectiveFromUtc` / `EffectiveUntilUtc`) and explicit revocation.
- **`PlatformAuthorizationDelegation`:** Enforces that administrative role assignment/revocation requires explicit delegation authority (a role alone is insufficient for privileged delegation operations).

### 3.2 Tenant IAM Domain
- **`TenantAccount` & `TenantMembership`:** Separates Control Plane account identity from Tenant participation so a single `TenantAccount` can hold memberships across multiple Tenants with independent lifecycles (`Pending`, `Active`, `Suspended`, `Revoked`).
- **`TenantRole`:** Distinguishes `SystemDefined` roles (available across Tenants) from `TenantDefined` roles (owned strictly by one `TenantId` and non-assignable outside that Tenant).
- **`TenantRoleAssignment` & `TenantAuthorizationScope`:** Bound to `TenantMembershipId` (not `TenantAccountId`) at `Tenant`, `Academy`, or `Resource` scope.
- **`TenantAuthorizationDelegation`:** Controls who can delegate roles/permissions within a Tenant or its Academies.

### 3.3 Academy IAM Domain (Including Branch Scope)
- **`AcademyAccount`:** Keeps authentication lockout (`Locked`) strictly separate from administrative suspension (`Suspended`). Clearing lockout (`ClearLockout`) cannot override an administrative suspension.
- **`AcademyMembership`:** Separate participation lifecycle (`Pending`, `Active`, `Suspended`, `Revoked`) within the single Academy database.
- **`AcademyRole`:** Supports `IsProtected` guard preventing unauthorized modification/deactivation of critical system roles.
- **`AcademyRoleAssignment` & `AcademyAuthorizationScope`:** Bound to `AcademyMembershipId` (ADR-0025) with scopes:
  - `Academy` (whole Academy)
  - `Branch` (specific `BranchId` validated through `IAcademyBranchValidator`)
  - `Resource` (specific resource type + ID, optionally narrowed to a `BranchId`)
- **`AcademyAuthorizationDelegation`:** Enforces scoped administrative delegation (including Branch-scoped delegation) so even an `AcademyAdmin` role cannot bypass delegation rules.

---

## 4. Application Layer Design

### 4.1 Time & Pure DDD Convention (`IClock`)
- `IClock` resides in `Cohesio.BuildingBlocks.Application.Abstractions.Time`.
- Domain entities remain pure and framework-free: Application handlers inject `IClock` and pass `clock.UtcNow` explicitly as UTC `DateTimeOffset` parameters into Domain factories and state transitions.
- Infrastructure authentication services (`JwtTokenService`, `PlatformAuthenticationService`, `TenantAuthenticationService`, `AcademyAuthenticationService`) also inject `IClock` for deterministic token issuance, expiration, and session lifecycle evaluation.

### 4.2 Actor Guards & Authorization Services
- **Guards:**
  - `PlatformActorGuard.RequirePlatformActor` — accepts only `IdentityContext.Platform`.
  - `TenantActorGuard.RequireControlPlaneActor` — accepts `Platform` or matching `Tenant` actors; rejects `Academy` actors and cross-Tenant calls.
  - `TenantActorGuard.RequireTenantActor` — strictly `IdentityContext.Tenant` for self-service account/auth endpoints.
  - `AcademyActorGuard.RequireAcademyActor` — strictly `IdentityContext.Academy` matching the resolved `academyId`.
- **Fail-Closed Evaluators:**
  - `IPlatformAuthorizationService` / `PlatformAuthorizationService`
  - `ITenantAuthorizationService` / `TenantAuthorizationService`
  - `IAcademyAuthorizationService` / `AcademyAuthorizationService` (enforces strict Branch isolation with configurable Academy-wide inheritance for Branch targets; validates Branch ownership via `IAcademyBranchValidator` before granting Branch-scoped assignments).

### 4.3 CQRS, Validation & Results
- Commands implement `ICommand` or `ICommand<TResponse>`; queries implement `IQuery<TResponse>` (and `IPagedQuery` for paginated lists returning `PagedResult<TDto>`).
- FluentValidation validators are registered for all write commands and authentication inputs in `Cohesio.IAM.Application.DependencyInjection.AddIamApplication()`.
- All handlers return `Result` / `Result<T>` with strongly typed module error codes (`PlatformIamErrorCode`, `TenantIamErrorCode`, `AcademyIamErrorCode`, `IamAuthErrorCode`).

---

## 5. Persistence & Dependency Injection Wiring

### 5.1 Database Schemas & Tables

| DbContext | Schema | Domain Tables | Isolated Auth, Messaging & Idempotency Tables |
|---|---|---|---|
| `PlatformIamDbContext` | `platform_iam` | `operators`, `permissions`, `roles`, `role_permissions`, `role_assignments`, `delegations` | `identity_users`, `identity_user_claims`, `identity_user_logins`, `identity_user_tokens`, `auth_sessions`, `mfa_challenges`, `password_reset_tokens`, `outbox_messages`, `inbox_messages`, `idempotency_records` |
| `TenantIamDbContext` | `tenant_iam` | `accounts`, `memberships`, `permissions`, `roles`, `role_permissions`, `role_assignments`, `delegations` | `identity_users`, `identity_user_claims`, `identity_user_logins`, `identity_user_tokens`, `auth_sessions`, `mfa_challenges`, `password_reset_tokens`, `outbox_messages`, `inbox_messages`, `idempotency_records` |
| `AcademyIamDbContext` | `academy_iam` | `accounts`, `memberships`, `permissions`, `roles`, `role_permissions`, `role_assignments`, `delegations` | `identity_users`, `identity_user_claims`, `identity_user_logins`, `identity_user_tokens`, `auth_sessions`, `mfa_challenges`, `password_reset_tokens`, `outbox_messages`, `inbox_messages`, `idempotency_records` |

### 5.2 Host Composition Example (`src/API/Cohesio.Api/Program.cs`)

```csharp
// 1. Serilog (Console + Rolling File + Seq)
builder.Host.UseSerilog((context, services, loggerConfiguration) =>
    loggerConfiguration.ReadFrom.Configuration(context.Configuration).ReadFrom.Services(services).Enrich.FromLogContext());

// 2. BuildingBlocks Application, Infrastructure, Redis Cache & Presentation
builder.Services.AddBuildingBlocksApplication(
    options => builder.Configuration.GetSection($"Cohesio:{PerformanceOptions.SectionName}").Bind(options),
    typeof(Cohesio.IAM.Application.DependencyInjection).Assembly);
builder.Services.ConfigureBuildingBlockInfrastructure();
builder.Services.AddBuildingBlocksPresentation();
builder.Services.AddRedisCache(redisConnectionString, redisInstanceName);

// 3. Isolated IAM Persistence & Identity Stores
builder.Services.AddPlatformIamInfrastructure(controlPlaneConnectionString);
builder.Services.AddTenantIamInfrastructure(controlPlaneConnectionString);
builder.Services.AddAcademyIamInfrastructure(); // requires scoped IAcademyConnectionStringProvider & IAcademyBranchValidator

// 4. Three Isolated JWT Bearer Schemes, Authorization Policies & Rate Limiting
builder.Services.AddIamAuthentication(options =>
    builder.Configuration.GetSection(IamJwtOptions.SectionName).Bind(options));

// 5. HTTP Pipeline & Endpoints (+ Scalar at /scalar/v1 in Development)
app.UseBuildingBlocksPresentation();
app.UseSerilogRequestLogging();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapIamEndpoints();
```

For the exact generated PostgreSQL tables, Mermaid ER diagrams, physical FKs vs. DDD Aggregate-by-ID relations, and indexes, see [08-data/iam-implemented-database-schema.md](../../../08-data/iam-implemented-database-schema.md).  
For the full 116-use-case Application catalog and prioritized backlog, see [04-application/iam-application-workflows.md](../../../04-application/iam-application-workflows.md).

---

## 6. Coding & Quality Standards Enforced in IAM

1. **One type per file:** Every `.cs` file in `src/IAM/` defines exactly one class, record, interface, struct, or enum (verified across the full module).
2. **Explicit `using` directives:** All new files include explicit `using` imports rather than relying solely on implicit usings.
3. **Descriptive XML documentation:** Commands, queries, handlers, services, endpoints, and DTOs carry structured `<summary>`, `<param>`, and `<returns>` documentation.
4. **Architecture test enforcement:** `Cohesio.IAM.Architecture.Tests` continuously enforces Clean Architecture layer direction and 3-way Platform / Tenant / Academy type isolation.

---

## 7. Verification & Test Suite Coverage

Total verified automated tests across the solution at **v1.3**: **161 passed, 0 failed**.

| Test Project | Count | Coverage |
|---|---|---|
| `Cohesio.BuildingBlocks.Domain.Tests` | 8 | Entity equality/hashing, `ValueObject`, audit metadata, domain events |
| `Cohesio.BuildingBlocks.Application.Tests` | 90 | Results, pagination, pipeline validation & behaviors |
| `Cohesio.BuildingBlocks.Infrastructure.Tests` | 8 | Auditing interceptor (incl. public/system flow), domain event dispatch, `CurrentActor`, `RedisCacheService`, `IdempotencyStore` |
| `Cohesio.BuildingBlocks.Presentation.Tests` | 3 | `ResultHttpMapper`, `GlobalExceptionHandler`, `CorrelationIdMiddleware` |
| `Cohesio.BuildingBlocks.Architecture.Tests` | 1 | BuildingBlocks layer rules |
| `Cohesio.IAM.Domain.Tests` | 22 | Platform, Tenant, Academy lifecycles, Branch scopes, lockout vs suspension |
| `Cohesio.IAM.Application.Tests` | 7 | Authorization evaluators, Branch isolation, delegations, auth command secret redaction |
| `Cohesio.IAM.Infrastructure.Tests` | 14 | EF Core model/schema tests + end-to-end Auth, JWT isolation, MFA, refresh replay, hashed single-use reset tokens, external login, student registration |
| `Cohesio.IAM.Presentation.Tests` | 2 | HTTP status mapping + complete management/auth routes, auth policies, and rate-limiting metadata |
| `Cohesio.IAM.Architecture.Tests` | 6 | Clean Architecture + strict Platform/Tenant/Academy isolation |
