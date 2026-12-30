# Implemented Business Modules PostgreSQL Schema & ER Diagrams

**Document ID:** COH-DATA-MODULES-SCHEMA  
**Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Schemas Covered:** `tenancy`, `billing`, `people`, `catalog`, `offerings`, `learning`  
**Companion Document:** [Implemented IAM PostgreSQL Schema & ER Diagrams](iam-implemented-database-schema.md)

---

## 1. Database Topology Overview

Cohesio isolates Control Plane commercial/tenancy data from per-Academy Data Plane LMS data (ADR-0002, ADR-0013). Every module owns a dedicated PostgreSQL schema, its own `__ef_migrations_history` table inside that schema, and standard messaging/reliability tables (`outbox_messages`, `inbox_messages`, `idempotency_records`). All domain tables use **snake_case** column naming (`UseSnakeCaseNamingConvention()`) and inherit UTC audit columns (`created_at_utc`, `created_by_*`, `modified_at_utc`, `modified_by_*`) from `AuditableGuidEntity`.

| Database | Schema | DbContext | Domain Tables | Infra Tables | Total |
|---|---|---|---|---|---|
| `cohesio_control_plane` | `tenancy` | `TenancyDbContext` | 5 | 3 | 8 |
| `cohesio_control_plane` | `billing` | `BillingDbContext` | 5 | 3 | 8 |
| `cohesio_academy_*` | `people` | `PeopleDbContext` | 4 | 3 | 7 |
| `cohesio_academy_*` | `catalog` | `CatalogDbContext` | 7 | 3 | 10 |
| `cohesio_academy_*` | `offerings` | `OfferingsDbContext` | 5 | 3 | 8 |
| `cohesio_academy_*` | `learning` | `LearningDbContext` | 2 | 3 | 5 |
| **Totals (6 Modules)** | **6 schemas** | **6 DbContexts** | **28** | **18** | **46 tables** |

*(Combined with the 3 IAM DbContexts — 41 tables — Cohesio runs **9 isolated DbContexts** and **87 PostgreSQL tables** across Control Plane + Academy Data Plane.)*

---

## 2. Control Plane ER Diagrams (`cohesio_control_plane`)

### 2.1 `tenancy` Schema (`20261230112238_InitialTenancy`)

```mermaid
erDiagram
    tenants ||--o{ academies : owns
    academies ||--o{ branches : contains
    academies ||--o{ academy_domains : maps_hostnames
    academies ||--|| academy_database_registrations : routes_data_plane

    tenants {
        uuid id PK
        varchar name
        varchar normalized_name UK
        varchar legal_name
        varchar organization_type
        varchar status
        timestamptz archived_at_utc
        bigint concurrency_version
    }
    academies {
        uuid id PK
        uuid tenant_id FK
        varchar name
        varchar display_name
        varchar status
        bigint concurrency_version
    }
    branches {
        uuid id PK
        uuid academy_id FK
        varchar name
        varchar code
        varchar location
        varchar status
        bigint concurrency_version
    }
    academy_domains {
        uuid id PK
        uuid academy_id FK
        varchar hostname
        varchar normalized_hostname UK
        varchar domain_type
        boolean is_primary
        varchar verification_status
        timestamptz verified_at_utc
    }
    academy_database_registrations {
        uuid id PK
        uuid academy_id UK
        varchar database_identifier
        varchar provider
        varchar connection_key
        varchar provisioning_status
    }
```

**Key Constraints & Indexes (`tenancy`):**
- `tenants`: `UNIQUE (normalized_name)`, concurrency token `concurrency_version`.
- `academies`: `FK (tenant_id) → tenants(id) ON DELETE RESTRICT`, `INDEX (tenant_id)`.
- `branches`: `FK (academy_id) → academies(id) ON DELETE RESTRICT`, `UNIQUE (academy_id, code)`.
- `academy_domains`: `FK (academy_id) → academies(id) ON DELETE CASCADE`, `UNIQUE (normalized_hostname)`.
- `academy_database_registrations`: `FK (academy_id) → academies(id) ON DELETE CASCADE`, `UNIQUE (academy_id)`.

### 2.2 `billing` Schema (`20261230112258_InitialBilling`)

