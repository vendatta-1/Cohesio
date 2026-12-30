# Cohesio Complete Business Logic, Module Relationships & Frontend Integration Handbook

**Document ID:** COH-ARCH-SYSTEM-HANDBOOK  
**Version:** 1.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Audience:** Backend Engineers, React / Frontend Engineers, QA & API Integrators  
**Companion Assets:**
- Postman Collection (v2.1): [docs/07-api/postman/Cohesio.postman_collection.json](../07-api/postman/Cohesio.postman_collection.json)
- Postman Local Environment: [docs/07-api/postman/Cohesio.Local.postman_environment.json](../07-api/postman/Cohesio.Local.postman_environment.json)
- Interactive OpenAPI / Scalar UI: `http://localhost:5080/scalar/v1`

---

## 1. Executive Summary: How Cohesio Works

Cohesio is a **multi-tenant, multi-academy SaaS Learning Management System (LMS)** engineered as a **Modular Monolith** in .NET 10. It strictly separates **organizational & commercial SaaS operations (Control Plane)** from **per-Academy educational delivery (Academy Data Plane)** across **7 standalone 4-layer Clean Architecture modules**, **9 isolated EF Core `DbContext`s**, and **87 PostgreSQL tables**.

### The Core Organizational Hierarchy

```text
Cohesio Platform (Platform Operators)
 └── Tenant (Customer Organization — owns commercial Subscription & Invoices)
      └── Academy (Dedicated LMS environment — isolated Data Plane database + custom domain/subdomain)
           ├── Branch (Campus / Delivery Unit — governs where Courses can be offered)
           ├── Academy Accounts & Memberships (IAM — authentication, roles, permissions, sessions)
           ├── People (Human Profiles — 1:1 linked to AcademyAccountId, StudentProfile, InstructorProfile)
           ├── Catalog & Curriculum (Courses → immutable Published CourseVersions → Sections → Lessons → Blocks)
           ├── Course Offerings & Delivery (Branch Approval → Offering pinned to CourseVersion → Cohorts → Sessions)
           └── Learning & Enrollment (Learner Enrollments pinned to Cohort/CourseVersion → LessonProgress → 100% Auto-Complete)
```

---

## 2. How All 7 Modules Relate (Zero Direct Coupling)

No business module ever references another module's `Domain` or `Infrastructure` project or executes cross-schema SQL joins. Modules communicate **exclusively** through **5 read-only contracts** defined in `Cohesio.BuildingBlocks.Application` (and `IAcademyBranchValidator` in `Cohesio.IAM.Application`):

```mermaid
flowchart LR
    subgraph ControlPlane["Control Plane DB (cohesio_control_plane)"]
        PIAM["Platform IAM\n(platform_iam)"]
        TIAM["Tenant IAM\n(tenant_iam)"]
        TEN["Tenancy\n(tenancy)"]
        BILL["Billing\n(billing)"]
    end

    subgraph DataPlane["Academy Data Plane DB (cohesio_academy_*)"]
        AIAM["Academy IAM\n(academy_iam)"]
        PPL["People\n(people)"]
        CAT["Catalog\n(catalog)"]
        OFF["Offerings\n(offerings)"]
        LRN["Learning\n(learning)"]
    end

    TEN -->|"ITenantEntitlementChecker\n(MaxAcademies, MaxBranches)"| BILL
    AIAM -->|"IAcademyBranchValidator"| TEN
    OFF -->|"IAcademyBranchValidator"| TEN
    OFF -->|"ICatalogVersionReader\n(IsPublishedVersion)"| CAT
    OFF -->|"IPeopleInstructorChecker\n(HasActiveInstructorProfile)"| PPL
    LRN -->|"IOfferingCohortReader\n(Open? Capacity? CourseVersionId?)"| OFF
    LRN -->|"ICatalogVersionReader\n(Ordered LessonIds)"| CAT
```

### Cross-Module Contract Matrix

