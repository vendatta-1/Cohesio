# Catalog & Curriculum Module — Engineering, Architecture & Domain Implementation Guide

**Document ID:** COH-ENG-MOD-CATALOG  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Plane / Database:** Academy Data Plane (per-Academy DB routed via `IAcademyDatabaseResolver`, schema `catalog`)  
**Related ADRs:** ADR-0001, ADR-0006, ADR-0013

---

## 1. Architecture & Project Structure

| Project | Layer | Responsibility |
|---|---|---|
| `src/Catalog/Cohesio.Catalog.Domain` | Domain | Aggregates/entities (`CourseCategory`, `Course`, `CourseVersion`, `LearningOutcome`, `CurriculumSection`, `CurriculumLesson`, `ContentBlock`), enums, `CatalogPermissionCatalog` |
| `src/Catalog/Cohesio.Catalog.Application` | Application | 11 MediatR CQRS Commands/Queries, FluentValidation validators, DTOs, `ICatalogRepository`, `ICatalogUnitOfWork`, `CatalogErrors` |
| `src/Catalog/Cohesio.Catalog.Infrastructure` | Infrastructure | `CatalogDbContext` (`catalog` schema, `IAcademyDatabaseResolver`), `CatalogRepository`, `CatalogUnitOfWork`, `CatalogVersionReader`, EF Migrations |
| `src/Catalog/Cohesio.Catalog.Presentation` | Presentation | `CatalogEndpoints` — thin Minimal API routes dispatching strictly via `[FromServices] ISender` |

### Dedicated Test Projects (`tests/Catalog/`)
- `Cohesio.Catalog.Domain.Tests` — Empty draft publish rejection, post-publish immutability, Course promotion.
- `Cohesio.Catalog.Application.Tests` — Slug validation, full authoring → publish → immutability → sequential v2 draft workflow.
- `Cohesio.Catalog.Infrastructure.Tests` — `CatalogDbContext` schema/entity mapping & `CatalogVersionReader` ordered lesson projection.
- `Cohesio.Catalog.Presentation.Tests` — Verifies all 11 public storefront and staff authoring routes.
- `Cohesio.Catalog.Architecture.Tests` — Enforces Clean Architecture layer boundaries.

---

## 2. Domain Models & Invariants

Catalog strictly enforces **published syllabus immutability** so running Cohorts and active learner Enrollments pinned to a `CourseVersionId` never experience silent syllabus drift.

| Entity | Key Properties | Core Business Invariants |
|---|---|---|
| **`CourseCategory`** | `Id`, `AcademyId`, `Name`, `Slug`, `Description`, `ParentCategoryId`, `SortOrder`, `IsActive` | `(AcademyId, Slug)` unique; supports hierarchical taxonomy via `ParentCategoryId`. |
| **`Course`** | `Id`, `AcademyId`, `Title`, `Slug`, `Summary`, `Description`, `ThumbnailUrl`, `CategoryId`, `DifficultyLevel`, `LanguageCode`, `Visibility`, `Status`, `ActivePublishedVersionId`, `ConcurrencyVersion` | `(AcademyId, Slug)` unique; starts `Draft` alongside an initial Draft v1; `MarkPublished(versionId)` promotes active version; `Archive()` prevents new offerings while preserving history. |
| **`CourseVersion`** | `Id`, `AcademyId`, `CourseId`, `VersionNumber`, `Status`, `ChangeSummary`, `PublishedAtUtc` | `(CourseId, VersionNumber)` unique; requires `>= 1` section and `>= 1` lesson to `Publish(...)`; immutable once `Published` or `Archived`. |
| **`LearningOutcome`** | `Id`, `AcademyId`, `CourseVersionId`, `Statement`, `SortOrder` | Ordered outcomes scoped to a `CourseVersion`. |
| **`CurriculumSection`** | `Id`, `AcademyId`, `CourseVersionId`, `Title`, `Summary`, `SortOrder` | Ordered syllabus sections inside a `CourseVersion`. |
| **`CurriculumLesson`** | `Id`, `AcademyId`, `CourseVersionId`, `SectionId`, `Title`, `Summary`, `EstimatedDurationMinutes`, `IsPreviewable`, `SortOrder` | Ordered lessons inside a section; `IsPreviewable` controls whether content blocks are exposed on public storefront queries. |
| **`ContentBlock`** | `Id`, `AcademyId`, `LessonId`, `BlockType`, `Title`, `TextContent`, `MediaUrl`, `SortOrder` | Typed blocks (`RichText`, `Video`, `Document`, `ExternalLink`, `DownloadableAsset`). |

---

## 3. Cross-Module Contracts

- **Provides:** `ICatalogVersionReader` (`CatalogVersionReader`) — consumed by:
  - **Offerings** (`IsPublishedVersionAsync`) to guarantee every `CourseOffering` pins to a genuinely `Published` version.
  - **Learning** (`GetLessonIdsForVersionAsync`) to validate lesson progress updates and compute completion percentages.

---

## 4. Application Use Cases & API Routes (11 Use Cases)

| HTTP Endpoint | CQRS Request | Permission / Policy | Idempotency |
|---|---|---|---|
| `GET /api/v1/public/academies/{academyId}/courses` | `ListPublicCoursesQuery` | `AllowAnonymous` | — |
| `GET /api/v1/public/academies/{academyId}/courses/{slug}` | `GetPublicCourseDetailQuery` | `AllowAnonymous` | — |
| `POST /api/v1/academy/catalog/academies/{academyId}/categories` | `CreateCategoryCommand` | `catalog.categories.manage` | — |
| `GET /api/v1/academy/catalog/academies/{academyId}/categories` | `ListCategoriesQuery` | `catalog.courses.read` | — |
| `POST /api/v1/academy/catalog/academies/{academyId}/courses` | `CreateCourseCommand` | `catalog.courses.manage` | `Academy` (`catalog.courses.create`) |
| `GET /api/v1/academy/catalog/academies/{academyId}/courses` | `ListCoursesQuery` | `catalog.courses.read` | — |
| `GET /api/v1/academy/catalog/academies/{academyId}/courses/{courseId}` | `GetCourseByIdQuery` | `catalog.courses.read` | — |
| `POST /api/v1/academy/catalog/academies/{academyId}/courses/{courseId}/versions` | `CreateCourseDraftVersionCommand` | `catalog.courses.manage` | — |
| `PUT /api/v1/academy/catalog/academies/{academyId}/courses/{courseId}/versions/{versionId}/curriculum` | `UpdateDraftCurriculumCommand` | `catalog.courses.manage` | — |
| `POST /api/v1/academy/catalog/academies/{academyId}/courses/{courseId}/versions/{versionId}/publish` | `PublishCourseVersionCommand` | `catalog.courses.publish` | — |
| `POST /api/v1/academy/catalog/academies/{academyId}/courses/{courseId}/archive` | `ArchiveCourseCommand` | `catalog.courses.manage` | — |

---

## 5. Persistence & Migrations

- **DbContext:** `CatalogDbContext` (`catalog` schema, per-request `IAcademyDatabaseResolver`, snake_case naming, `AuditingSaveChangesInterceptor`).
- **Tables:** `course_categories`, `courses`, `course_versions`, `learning_outcomes`, `curriculum_sections`, `curriculum_lessons`, `content_blocks`, `outbox_messages`, `inbox_messages`, `idempotency_records`.
- **Initial Migration:** `src/Catalog/Cohesio.Catalog.Infrastructure/Persistence/Migrations/20261230112331_InitialCatalog.cs`.
