# Subscription & Billing Module — Engineering, Architecture & Domain Implementation Guide

**Document ID:** COH-ENG-MOD-BILLING  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Plane / Database:** Control Plane (`cohesio_control_plane`, schema `billing`)  
**Related ADRs:** ADR-0001, ADR-0014, ADR-0015, ADR-0016

---

## 1. Architecture & Project Structure

| Project | Layer | Responsibility |
|---|---|---|
| `src/Billing/Cohesio.Billing.Domain` | Domain | Aggregates (`Plan`, `PlanVersion`, `Subscription`, `BillingRecord`, `Payment`) & commercial enums |
| `src/Billing/Cohesio.Billing.Application` | Application | 7 MediatR CQRS Commands/Queries, FluentValidation validators, DTOs, `IBillingRepository`, `IBillingUnitOfWork`, `BillingErrors` |
| `src/Billing/Cohesio.Billing.Infrastructure` | Infrastructure | `BillingDbContext` (`billing` schema), `BillingRepository`, `BillingUnitOfWork`, `TenantEntitlementChecker`, EF Migrations |
| `src/Billing/Cohesio.Billing.Presentation` | Presentation | `BillingEndpoints` — thin Minimal API routes dispatching strictly via `[FromServices] ISender` |

### Dedicated Test Projects (`tests/Billing/`)
- `Cohesio.Billing.Domain.Tests` — Subscription period calculations, plan upgrades, payment & invoice settlement.
- `Cohesio.Billing.Application.Tests` — Validator rules, Plan creation, public plan listing, Tenant subscription flow.
- `Cohesio.Billing.Infrastructure.Tests` — `BillingDbContext` schema/entity mapping & `TenantEntitlementChecker` limit checks.
- `Cohesio.Billing.Presentation.Tests` — Verifies all 7 public, Platform, and Tenant billing routes.
- `Cohesio.Billing.Architecture.Tests` — Enforces Clean Architecture layer boundaries.

---

## 2. Domain Models & Invariants

| Entity | Key Properties | Core Business Invariants |
|---|---|---|
| **`Plan`** | `Id`, `Code`, `Name`, `Description`, `IsActive`, `ConcurrencyVersion` | `Code` normalized lowercase and globally unique; commercial lifecycle independent of organizational lifecycle (ADR-0015). |
| **`PlanVersion`** | `Id`, `PlanId`, `VersionNumber`, `Price`, `Currency`, `BillingInterval`, `MaxAcademies`, `MaxBranchesPerAcademy`, `MaxUsers`, `IsCurrent` | `(PlanId, VersionNumber)` unique; immutable pricing & entitlement snapshot once published; `Retire()` clears `IsCurrent` when a newer version is published. |
| **`Subscription`** | `Id`, `TenantId`, `CurrentPlanVersionId`, `Status`, `StartedAtUtc`, `CurrentPeriodStartUtc`, `CurrentPeriodEndUtc`, `CancelledAtUtc`, `ConcurrencyVersion` | Owned at Tenant level (ADR-0014); `ChangePlanVersion(...)` recalculates billing period (`+1 month` or `+1 year`) and increments `ConcurrencyVersion`. |
| **`BillingRecord`** | `Id`, `TenantId`, `SubscriptionId`, `Amount`, `Currency`, `Status`, `IssuedAtUtc`, `PaidAtUtc` | Created whenever a Tenant subscribes or switches plans; transitions `Unpaid → Paid` on confirmed payment. |
| **`Payment`** | `Id`, `TenantId`, `SubscriptionId`, `BillingRecordId`, `Amount`, `Currency`, `Provider`, `ProviderReference`, `Status`, `ConfirmedAtUtc` | Provider-independent settlement ledger (ADR-0016 — supports Stripe, Paymob, Manual, etc. without provider coupling). |

---

## 3. Cross-Module Contracts

- **Provides:** `ITenantEntitlementChecker` (`TenantEntitlementChecker`) — consumed by **Tenancy** to verify `MaxAcademies` and `MaxBranchesPerAcademy` before creating new Academies or Branches.

---

## 4. Application Use Cases & API Routes (7 Use Cases)

| HTTP Endpoint | CQRS Request | Permission / Policy | Idempotency |
|---|---|---|---|
| `GET /api/v1/public/plans` | `ListPublicPlansQuery` | `AllowAnonymous` | — |
| `POST /api/platform/v1/billing/plans` | `CreatePlanCommand` | `platform.subscriptions.manage` | `Platform` (`billing.plans.create`) |
| `POST /api/platform/v1/billing/plans/{planId}/versions` | `PublishPlanVersionCommand` | `platform.subscriptions.manage` | — |
| `GET /api/v1/tenant/billing/subscription` | `GetTenantSubscriptionQuery` | `tenant.billing.read` | — |
| `POST /api/v1/tenant/billing/subscribe` | `SubscribeTenantCommand` | `tenant.billing.manage` | `Tenant` (`billing.subscriptions.subscribe`) |
| `GET /api/v1/tenant/billing/invoices` | `ListTenantInvoicesQuery` | `tenant.billing.invoices.read` | — |
| `POST /api/v1/tenant/billing/payments` | `RecordPaymentCommand` | `tenant.billing.manage` | `Tenant` (`billing.payments.record`) |

---

## 5. Persistence & Migrations

- **DbContext:** `BillingDbContext` (`billing` schema, snake_case naming, `AuditingSaveChangesInterceptor`).
- **Tables:** `plans`, `plan_versions`, `subscriptions`, `billing_records`, `payments`, `outbox_messages`, `inbox_messages`, `idempotency_records`.
- **Initial Migration:** `src/Billing/Cohesio.Billing.Infrastructure/Persistence/Migrations/20261230112258_InitialBilling.cs`.
