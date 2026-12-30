# Tenancy Module — Engineering, Architecture & Domain Implementation Guide

**Document ID:** COH-ENG-MOD-TENANCY  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Plane / Database:** Control Plane (`cohesio_control_plane`, schema `tenancy`)  
**Related ADRs:** ADR-0001, ADR-0002, ADR-0011, ADR-0012, ADR-0013

---

## 1. Architecture & Project Structure

| Project | Layer | Responsibility |
|---|---|---|
| `src/Tenancy/Cohesio.Tenancy.Domain` | Domain | Aggregates (`Tenant`, `Academy`, `Branch`, `AcademyDomain`, `AcademyDatabaseRegistration`) & lifecycle enums |
| `src/Tenancy/Cohesio.Tenancy.Application` | Application | 10 MediatR CQRS Commands/Queries, FluentValidation validators, DTOs, `ITenancyRepository`, `ITenancyUnitOfWork`, `TenancyErrors` |
| `src/Tenancy/Cohesio.Tenancy.Infrastructure` | Infrastructure | `TenancyDbContext` (`tenancy` schema), `TenancyRepository`, `TenancyUnitOfWork`, `TenancyAcademyBranchValidator`, EF Migrations |
| `src/Tenancy/Cohesio.Tenancy.Presentation` | Presentation | `TenancyEndpoints` — thin Minimal API routes dispatching strictly via `[FromServices] ISender` |

### Dedicated Test Projects (`tests/Tenancy/`)
- `Cohesio.Tenancy.Domain.Tests` — Tenant lifecycle (`Active → Suspended → Active → Archived`), `AcademyDomain` verification defaults.
- `Cohesio.Tenancy.Application.Tests` — Validator rules, unique Tenant name enforcement, Suspend/Reactivate handlers.
- `Cohesio.Tenancy.Infrastructure.Tests` — `TenancyDbContext` schema/entity mapping & `TenancyAcademyBranchValidator`.
- `Cohesio.Tenancy.Presentation.Tests` — Route registration verification (`>= 10` routes).
- `Cohesio.Tenancy.Architecture.Tests` — Enforces strict inward dependency rules (zero `Infrastructure`/`EF Core` leakage into `Domain`, `Application`, or `Presentation`).

---

## 2. Domain Models & Invariants

All entities inherit `AuditableGuidEntity` (UTC `CreatedAtUtc`/`CreatedBy`/`ModifiedAtUtc`/`ModifiedBy`, `IHasDomainEvents`).

| Entity | Key Properties | Core Business Invariants |
|---|---|---|
| **`Tenant`** | `Id`, `Name`, `NormalizedName`, `LegalName`, `OrganizationType`, `Status`, `ArchivedAtUtc`, `ConcurrencyVersion` | `NormalizedName` unique globally; only `Active` can `Suspend`; only `Suspended` can `Reactivate`; cannot double-`Archive`; optimistic concurrency via `ConcurrencyVersion`. |
| **`Academy`** | `Id`, `TenantId`, `Name`, `DisplayName`, `Status`, `ConcurrencyVersion` | Always owned by one `Tenant`; subject to `ITenantEntitlementChecker.CanCreateAcademyAsync(...)`. |
| **`Branch`** | `Id`, `AcademyId`, `Name`, `Code`, `Location`, `Status`, `ConcurrencyVersion` | Always scoped to one `Academy`; `(AcademyId, Code)` unique; subject to `ITenantEntitlementChecker.CanCreateBranchAsync(...)`. |
| **`AcademyDomain`** | `Id`, `AcademyId`, `Hostname`, `NormalizedHostname`, `DomainType`, `IsPrimary`, `VerificationStatus`, `VerifiedAtUtc` | `NormalizedHostname` unique globally; `PlatformManagedSubdomain` auto-verifies, `CustomDomain` starts `Pending`. |
| **`AcademyDatabaseRegistration`** | `Id`, `AcademyId`, `DatabaseIdentifier`, `Provider`, `ConnectionKey`, `ProvisioningStatus` | 1:1 unique per `AcademyId`, recording logical DB & connection key for Data Plane routing (ADR-0013). |

---

## 3. Cross-Module Contracts

- **Provides:** `IAcademyBranchValidator` (`TenancyAcademyBranchValidator`) — consumed by **IAM** (Academy branch-scoped role assignments) and **Offerings** (validating `BranchId` ownership before creating availability or offerings).
- **Consumes:** `ITenantEntitlementChecker` (implemented by **Billing**) — enforces `MaxAcademies` and `MaxBranchesPerAcademy` on provisioning.

---

## 4. Application Use Cases & API Routes (10 Use Cases)

| HTTP Endpoint | CQRS Request | Permission / Policy | Idempotency |
|---|---|---|---|
| `GET /api/v1/public/academies/resolve?hostname=...` | `ResolveAcademyByHostnameQuery` | `AllowAnonymous` | — |
| `POST /api/platform/v1/tenants` | `CreateTenantCommand` | `platform.tenants.create` | `Platform` (`tenancy.tenants.create`) |
| `GET /api/platform/v1/tenants` | `ListTenantsQuery` | `platform.tenants.view` | — |
| `POST /api/platform/v1/tenants/{tenantId}/suspend` | `SuspendTenantCommand` | `platform.tenants.suspend` | — |
| `POST /api/platform/v1/tenants/{tenantId}/reactivate` | `ReactivateTenantCommand` | `platform.tenants.reactivate` | — |
| `POST /api/v1/tenant/academies` | `CreateAcademyCommand` | `tenant.academies.provision` | `Tenant` (`tenancy.academies.create`) |
| `GET /api/v1/tenant/academies` | `ListAcademiesQuery` | `tenant.academies.read` | — |
| `POST /api/v1/tenant/academies/{academyId}/branches` | `CreateBranchCommand` | `tenant.academies.manage` | `Tenant` (`tenancy.branches.create`) |
| `GET /api/v1/tenant/academies/{academyId}/branches` | `ListBranchesQuery` | `tenant.academies.read` | — |
| `POST /api/v1/tenant/academies/{academyId}/domains` | `RegisterAcademyDomainCommand` | `tenant.academies.manage` | — |

---

## 5. Persistence & Migrations

- **DbContext:** `TenancyDbContext` (`tenancy` schema, snake_case naming, `AuditingSaveChangesInterceptor`).
- **Tables:** `tenants`, `academies`, `branches`, `academy_domains`, `academy_database_registrations`, `outbox_messages`, `inbox_messages`, `idempotency_records`.
- **Initial Migration:** `src/Tenancy/Cohesio.Tenancy.Infrastructure/Persistence/Migrations/20261230112238_InitialTenancy.cs`.
