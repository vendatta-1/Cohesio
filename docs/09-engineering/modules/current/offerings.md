# Course Offerings & Delivery Module — Engineering, Architecture & Domain Implementation Guide

**Document ID:** COH-ENG-MOD-OFFERINGS  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Plane / Database:** Academy Data Plane (per-Academy DB routed via `IAcademyDatabaseResolver`, schema `offerings`)  
**Related ADRs:** ADR-0001, ADR-0006, ADR-0013

---

## 1. Architecture & Project Structure

| Project | Layer | Responsibility |
|---|---|---|
| `src/Offerings/Cohesio.Offerings.Domain` | Domain | Aggregates (`BranchCourseAvailability`, `CourseOffering`, `Cohort`, `OfferingInstructorAssignment`, `ScheduledSession`), enums, `OfferingsPermissionCatalog` |
| `src/Offerings/Cohesio.Offerings.Application` | Application | 10 MediatR CQRS Commands/Queries, FluentValidation validators, DTOs, `IOfferingsRepository`, `IOfferingsUnitOfWork`, `OfferingsErrors` |
| `src/Offerings/Cohesio.Offerings.Infrastructure` | Infrastructure | `OfferingsDbContext` (`offerings` schema, `IAcademyDatabaseResolver`), `OfferingsRepository`, `OfferingsUnitOfWork`, `OfferingCohortReader`, EF Migrations |
| `src/Offerings/Cohesio.Offerings.Presentation` | Presentation | `OfferingsEndpoints` — thin Minimal API routes dispatching strictly via `[FromServices] ISender` |

### Dedicated Test Projects (`tests/Offerings/`)
- `Cohesio.Offerings.Domain.Tests` — Pricing, date-range, capacity, and Draft→Published transition invariants.
- `Cohesio.Offerings.Application.Tests` — Branch availability governance gate, published version check, approval workflow.
- `Cohesio.Offerings.Infrastructure.Tests` — `OfferingsDbContext` schema/entity mapping & `OfferingCohortReader` snapshot projection.
- `Cohesio.Offerings.Presentation.Tests` — Verifies all 10 public storefront and staff offering routes.
- `Cohesio.Offerings.Architecture.Tests` — Enforces Clean Architecture layer boundaries.

---

## 2. Domain Models & Invariants

| Entity | Key Properties | Core Business Invariants |
|---|---|---|
| **`BranchCourseAvailability`** | `Id`, `AcademyId`, `BranchId`, `CourseId`, `Status`, `Notes`, `DecidedAtUtc` | Unique on `(AcademyId, BranchId, CourseId)`; a Branch must hold `Approved` availability before creating any `CourseOffering` for that Course. |
| **`CourseOffering`** | `Id`, `AcademyId`, `BranchId`, `CourseId`, `CourseVersionId`, `Title`, `DeliveryMode`, `PriceAmount`, `Currency`, `CapacityLimit`, `Status`, `ConcurrencyVersion` | Pinned to an immutable `Published` `CourseVersionId`; non-negative `PriceAmount`; positive `CapacityLimit` when set; `Draft → Published` once. |
| **`Cohort`** | `Id`, `AcademyId`, `BranchId`, `CourseOfferingId`, `Name`, `StartsAtUtc`, `EndsAtUtc`, `CapacityLimit`, `TimeZone`, `Status` | `EndsAtUtc > StartsAtUtc` when specified; inherits `Offering.CapacityLimit` if unspecified; enrollable only when both Offering & Cohort are `Published`. |
| **`OfferingInstructorAssignment`** | `Id`, `AcademyId`, `CourseOfferingId`, `InstructorPersonId`, `RoleLabel`, `IsActive` | Unique on `(CourseOfferingId, InstructorPersonId)`; requires active InstructorProfile verified via `IPeopleInstructorChecker`. |
| **`ScheduledSession`** | `Id`, `AcademyId`, `CohortId`, `Title`, `StartsAtUtc`, `EndsAtUtc`, `MeetingUrl`, `LocationLabel` | Enforces `EndsAtUtc > StartsAtUtc`; supports both online meeting links and physical classroom labels. |

---

## 3. Cross-Module Contracts

- **Provides:** `IOfferingCohortReader` (`OfferingCohortReader`) — consumed by **Learning** to read `EnrollableCohortSnapshot` (status, capacity ceiling, branch, pinned `CourseVersionId`).
- **Consumes:**
  - `IAcademyBranchValidator` (**Tenancy**) — verifies `BranchId` belongs to `AcademyId` and is not archived.
  - `ICatalogVersionReader` (**Catalog**) — verifies `CourseVersionId` is `Published`.
  - `IPeopleInstructorChecker` (**People**) — verifies `InstructorPersonId` has an active `InstructorProfile`.

---

## 4. Application Use Cases & API Routes (10 Use Cases)

| HTTP Endpoint | CQRS Request | Permission / Policy | Idempotency |
|---|---|---|---|
| `GET /api/v1/public/academies/{academyId}/offerings` | `ListPublicOfferingsQuery` | `AllowAnonymous` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/branch-availabilities` | `RequestBranchAvailabilityCommand` | `offerings.offerings.manage` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/branch-availabilities/{availabilityId}/approve` | `ApproveBranchAvailabilityCommand` | `offerings.availability.approve` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/offerings` | `CreateCourseOfferingCommand` | `offerings.offerings.manage` | `Academy` (`offerings.offerings.create`) |
| `GET /api/v1/academy/offerings/academies/{academyId}/offerings` | `ListCourseOfferingsQuery` | `offerings.offerings.read` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/offerings/{offeringId}/publish` | `PublishCourseOfferingCommand` | `offerings.offerings.publish` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/offerings/{offeringId}/instructors` | `AssignOfferingInstructorCommand` | `offerings.offerings.manage` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/offerings/{offeringId}/cohorts` | `CreateCohortCommand` | `offerings.cohorts.manage` | `Academy` (`offerings.cohorts.create`) |
| `POST /api/v1/academy/offerings/academies/{academyId}/cohorts/{cohortId}/publish` | `PublishCohortCommand` | `offerings.offerings.publish` | — |
| `POST /api/v1/academy/offerings/academies/{academyId}/cohorts/{cohortId}/sessions` | `ScheduleCohortSessionCommand` | `offerings.cohorts.manage` | — |

---

## 5. Persistence & Migrations

- **DbContext:** `OfferingsDbContext` (`offerings` schema, per-request `IAcademyDatabaseResolver`, snake_case naming, `AuditingSaveChangesInterceptor`).
- **Tables:** `branch_course_availabilities`, `course_offerings`, `cohorts`, `offering_instructor_assignments`, `scheduled_sessions`, `outbox_messages`, `inbox_messages`, `idempotency_records`.
- **Initial Migration:** `src/Offerings/Cohesio.Offerings.Infrastructure/Persistence/Migrations/20261230112347_InitialOfferings.cs`.