| Contract Interface | Implemented By | Consumed By | Business Rule Enforced |
|---|---|---|---|
| `ITenantEntitlementChecker` | **Billing** (`TenantEntitlementChecker`) | **Tenancy** | Blocks creating a new `Academy` or `Branch` when the Tenant's active `PlanVersion` (`MaxAcademies` / `MaxBranchesPerAcademy`) is reached. |
| `IAcademyBranchValidator` | **Tenancy** (`TenancyAcademyBranchValidator`) | **IAM**, **Offerings** | Guarantees a `BranchId` belongs to `AcademyId` and is not `Archived` before assigning branch-scoped roles or offering courses. |
| `IPeopleInstructorChecker` | **People** (`PeopleInstructorChecker`) | **Offerings** | Guarantees a `PersonId` holds an active `InstructorProfile` inside the same Academy before being assigned to teach a `CourseOffering`. |
| `ICatalogVersionReader` | **Catalog** (`CatalogVersionReader`) | **Offerings**, **Learning** | Ensures every `CourseOffering` pins to a genuinely `Published` `CourseVersionId`, and validates lesson IDs + total lesson counts during progress calculation. |
| `IOfferingCohortReader` | **Offerings** (`OfferingCohortReader`) | **Learning** | Supplies `EnrollableCohortSnapshot` (is Cohort + Offering published, capacity limit, branch, pinned `CourseVersionId`) during learner enrollment. |

---

## 3. Complete End-to-End Business Lifecycle

This sequence shows how every role interacts with Cohesio from initial platform onboarding to a student completing a course:

```mermaid
sequenceDiagram
    autonumber
    actor Platform as Platform Operator
    actor Tenant as Tenant Admin
    actor Staff as Academy Staff
    actor Learner as Student (React SPA)
    participant API as Cohesio API

    Note over Platform,API: Phase 1 — Commercial Setup & Customer Onboarding (Control Plane)
    Platform->>API: POST /api/platform/v1/auth/sign-in
    Platform->>API: POST /api/platform/v1/billing/plans (Create Plan + v1)
    Platform->>API: POST /api/platform/v1/tenants (Create Customer Tenant)

    Note over Tenant,API: Phase 2 — Subscription & Academy Provisioning (Control Plane)
    Tenant->>API: POST /api/v1/tenant-iam/auth/sign-in
    Tenant->>API: POST /api/v1/tenant/billing/subscribe (Activates Subscription + Unpaid BillingRecord)
    Tenant->>API: POST /api/v1/tenant/billing/payments (Records Payment -> Marks Invoice Paid)
    Tenant->>API: POST /api/v1/tenant/academies (Checks MaxAcademies -> Creates Academy + DB Reg + Domain)
    Tenant->>API: POST /api/v1/tenant/academies/{academyId}/branches (Checks MaxBranches)

    Note over Staff,API: Phase 3 — People, Syllabus Authoring & Cohort Launch (Academy Data Plane)
    Staff->>API: POST /api/v1/academy/iam/academies/{academyId}/auth/login
    Staff->>API: POST .../people/.../persons + PUT .../instructor-profile
    Staff->>API: POST .../catalog/.../courses (Creates Course + Draft v1)
    Staff->>API: PUT .../courses/{id}/versions/{v1}/curriculum (Sections, Lessons, ContentBlocks)
    Staff->>API: POST .../courses/{id}/versions/{v1}/publish (Seals v1 Immutable)
    Staff->>API: POST .../offerings/.../branch-availabilities (Approve Branch for Course)
    Staff->>API: POST .../offerings/.../offerings (Pins to Published CourseVersionId) + /publish
    Staff->>API: POST .../offerings/{id}/instructors (Checks IPeopleInstructorChecker)
    Staff->>API: POST .../offerings/{id}/cohorts + /publish + /sessions

    Note over Learner,API: Phase 4 — Storefront Discovery, Self-Service Onboarding & Learning
    Learner->>API: GET /api/v1/public/academies/resolve?hostname=demo.cohesio.local
    Learner->>API: GET /api/v1/public/academies/{academyId}/courses & /offerings
    Learner->>API: POST .../registration/students -> Verify Email (Mailpit) -> POST .../auth/login (Cookie)
    Learner->>API: PUT .../people/.../me (Auto-creates Person + 1:1 Account Link + StudentProfile)
    Learner->>API: POST .../learning/.../enrollments (Checks Open + Capacity + No Duplicate)
    Learner->>API: PUT .../enrollments/{id}/lessons/{lessonId}/progress (100% -> Auto-Completes Enrollment!)
```