```mermaid
erDiagram
    plans ||--o{ plan_versions : versions
    plan_versions ||--o{ subscriptions : active_plan
    subscriptions ||--o{ billing_records : generates
    billing_records ||--o{ payments : settled_by

    plans {
        uuid id PK
        varchar code UK
        varchar name
        varchar description
        boolean is_active
        bigint concurrency_version
    }
    plan_versions {
        uuid id PK
        uuid plan_id FK
        int version_number
        numeric price
        varchar currency
        varchar billing_interval
        int max_academies
        int max_branches_per_academy
        int max_users
        boolean is_current
    }
    subscriptions {
        uuid id PK
        uuid tenant_id
        uuid current_plan_version_id FK
        varchar status
        timestamptz started_at_utc
        timestamptz current_period_start_utc
        timestamptz current_period_end_utc
        timestamptz cancelled_at_utc
        bigint concurrency_version
    }
    billing_records {
        uuid id PK
        uuid tenant_id
        uuid subscription_id FK
        numeric amount
        varchar currency
        varchar status
        timestamptz issued_at_utc
        timestamptz paid_at_utc
    }
    payments {
        uuid id PK
        uuid tenant_id
        uuid subscription_id
        uuid billing_record_id FK
        numeric amount
        varchar currency
        varchar provider
        varchar provider_reference
        varchar status
        timestamptz confirmed_at_utc
    }
```

**Key Constraints & Indexes (`billing`):**
- `plans`: `UNIQUE (code)`.
- `plan_versions`: `UNIQUE (plan_id, version_number)`.
- `subscriptions`: `INDEX (tenant_id)`, optimistic concurrency `concurrency_version`.
- `billing_records`: `INDEX (tenant_id)`, `INDEX (subscription_id)`.
- `payments`: `INDEX (billing_record_id)`, `INDEX (tenant_id)`.

---

## 3. Academy Data Plane ER Diagrams (`cohesio_academy_*`)

*(Cross-schema logical links — such as `Offerings.CourseVersionId → Catalog.CourseVersions.Id` or `Learning.CohortId → Offerings.Cohorts.Id` — are intentionally enforced in Application code via read-only cross-module contracts rather than physical cross-schema foreign keys so every module remains independently evolvable.)*

### 3.1 `people` Schema (`20261230112316_InitialPeople`)

```mermaid
erDiagram
    persons ||--o| person_account_associations : links_1_to_1
    persons ||--o| student_profiles : student_role
    persons ||--o| instructor_profiles : instructor_role

    persons {
        uuid id PK
        uuid academy_id
        varchar first_name
        varchar last_name
        varchar email
        varchar phone
        varchar avatar_url
        varchar status
        bigint concurrency_version
    }
    person_account_associations {
        uuid id PK
        uuid academy_id
        uuid person_id
        uuid academy_account_id
        timestamptz associated_at_utc
        boolean is_active
    }
    student_profiles {
        uuid id PK
        uuid academy_id
        uuid person_id UK
        varchar education_level
        varchar bio
        boolean is_active
    }
    instructor_profiles {
        uuid id PK
        uuid academy_id
        uuid person_id UK
        varchar headline
        varchar biography
        varchar qualifications
        varchar areas_of_expertise
        boolean is_active
    }
```

**Key Constraints & Indexes (`people`):**
- `persons`: `INDEX (academy_id, email)`.
- `person_account_associations`: `UNIQUE (academy_id, person_id)` and `UNIQUE (academy_id, academy_account_id)`.
- `student_profiles` & `instructor_profiles`: `UNIQUE (person_id)`.

### 3.2 `catalog` Schema (`20261230112331_InitialCatalog`)

```mermaid
erDiagram
    course_categories ||--o{ courses : classifies
    courses ||--o{ course_versions : versions
    course_versions ||--o{ learning_outcomes : outcomes
    course_versions ||--o{ curriculum_sections : sections
    curriculum_sections ||--o{ curriculum_lessons : lessons
    curriculum_lessons ||--o{ content_blocks : blocks

    course_categories {
        uuid id PK
        uuid academy_id
        varchar name
        varchar slug
        uuid parent_category_id
        int sort_order
        boolean is_active
    }
    courses {
        uuid id PK
        uuid academy_id
        varchar title
        varchar slug
        uuid category_id
        varchar difficulty_level
        varchar language_code
        varchar visibility
        varchar status
        uuid active_published_version_id
        bigint concurrency_version
    }
    course_versions {
        uuid id PK
        uuid academy_id
        uuid course_id
        int version_number
        varchar status
        varchar change_summary
        timestamptz published_at_utc
    }
    learning_outcomes {
        uuid id PK
        uuid course_version_id
        varchar statement
        int sort_order
    }
    curriculum_sections {
        uuid id PK
        uuid course_version_id
        varchar title
        int sort_order
    }
    curriculum_lessons {
        uuid id PK
        uuid course_version_id
        uuid section_id
        varchar title
        int estimated_duration_minutes
        boolean is_previewable
        int sort_order
    }
    content_blocks {
        uuid id PK
        uuid lesson_id
        varchar block_type
        varchar title
        text text_content
        varchar media_url
        int sort_order
    }
```

