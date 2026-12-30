# People Module — Engineering, Architecture & Domain Implementation Guide

**Document ID:** COH-ENG-MOD-PEOPLE  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Plane / Database:** Academy Data Plane (per-Academy DB routed via `IAcademyDatabaseResolver`, schema `people`)  
**Related ADRs:** ADR-0001, ADR-0008, ADR-0009, ADR-0010, ADR-0013

---

## 1. Architecture & Project Structure

| Project | Layer | Responsibility |
|---|---|---|
| `src/People/Cohesio.People.Domain` | Domain | Aggregates (`Person`, `PersonAccountAssociation`, `StudentProfile`, `InstructorProfile`), `PersonStatus`, `PeoplePermissionCatalog` |
| `src/People/Cohesio.People.Application` | Application | 7 MediatR CQRS Commands/Queries, FluentValidation validators, DTOs, `IPeopleRepository`, `IPeopleUnitOfWork`, `PeopleErrors` |
| `src/People/Cohesio.People.Infrastructure` | Infrastructure | `PeopleDbContext` (`people` schema, per-request `IAcademyDatabaseResolver`), `PeopleRepository`, `PeopleUnitOfWork`, `PeopleInstructorChecker`, EF Migrations |
| `src/People/Cohesio.People.Presentation` | Presentation | `PeopleEndpoints` — thin Minimal API routes dispatching strictly via `[FromServices] ISender` |

### Dedicated Test Projects (`tests/People/`)
- `Cohesio.People.Domain.Tests` — Email normalization, optimistic concurrency updates, association invariants.
- `Cohesio.People.Application.Tests` — Validator rules, self-service `/me` onboarding + 1:1 duplicate association conflict rejection.
- `Cohesio.People.Infrastructure.Tests` — `PeopleDbContext` schema/entity mapping & `PeopleInstructorChecker`.
- `Cohesio.People.Presentation.Tests` — Verifies all 7 Academy People routes.
- `Cohesio.People.Architecture.Tests` — Enforces Clean Architecture layer boundaries.

---

## 2. Domain Models & Invariants

People strictly separates human identity (`Person`) from IAM authentication (`AcademyAccountId`) via an explicit 1:1 `PersonAccountAssociation` (ADR-0008 / ADR-0010).

| Entity | Key Properties | Core Business Invariants |
|---|---|---|
| **`Person`** | `Id`, `AcademyId`, `FirstName`, `LastName`, `Email`, `Phone`, `AvatarUrl`, `Status`, `ConcurrencyVersion` | Academy-scoped; trims names & lowercases `Email`; increments `ConcurrencyVersion` on detail updates. |
| **`PersonAccountAssociation`** | `Id`, `AcademyId`, `PersonId`, `AcademyAccountId`, `AssociatedAtUtc`, `IsActive` | Strict 1:1 uniqueness per Academy on both `(AcademyId, PersonId)` and `(AcademyId, AcademyAccountId)`. |
| **`StudentProfile`** | `Id`, `AcademyId`, `PersonId`, `EducationLevel`, `Bio`, `IsActive` | At most one `StudentProfile` per `PersonId` (unique index). |
| **`InstructorProfile`** | `Id`, `AcademyId`, `PersonId`, `Headline`, `Biography`, `Qualifications`, `AreasOfExpertise`, `IsActive` | At most one `InstructorProfile` per `PersonId` (unique index); active profile required before assignment in Offerings. |

---

## 3. Cross-Module Contracts

- **Provides:** `IPeopleInstructorChecker` (`PeopleInstructorChecker`) — consumed by **Offerings** to verify `HasActiveInstructorProfileAsync(academyId, personId)` before assigning an instructor to a `CourseOffering`.

---

## 4. Application Use Cases & API Routes (7 Use Cases)

Base path: `/api/v1/academy/people/academies/{academyId:guid}`

| HTTP Endpoint | CQRS Request | Permission / Policy | Idempotency |
|---|---|---|---|
| `GET /me` | `GetMyAcademyProfileQuery` | Authenticated Academy actor | — |
| `PUT /me` | `UpsertMyAcademyProfileCommand` | Authenticated Academy actor | — |
| `POST /persons` | `CreatePersonCommand` | `people.persons.manage` | `Academy` (`people.persons.create`) |
| `GET /persons` | `ListPersonsQuery` | `people.persons.read` | — |
| `PUT /persons/{personId}/student-profile` | `UpsertStudentProfileCommand` | `people.profiles.manage` | — |
| `PUT /persons/{personId}/instructor-profile` | `UpsertInstructorProfileCommand` | `people.profiles.manage` | — |
| `POST /persons/{personId}/link-account` | `LinkPersonToAccountCommand` | `people.persons.manage` | — |

---

## 5. Persistence & Migrations

- **DbContext:** `PeopleDbContext` (`people` schema, per-request `IAcademyDatabaseResolver`, snake_case naming, `AuditingSaveChangesInterceptor`).
- **Tables:** `persons`, `person_account_associations`, `student_profiles`, `instructor_profiles`, `outbox_messages`, `inbox_messages`, `idempotency_records`.
- **Initial Migration:** `src/People/Cohesio.People.Infrastructure/Persistence/Migrations/20261230112316_InitialPeople.cs`.
