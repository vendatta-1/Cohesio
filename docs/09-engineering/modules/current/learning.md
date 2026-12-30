# Learning & Enrollment Module — Engineering, Architecture & Domain Implementation Guide

**Document ID:** COH-ENG-MOD-LEARNING  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Plane / Database:** Academy Data Plane (per-Academy DB routed via `IAcademyDatabaseResolver`, schema `learning`)  
**Related ADRs:** ADR-0001, ADR-0006, ADR-0013

---

## 1. Architecture & Project Structure

| Project | Layer | Responsibility |
|---|---|---|
| `src/Learning/Cohesio.Learning.Domain` | Domain | Aggregates (`Enrollment`, `LessonProgress`), `EnrollmentStatus`, `LessonProgressStatus`, `LearningPermissionCatalog` |
| `src/Learning/Cohesio.Learning.Application` | Application | 6 MediatR CQRS Commands/Queries, FluentValidation validators, DTOs, `ILearningRepository`, `ILearningUnitOfWork`, `LearningErrors` |
| `src/Learning/Cohesio.Learning.Infrastructure` | Infrastructure | `LearningDbContext` (`learning` schema, `IAcademyDatabaseResolver`), `LearningRepository`, `LearningUnitOfWork`, EF Migrations |
| `src/Learning/Cohesio.Learning.Presentation` | Presentation | `LearningEndpoints` — thin Minimal API routes dispatching strictly via `[FromServices] ISender` |

### Dedicated Test Projects (`tests/Learning/`)
- `Cohesio.Learning.Domain.Tests` — Progress percentage recalculation, auto-completion at 100%, post-withdrawal mutation blocking.
- `Cohesio.Learning.Application.Tests` — Seat capacity ceiling enforcement, unknown-lesson rejection against pinned `CourseVersionId`.
- `Cohesio.Learning.Infrastructure.Tests` — `LearningDbContext` schema/entity mapping, active enrollment counting & seat release on withdraw.
- `Cohesio.Learning.Presentation.Tests` — Verifies all 6 learner & roster routes.
- `Cohesio.Learning.Architecture.Tests` — Enforces Clean Architecture layer boundaries.

---

## 2. Domain Models & Invariants

| Entity | Key Properties | Core Business Invariants |
|---|---|---|
| **`Enrollment`** | `Id`, `AcademyId`, `BranchId`, `AcademyAccountId`, `PersonId`, `CourseOfferingId`, `CohortId`, `CourseId`, `CourseVersionId`, `Status`, `ProgressPercentage`, `EnrolledAtUtc`, `CompletedAtUtc`, `WithdrawnAtUtc` | Pinned to Cohort's `CourseVersionId`; no duplicate active enrollments per `(AcademyId, CohortId, AcademyAccountId)`; enforces Cohort `CapacityLimit`; auto-completes (`Status = Completed`, `CompletedAtUtc`) when all lessons in the pinned version are completed; `Withdraw()` frees seat and blocks subsequent progress writes. |
| **`LessonProgress`** | `Id`, `AcademyId`, `EnrollmentId`, `LessonId`, `Status`, `LastPositionSeconds`, `CompletedAtUtc` | Unique on `(EnrollmentId, LessonId)`; validated against `ICatalogVersionReader.GetLessonIdsForVersionAsync(...)` so learners cannot record progress on lessons outside their pinned CourseVersion. |

---

## 3. Cross-Module Contracts

- **Consumes:**
  - `IOfferingCohortReader` (**Offerings**) — checks Cohort existence, `IsOpenForEnrollment`, `CapacityLimit`, and pinned `CourseVersionId`.
  - `ICatalogVersionReader` (**Catalog**) — fetches ordered lesson IDs for the enrollment's pinned `CourseVersionId`.

---

## 4. Application Use Cases & API Routes (6 Use Cases)

Base path: `/api/v1/academy/learning/academies/{academyId:guid}`

| HTTP Endpoint | CQRS Request | Permission / Policy | Idempotency |
|---|---|---|---|
| `POST /enrollments` | `EnrollInCohortCommand` | Authenticated Academy actor | `Academy` (`learning.enrollments.create`) |
| `GET /my-enrollments` | `ListMyEnrollmentsQuery` | Authenticated Academy actor | — |
| `GET /enrollments/{enrollmentId}/progress` | `GetEnrollmentProgressQuery` | Authenticated Academy actor (owner check) | — |
| `PUT /enrollments/{enrollmentId}/lessons/{lessonId}/progress` | `UpdateLessonProgressCommand` | Authenticated Academy actor (owner check) | — |
| `POST /enrollments/{enrollmentId}/withdraw` | `WithdrawEnrollmentCommand` | Authenticated Academy actor (owner check) | — |
| `GET /cohorts/{cohortId}/roster` | `GetCohortRosterQuery` | `learning.enrollments.read` | — |

---

## 5. Persistence & Migrations

- **DbContext:** `LearningDbContext` (`learning` schema, per-request `IAcademyDatabaseResolver`, snake_case naming, `AuditingSaveChangesInterceptor`).
- **Tables:** `enrollments`, `lesson_progress`, `outbox_messages`, `inbox_messages`, `idempotency_records`.
- **Initial Migration:** `src/Learning/Cohesio.Learning.Infrastructure/Persistence/Migrations/20261230112401_InitialLearning.cs`.