**Key Constraints & Indexes (`catalog`):**
- `course_categories`: `UNIQUE (academy_id, slug)`.
- `courses`: `UNIQUE (academy_id, slug)`, concurrency token `concurrency_version`.
- `course_versions`: `UNIQUE (course_id, version_number)`.
- `learning_outcomes`, `curriculum_sections`, `curriculum_lessons`, `content_blocks`: composite ordering indexes on parent ID + `sort_order`.

### 3.3 `offerings` Schema (`20261230112347_InitialOfferings`)

```mermaid
erDiagram
    course_offerings ||--o{ cohorts : runs
    course_offerings ||--o{ offering_instructor_assignments : taught_by
    cohorts ||--o{ scheduled_sessions : schedules

    branch_course_availabilities {
        uuid id PK
        uuid academy_id
        uuid branch_id
        uuid course_id
        varchar status
        timestamptz decided_at_utc
    }
    course_offerings {
        uuid id PK
        uuid academy_id
        uuid branch_id
        uuid course_id
        uuid course_version_id
        varchar title
        varchar delivery_mode
        numeric price_amount
        varchar currency
        int capacity_limit
        varchar status
        bigint concurrency_version
    }
    cohorts {
        uuid id PK
        uuid academy_id
        uuid branch_id
        uuid course_offering_id
        varchar name
        timestamptz starts_at_utc
        timestamptz ends_at_utc
        int capacity_limit
        varchar time_zone
        varchar status
    }
    offering_instructor_assignments {
        uuid id PK
        uuid course_offering_id
        uuid instructor_person_id
        varchar role_label
        boolean is_active
    }
    scheduled_sessions {
        uuid id PK
        uuid cohort_id
        varchar title
        timestamptz starts_at_utc
        timestamptz ends_at_utc
        varchar meeting_url
        varchar location_label
    }
```

**Key Constraints & Indexes (`offerings`):**
- `branch_course_availabilities`: `UNIQUE (academy_id, branch_id, course_id)`.
- `course_offerings`: `INDEX (academy_id, branch_id, status)`, precision `numeric(18,2)`.
- `cohorts`: `INDEX (course_offering_id, status)`.
- `offering_instructor_assignments`: `UNIQUE (course_offering_id, instructor_person_id)`.
- `scheduled_sessions`: `INDEX (cohort_id, starts_at_utc)`.

### 3.4 `learning` Schema (`20261230112401_InitialLearning`)

```mermaid
erDiagram
    enrollments ||--o{ lesson_progress : tracks

    enrollments {
        uuid id PK
        uuid academy_id
        uuid branch_id
        uuid academy_account_id
        uuid person_id
        uuid course_offering_id
        uuid cohort_id
        uuid course_id
        uuid course_version_id
        varchar status
        numeric progress_percentage
        timestamptz enrolled_at_utc
        timestamptz completed_at_utc
        timestamptz withdrawn_at_utc
    }
    lesson_progress {
        uuid id PK
        uuid academy_id
        uuid enrollment_id
        uuid lesson_id
        varchar status
        int last_position_seconds
        timestamptz completed_at_utc
    }
```

**Key Constraints & Indexes (`learning`):**
- `enrollments`: `INDEX (academy_id, cohort_id, academy_account_id)`, `INDEX (academy_id, academy_account_id)`, precision `numeric(5,2)`.
- `lesson_progress`: `UNIQUE (enrollment_id, lesson_id)`.

---

## 4. Shared Messaging & Reliability Tables (All 6 Schemas)

Every schema also contains:
- `outbox_messages` — transactional event delivery queue (lease-based polling, exponential backoff, dead-lettering).
- `inbox_messages` — consumer deduplication ledger (`UNIQUE (consumer_name, message_id)`).
- `idempotency_records` — HTTP `Idempotency-Key` replay & payload-hash conflict table (`UNIQUE (key, scope, scope_id, operation_name)`).