---

## 4. Critical Business Rules & Invariants Every Developer Must Know

### 4.1 Strict 3-Context Identity Isolation (IAM)
- **Platform**, **Tenant**, and **Academy** have **three separate ASP.NET Core Identity user stores, separate JWT signing keys, separate issuers/audiences, separate refresh cookies, and separate authorization schemes**.
- A Platform JWT can **never** call an Academy endpoint, and an Academy JWT for Academy A can **never** read or mutate Academy B (checked by route `academyId` vs JWT `ContextId` claim).
- **Instant Revocation:** Every authenticated request checks `ITokenRevocationStore` (Redis) in `OnTokenValidated`. Sign-out, password reset/change, session revocation, suspension, or refresh-token replay revokes active access tokens **immediately** (no 15-minute delay).
- **Replay Attack Protection:** Refresh tokens rotate on every `/refresh` call. Presenting an already-rotated token revokes the entire session family and queues an Outbox `SecurityAlert` email.

### 4.2 Commercial vs. Organizational Separation (Tenancy & Billing)
- **Tenancy** owns `Tenant → Academy → Branch`, domains, and Data Plane DB registrations.
- **Billing** owns `Plan → immutable PlanVersion`, `Subscription`, `BillingRecord`, and provider-independent `Payment`.
- Updating a Plan's price never mutates an existing `PlanVersion`; instead, Platform Operators publish a new `PlanVersion` so active Tenant contracts stay auditable.

### 4.3 Person vs. Account Separation (People — ADR-0008 / ADR-0010)
- `AcademyAccount` (in `academy_iam`) is strictly for **authentication & RBAC**.
- `Person` (in `people`) represents the **human individual** and optionally carries a 1:1 `StudentProfile` and/or `InstructorProfile`.
- They are joined by a strict 1:1 `PersonAccountAssociation` per Academy (`PUT /me` automates this for self-registered learners on first login).

### 4.4 Immutable Syllabus Versioning (Catalog → Offerings → Learning — ADR-0006)
- A `Course` always starts with an editable `Draft` v1 `CourseVersion`.
- A version **cannot** be published unless it has at least **1 Section and 1 Lesson**.
- Once `Published`, a `CourseVersion` is **permanently immutable** (`409 Conflict` if edited). To update a course later, create Draft v2 (`POST .../versions`), edit it, and publish v2 — existing cohorts remain safely pinned to v1!
- Public storefront (`GET /api/v1/public/academies/{academyId}/courses/{slug}`) returns full syllabus titles, and **only exposes `ContentBlock` payloads for lessons marked `isPreviewable: true`**.

### 4.5 Multi-Gate Governance on Offerings & Enrollments
- Creating a `CourseOffering` enforces **three gates**: (1) Branch belongs to Academy, (2) Branch has `Approved` `BranchCourseAvailability` for that Course, (3) `CourseVersionId` is `Published`.
- Enrolling in a `Cohort` enforces **four gates**: (1) Cohort & parent Offering are both `Published`, (2) Learner has no active non-withdrawn enrollment in that Cohort, (3) Active enrollment count `< CapacityLimit`, (4) Enrollment pins the exact `CourseVersionId`.
- Updating lesson progress verifies `lessonId` belongs to the enrollment's pinned `CourseVersionId`, rejects updates on `Withdrawn` enrollments, recalculates `progressPercentage` (`0..100`), and automatically sets `status = Completed` + `completedAtUtc` at `100%`.

---

