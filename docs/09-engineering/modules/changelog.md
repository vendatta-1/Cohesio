# Cohesio Business Modules Changelog

**Document ID:** COH-ENG-MODULES-CHANGELOG  
**Maintained Under:** [Documentation Governance](../../00-governance/documentation-governance.md)

This changelog tracks technical changes made across the 6 business modules (`Tenancy`, `Billing`, `People`, `Catalog`, `Offerings`, `Learning`), explaining **what changed, why it changed, and how it was implemented**.

---

## v2.1 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Live Billing Quota/Remaining Seat Tracking, Academy-to-Tenant Lookup & React Tenancy/Billing Workspaces
- **Verification:** `Billing`, `Tenancy`, and `IAM` test suites + `Cohesio.Api` build + `frontend/` Vite build — **0 errors**

### Added — Cross-Module Quota Usage & Seat Counting (`BuildingBlocks` + `Tenancy` + `Billing` + `API`)
- **What:**
  - Extended `ITenantEntitlementChecker` with `CanCreateUserAsync(Guid tenantId, int currentUserCount)` implemented in `TenantEntitlementChecker` against `PlanVersion.MaxUsers`.
  - Added `IAcademyTenantLookup` (implemented by `TenancyAcademyTenantLookup` in `Cohesio.Tenancy.Infrastructure`) and `ITenantUsageProvider` / `TenantResourceUsage` (implemented by `TenantUsageProvider` in `Cohesio.Api` across `TenancyDbContext`, `TenantIamDbContext`, and `AcademyIamDbContext`).
  - Added `GetTenantBillingUsageQuery`, `GetTenantBillingUsageQueryHandler`, `TenantBillingUsageDto`, and `GET /api/v1/tenant/billing/usage` (`BillingEndpoints`) returning live used & remaining counts for Academies, Branches per Academy, and User Accounts.
- **Why:** Give Tenant administrators live visibility into remaining Academies, Branches, and Account seats against their active subscription plan without coupling Billing to Tenancy or IAM DbContexts.

### Added — Tenancy & Billing Management Workspaces + Email Verification Flow (`frontend/`)
- **What:** Added [AcademiesPage.jsx](../../../frontend/src/pages/AcademiesPage.jsx) (Tenants for Platform Admins; Academies, Domains & Branches with live quota counters for Tenant Admins), [BillingPage.jsx](../../../frontend/src/pages/BillingPage.jsx) (Plan creation for Platform Admins; live seat/quota progress bars, plan switching, invoices & payment recording for Tenant Admins), and [VerifyEmailPage.jsx](../../../frontend/src/pages/VerifyEmailPage.jsx) (`/verify-email`).
- **Why:** Provide an end-to-end operational console covering IAM, Tenancy, Billing, and mandatory email verification.

---

## v2.0.1 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Presentation Test Strict DI Validation Audit
- **Verification:** All 6 `<Module>.Presentation.Tests` + `Cohesio.Modules.Tests` passed with **0 failures** under `ValidateScopes = true` & `ValidateOnBuild = true`

### Fixed — Decoupled Presentation Route Tests from Application Handlers (`Presentation.Tests` + `Modules.Tests`)
- **What:** Replaced `Add<Module>Application()` / `AddBuildingBlocksApplication(...)` calls in all 6 `<Module>.Presentation.Tests` projects and `EndToEndModulesTests` route-mapping tests with single-type `NoOpSender : ISender` stubs, enabled `ValidateScopes = true` and `ValidateOnBuild = true`, and added explicit `IAllowAnonymous` / `IAuthorizeData` permission policy assertions.
- **Why:** Ensure Presentation unit tests never require Application handlers or Infrastructure repositories to validate routes and metadata, while catching any real DI misconfiguration immediately at container build time.

---

## v2.0 — 2026-12-30

- **Status:** Verified
- **Triggered By:** Full Standalone 4-Layer Clean Architecture Parity with `IAM` + Dedicated Per-Module Test Suites + Complete Engineering/Data Documentation
- **Frozen Snapshot:** [versions/v2.0.md](versions/v2.0.md)
- **Verification:** `dotnet test Cohesio.slnx --no-restore` — **214 passed, 0 failed, 0 skipped** across **41 test projects** (`BuildingBlocks`, `IAM`, `Tenancy`, `Billing`, `People`, `Catalog`, `Offerings`, `Learning`, and `Modules`) + **0** multi-type `.cs` files.

