# Implemented Business Modules Application Use Cases & Workflows

**Document ID:** COH-APP-MODULES-WORKFLOWS  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Total Implemented Use Cases:** **51 MediatR CQRS Commands & Queries** across 6 standalone modules  
**Companion Document:** [Implemented IAM Application Use Cases](iam-application-workflows.md) (116 IAM use cases)

---

## 1. Cross-Cutting MediatR Pipeline

All 6 business modules' Application assemblies are registered in `Cohesio.Api/Program.cs` alongside `Cohesio.IAM.Application` via `AddBuildingBlocksApplication(...)`, guaranteeing that every Command and Query executes through:
1. `LoggingBehavior` — structured Serilog entry/exit & correlation logging.
2. `PerformanceBehavior` — latency threshold monitoring.
3. `ValidationBehavior` — automatic FluentValidation execution returning `Result.Failure` (`400 Bad Request` RFC 7807) before any handler runs.

All handlers inject `IClock` (UTC-only timestamps), `ICurrentActor` (authenticated `ActorReference`), `I<Module>Repository`, and `I<Module>UnitOfWork` (dispatches domain events transactionally).

---

## 2. Tenancy Use Cases (10)

| # | Use Case | Type | Validator | Key Rules & Cross-Module Calls |
|---|---|---|---|---|
| 1 | `ResolveAcademyByHostnameQuery` | Query | — | Normalizes hostname; returns `AcademyId`, `TenantId`, `DisplayName` for active Academy. |
| 2 | `CreateTenantCommand` | Command | `CreateTenantCommandValidator` | Rejects duplicate `NormalizedName` (`Tenancy.TenantNameExists`). |
| 3 | `ListTenantsQuery` | Query | — | Lists Tenants ordered by name. |
| 4 | `SuspendTenantCommand` | Command | — | Requires `Active` status; transitions to `Suspended`. |
| 5 | `ReactivateTenantCommand` | Command | — | Requires `Suspended` status; transitions to `Active`. |
| 6 | `CreateAcademyCommand` | Command | `CreateAcademyCommandValidator` | Calls `ITenantEntitlementChecker.CanCreateAcademyAsync`; creates `Academy`, `AcademyDatabaseRegistration`, and optional primary `AcademyDomain`. |
| 7 | `ListAcademiesQuery` | Query | — | Lists Academies scoped to caller's `TenantId`. |
| 8 | `CreateBranchCommand` | Command | `CreateBranchCommandValidator` | Calls `ITenantEntitlementChecker.CanCreateBranchAsync`; rejects duplicate `(AcademyId, Code)`. |
| 9 | `ListBranchesQuery` | Query | — | Lists Branches scoped to `AcademyId`. |
| 10 | `RegisterAcademyDomainCommand` | Command | `RegisterAcademyDomainCommandValidator` | Enforces globally unique `NormalizedHostname`. |

---

## 3. Subscription & Billing Use Cases (7)

| # | Use Case | Type | Validator | Key Rules & Cross-Module Calls |
|---|---|---|---|---|
| 11 | `ListPublicPlansQuery` | Query | — | Returns active commercial Plans with their current published `PlanVersion` pricing & limits. |
| 12 | `CreatePlanCommand` | Command | `CreatePlanCommandValidator` | Creates `Plan` + initial v1 `PlanVersion`; rejects duplicate plan `Code`. |
| 13 | `PublishPlanVersionCommand` | Command | `PublishPlanVersionCommandValidator` | Retires prior `IsCurrent` version and creates next sequential immutable `PlanVersion`. |
| 14 | `GetTenantSubscriptionQuery` | Query | — | Returns Tenant's active `Subscription` joined with its `PlanVersion` entitlements. |
| 15 | `SubscribeTenantCommand` | Command | `SubscribeTenantCommandValidator` | Creates or upgrades Tenant `Subscription` and emits an `Unpaid` `BillingRecord`. |
| 16 | `ListTenantInvoicesQuery` | Query | — | Lists `BillingRecord` invoices for caller's `TenantId`. |
| 17 | `RecordPaymentCommand` | Command | `RecordPaymentCommandValidator` | Creates provider-independent `Payment` and marks the matching `BillingRecord` `Paid`. |

---

## 4. People Use Cases (7)

| # | Use Case | Type | Validator | Key Rules & Cross-Module Calls |
|---|---|---|---|---|
| 18 | `GetMyAcademyProfileQuery` | Query | — | Resolves active `PersonAccountAssociation` for caller's `ActorId` + linked `Person`, `StudentProfile`, and `InstructorProfile`. |
| 19 | `UpsertMyAcademyProfileCommand` | Command | `UpsertMyAcademyProfileCommandValidator` | Idempotently creates `Person` + 1:1 `PersonAccountAssociation` on first call, updates on subsequent calls, and upserts optional `StudentProfile`. |
| 20 | `CreatePersonCommand` | Command | `CreatePersonCommandValidator` | Creates Academy-scoped `Person` record for staff/admin workflows. |
| 21 | `ListPersonsQuery` | Query | — | Lists all `Person` records within `AcademyId`. |
| 22 | `UpsertStudentProfileCommand` | Command | — | Creates or updates 1:1 `StudentProfile` for `PersonId`. |
| 23 | `UpsertInstructorProfileCommand` | Command | — | Creates or updates 1:1 `InstructorProfile` (enables assignment in Offerings). |
| 24 | `LinkPersonToAccountCommand` | Command | `LinkPersonToAccountCommandValidator` | Enforces strict 1:1 association uniqueness on both `PersonId` and `AcademyAccountId` (`People.AssociationConflict`). |