## 5. React / Frontend Engineering Playbook

### 5.1 Three Frontend Portals / Route Trees
You can serve all three experiences from one React SPA (or separate sub-apps) using distinct auth stores:

| Portal | Base API Prefix | Auth Cookie Name | Sign-In Endpoint |
|---|---|---|---|
| **Platform Admin Console** | `/api/platform/v1/...` | `cohesio_platform_rt` | `POST /api/platform/v1/auth/sign-in` |
| **Tenant Admin Console** | `/api/v1/tenant-iam/...`, `/api/v1/tenant/...` | `cohesio_tenant_rt` | `POST /api/v1/tenant-iam/auth/sign-in` |
| **Academy Storefront & LMS** | `/api/v1/public/...`, `/api/v1/academy/...` | `cohesio_academy_rt` | `POST /api/v1/academy/iam/academies/{academyId}/auth/login` |

### 5.2 Academy Bootstrap Flow on App Load
When the React Academy SPA boots on `https://demo.cohesio.local` (or `localhost:5173` with a dev hostname override):
1. Call `GET /api/v1/public/academies/resolve?hostname=demo.cohesio.local` (`AllowAnonymous`).
2. Cache `{ academyId, tenantId, displayName }` in app context — **every Academy API call uses this `academyId` in the URL**.
3. Attempt silent session restore by calling `POST /api/v1/academy/iam/academies/{academyId}/auth/refresh` with `credentials: 'include'` and header `X-Auth-Transport: cookie`.
   - If `200 OK`, store `tokens.accessToken` **in React memory only** (never `localStorage` or `sessionStorage`).
   - If `401 Unauthorized`, treat user as anonymous visitor (can still browse public storefront).

### 5.3 XSS-Safe Auth & Silent Refresh Pattern (TypeScript Example)
```ts
// Always send X-Auth-Transport: cookie + credentials: 'include' on login, MFA verify, and refresh!
export async function academyLogin(academyId: string, identifier: string, password: string) {
  const res = await fetch(`${API_BASE}/api/v1/academy/iam/academies/${academyId}/auth/login`, {
    method: 'POST',
    credentials: 'include',
    headers: {
      'Content-Type': 'application/json',
      'X-Auth-Transport': 'cookie',
    },
    body: JSON.stringify({ academyId, identifier, password }),
  });
  if (!res.ok) throw await res.json(); // RFC 7807 ProblemDetails
  const data = await res.json();
  // data.status === 0 (Authenticated) -> keep data.tokens.accessToken in memory!
  // data.tokens.refreshToken is intentionally "" because it lives in an HttpOnly; SameSite=Strict cookie.
  return data;
}
```

### 5.4 Retry-Safe Writes with `Idempotency-Key`
All money, provisioning, creation, and enrollment `POST` endpoints support the `Idempotency-Key` header (UUIDv4 generated per user click / form submission):
- Sending the same `Idempotency-Key` + identical JSON payload after a network drop returns the exact cached `2xx` response with header `Idempotency-Replayed: true`.
- Reusing the same `Idempotency-Key` with a **different** payload returns `409 Conflict` (`code: "Idempotency.KeyConflict"`).

### 5.5 Standard Error Handling (RFC 7807 `ProblemDetails`)
Every failed request (`400`, `401`, `403`, `404`, `409`, `429`, `500`) returns `application/problem+json`:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Cohort has reached its enrollment capacity limit of 25.",
  "code": "Learning.CohortAtCapacity",
  "errorCode": "Learning.CohortAtCapacity"
}
```
Read response header `X-Correlation-Id` on errors to trace the exact request in Seq (`http://localhost:5341`).

### 5.6 Exact JSON Enum Values (C# `System.Text.Json` Numeric Serialization)
Use these exact integer constants in TypeScript & Postman payloads:

| Enum Type | Values |
|---|---|
| `BillingInterval` | `1 = Monthly`, `2 = Yearly` |
| `AcademyDomainType` | `1 = PlatformManagedSubdomain`, `2 = CustomDomain` |
| `CourseDifficultyLevel` | `0 = Beginner`, `1 = Intermediate`, `2 = Advanced`, `3 = AllLevels` |
| `CourseVisibility` | `0 = Public`, `1 = Private`, `2 = Unlisted` |
| `ContentBlockType` | `0 = RichText`, `1 = Video`, `2 = Document`, `3 = ExternalLink`, `4 = DownloadableAsset` |
| `OfferingDeliveryMode` | `0 = SelfPaced`, `1 = LiveOnline`, `2 = InPerson`, `3 = Hybrid` |
| `LessonProgressStatus` | `0 = NotStarted`, `1 = InProgress`, `2 = Completed` |
| `EnrollmentStatus` | `0 = Active`, `1 = Completed`, `2 = Withdrawn` |

### 5.7 Screen-to-API Quick Map for React

| Frontend Screen | Endpoints Used |
|---|---|
| **Public Pricing Page** | `GET /api/v1/public/plans` |
| **Academy Storefront Home** | `GET /api/v1/public/academies/resolve`, `GET /api/v1/public/academies/{academyId}/courses`, `GET /api/v1/public/academies/{academyId}/offerings` |
| **Course Detail & Free Preview** | `GET /api/v1/public/academies/{academyId}/courses/{slug}` |
| **Student Sign Up & Email Verify** | `POST .../registration/students`, `POST .../auth/email/verify` |
| **Student Onboarding / Profile** | `GET .../people/academies/{academyId}/me`, `PUT .../people/academies/{academyId}/me` |
| **Student Dashboard ("My Learning")** | `GET .../learning/academies/{academyId}/my-enrollments`, `POST .../learning/academies/{academyId}/enrollments` |
| **Lesson Player & Progress Bar** | `GET .../learning/academies/{academyId}/enrollments/{enrollmentId}/progress`, `PUT .../learning/academies/{academyId}/enrollments/{enrollmentId}/lessons/{lessonId}/progress` |
| **Course Builder (Staff)** | `POST/GET .../catalog/.../courses`, `GET .../courses/{courseId}`, `PUT .../versions/{versionId}/curriculum`, `POST .../versions/{versionId}/publish` |
| **Cohort & Session Manager (Staff)** | `POST .../branch-availabilities`, `POST .../offerings`, `POST .../offerings/{id}/publish`, `POST .../offerings/{id}/instructors`, `POST .../offerings/{id}/cohorts`, `POST .../cohorts/{id}/publish`, `POST .../cohorts/{id}/sessions`, `GET .../learning/.../cohorts/{cohortId}/roster` |

### 5.8 Day-1 Local Development Credentials & Seeded IDs
When running `Cohesio.Api` in `Development` (via `dotnet run` or `docker compose --profile full up --build -d`):

- **Base URL:** `http://localhost:5080` · **Scalar:** `http://localhost:5080/scalar/v1` · **Mailpit:** `http://localhost:8025` · **Seq:** `http://localhost:5341`
- **Platform Admin:** `platform.admin@cohesio.local` / `DevPlatform!2026`
- **Tenant Admin:** `tenant.admin@cohesio.local` / `DevTenant!2026` (`TenantId`: `11111111-1111-1111-1111-111111111111`)
- **Academy Admin:** `academy.admin@cohesio.local` / `DevAcademy!2026` (`AcademyId`: `22222222-2222-2222-2222-222222222222`, hostname `demo.cohesio.local`)
- **Seeded LMS Demo Records:**
  - `BranchId`: `33333333-3333-3333-3333-333333333333` (`Main Campus`)
  - `CourseId`: `44444444-4444-4444-4444-444444444444` (`Full-Stack TypeScript & React`, slug `react-101`, published with 2 sections & 3 lessons)
  - `OfferingId`: `55555555-5555-5555-5555-555555555555`
  - `CohortId`: `66666666-6666-6666-6666-666666666666` (`Cohort A (Evening)`, open for immediate student enrollment)