### Changed — Full 4-Project Standalone Clean Architecture Per Module (`src/{Tenancy,Billing,People,Catalog,Offerings,Learning}/`)
- **What:** Replaced the 6 temporary single-project module folders with **24 standalone Clean Architecture projects** (`Cohesio.<Module>.Domain`, `Cohesio.<Module>.Application`, `Cohesio.<Module>.Infrastructure`, `Cohesio.<Module>.Presentation`) mirroring `Cohesio.IAM.*`.
- **Why:** Eliminate inline `DbContext` usage in Minimal API endpoints, enforce strict inward dependency rules (`Presentation` never references `Infrastructure` or EF Core), enable shared MediatR pipeline behaviors (`LoggingBehavior`, `PerformanceBehavior`, `ValidationBehavior`), and support independent module evolution and testing.
- **How:**
  - Implemented **51 MediatR CQRS Commands & Queries**, FluentValidation Validators, DTOs, `I<Module>Repository`, `I<Module>UnitOfWork : IUnitOfWork`, and typed `IErrorCode` factories across all 6 `Application` projects.
  - Updated all 4 Academy Data Plane `Infrastructure` projects (`People`, `Catalog`, `Offerings`, `Learning`) to route connections per-request via `IAcademyDatabaseResolver`, apply snake_case naming, attach `AuditingSaveChangesInterceptor`, and register `AddOutboxAndInbox<TContext>()`.
  - Refactored all 6 `Presentation` projects into thin Minimal API endpoints dispatching strictly through `[FromServices] ISender sender` and returning `ResultHttpMapper`.
  - Regenerated all 6 PostgreSQL EF Core migrations under `src/<Module>/Cohesio.<Module>.Infrastructure/Persistence/Migrations/`:
    - `20261230112238_InitialTenancy`
    - `20261230112258_InitialBilling`
    - `20261230112316_InitialPeople`
    - `20261230112331_InitialCatalog`
    - `20261230112347_InitialOfferings`
    - `20261230112401_InitialLearning`

### Added — 30 Dedicated Per-Module Test Projects (`tests/{Tenancy,Billing,People,Catalog,Offerings,Learning}/`)
- **What:** Created 5 standalone xUnit test projects (`Domain.Tests`, `Application.Tests`, `Infrastructure.Tests`, `Presentation.Tests`, `Architecture.Tests`) for each of the 6 business modules, matching `tests/IAM/` and `tests/BuildingBlocks/`, while upgrading `tests/Modules/Cohesio.Modules.Tests` into a cross-module end-to-end CQRS `ISender` integration suite.
- **Why:** Ensure every module independently verifies its domain invariants, MediatR handlers & validators, EF Core schema & cross-module contracts, Minimal API routes, and Clean Architecture dependency boundaries.

### Added — Complete Per-Module Docs, Implemented DB Schema & Application Workflows
- **What:** Added per-module guides under `docs/09-engineering/modules/current/{tenancy,billing,people,catalog,offerings,learning}.md`, version snapshots (`v1.0.md`, `v2.0.md`), [Implemented Business Modules PostgreSQL Schema & ER Diagrams](../../08-data/modules-implemented-database-schema.md), and [Implemented Business Modules Application Use Cases](../../04-application/modules-application-workflows.md).
- **Why:** Maintain full parity with IAM documentation standards and keep React frontend integration & database governance authoritative.

---

## v1.0 — 2026-12-30

- **Status:** Superseded by v2.0
- **Frozen Snapshot:** [versions/v1.0.md](versions/v1.0.md)
- **What:** Initial mid-complexity implementation of `Tenancy`, `Billing`, `People`, `Catalog`, `Offerings`, and `Learning` in 6 single-project assemblies with React CORS, `DevelopmentDatabaseMigrator` (9 DbContexts), and Day-1 `DevelopmentLmsSeeder`.
- **Why:** Rapid initial vertical slice prototype; superseded immediately in `v2.0` to enforce full 4-layer Clean Architecture parity with `IAM`.