---

## 5. Catalog & Curriculum Use Cases (11)

| # | Use Case | Type | Validator | Key Rules & Cross-Module Calls |
|---|---|---|---|---|
| 25 | `ListPublicCoursesQuery` | Query | — | Returns only `Published` + `Public` courses for storefront browsing. |
| 26 | `GetPublicCourseDetailQuery` | Query | — | Returns active published course detail, outcomes, ordered sections/lessons, and content blocks only for `IsPreviewable` lessons. |
| 27 | `CreateCategoryCommand` | Command | `CreateCategoryCommandValidator` | Enforces unique `(AcademyId, Slug)` with lowercase slug regex. |
| 28 | `ListCategoriesQuery` | Query | — | Lists active `CourseCategory` records ordered by `SortOrder`. |
| 29 | `CreateCourseCommand` | Command | `CreateCourseCommandValidator` | Creates `Course` + initial v1 Draft `CourseVersion`; enforces unique `(AcademyId, Slug)`. |
| 30 | `ListCoursesQuery` | Query | — | Staff listing of all courses (Draft, Published, Archived). |
| 31 | `GetCourseByIdQuery` | Query | — | Returns course metadata + descending version history (`CourseDetailDto`). |
| 32 | `CreateCourseDraftVersionCommand` | Command | — | Allocates next sequential `VersionNumber` in `Draft` status. |
| 33 | `UpdateDraftCurriculumCommand` | Command | `UpdateDraftCurriculumCommandValidator` | Rejects mutation on `Published`/`Archived` versions (`Catalog.VersionImmutable`); atomically replaces outcomes, sections, lessons & content blocks on Draft versions. |
| 34 | `PublishCourseVersionCommand` | Command | — | Requires `>= 1` section and `>= 1` lesson (`Catalog.VersionEmptyForPublish`); seals version and promotes `Course.ActivePublishedVersionId`. |
| 35 | `ArchiveCourseCommand` | Command | — | Archives Course while preserving historical versions for existing cohorts. |

---

## 6. Course Offerings & Delivery Use Cases (10)

| # | Use Case | Type | Validator | Key Rules & Cross-Module Calls |
|---|---|---|---|---|
| 36 | `ListPublicOfferingsQuery` | Query | — | Returns `Published` offerings with their `Published` enrollable cohorts. |
| 37 | `RequestBranchAvailabilityCommand` | Command | `RequestBranchAvailabilityCommandValidator` | Validates `BranchId` via `IAcademyBranchValidator`; prevents duplicate `(AcademyId, BranchId, CourseId)`. |
| 38 | `ApproveBranchAvailabilityCommand` | Command | — | Transitions pending `BranchCourseAvailability` to `Approved`. |
| 39 | `CreateCourseOfferingCommand` | Command | `CreateCourseOfferingCommandValidator` | Enforces 3 cross-module gates: `IAcademyBranchValidator`, `IsBranchApprovedForCourseAsync`, and `ICatalogVersionReader.IsPublishedVersionAsync`. |
| 40 | `ListCourseOfferingsQuery` | Query | — | Lists offerings in `AcademyId`, optionally filtered by `BranchId`. |
| 41 | `PublishCourseOfferingCommand` | Command | — | Transitions Draft offering to `Published`. |
| 42 | `AssignOfferingInstructorCommand` | Command | `AssignOfferingInstructorCommandValidator` | Verifies active instructor via `IPeopleInstructorChecker.HasActiveInstructorProfileAsync`; blocks duplicate assignment. |
| 43 | `CreateCohortCommand` | Command | `CreateCohortCommandValidator` | Creates Draft Cohort inheriting Offering `BranchId` and fallback `CapacityLimit`; validates `EndsAtUtc > StartsAtUtc`. |
| 44 | `PublishCohortCommand` | Command | — | Opens Draft Cohort for learner enrollment. |
| 45 | `ScheduleCohortSessionCommand` | Command | `ScheduleCohortSessionCommandValidator` | Schedules live/in-person session (`EndsAtUtc > StartsAtUtc`). |

---

## 7. Learning & Enrollment Use Cases (6)

| # | Use Case | Type | Validator | Key Rules & Cross-Module Calls |
|---|---|---|---|---|
| 46 | `EnrollInCohortCommand` | Command | `EnrollInCohortCommandValidator` | Calls `IOfferingCohortReader.GetCohortAsync`; verifies Cohort openness, blocks duplicate active enrollment, and enforces `CapacityLimit`. |
| 47 | `ListMyEnrollmentsQuery` | Query | — | Lists all enrollments owned by caller's `AcademyAccountId`. |
| 48 | `GetEnrollmentProgressQuery` | Query | — | Enforces owner check; joins `ICatalogVersionReader.GetLessonIdsForVersionAsync` with saved `LessonProgress` rows. |
| 49 | `UpdateLessonProgressCommand` | Command | `UpdateLessonProgressCommandValidator` | Enforces owner check, rejects `Withdrawn` enrollments, verifies `LessonId` belongs to pinned `CourseVersionId`, recomputes `ProgressPercentage`, and auto-completes at `100%`. |
| 50 | `WithdrawEnrollmentCommand` | Command | — | Enforces owner check; marks enrollment `Withdrawn` and releases Cohort seat. |
| 51 | `GetCohortRosterQuery` | Query | — | Staff/instructor roster of all enrollments inside a Cohort. |
