# Catalog & Curriculum — Software Requirements Specification

**Document ID:** COH-SRS-CAT  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio  
**Scope:** Academy-local course catalog and curriculum management

---

## 1. Purpose

This document defines the functional and non-functional requirements for the Catalog & Curriculum bounded context.

The module enables an Academy to define, organize, version, publish, and maintain its learning catalog.

It establishes the authoritative model for:

- Courses.
- Course versions.
- Course metadata and classification.
- Learning outcomes.
- Curriculum structure.
- Sections and lessons.
- Lesson-level learning content references.
- Publication and archival lifecycle.
- Catalog visibility and discovery within an Academy.

The module defines learning content, not the operational delivery of that content.

---

## 2. Scope

### 2.1 In Scope

The initial scope includes:

1. Academy-owned courses.
2. Course metadata and descriptive information.
3. Academy-local categories and subject classifications.
4. Course version creation and management.
5. Draft and published course content.
6. Learning outcomes.
7. Curriculum hierarchy.
8. Sections and lessons.
9. Lesson ordering and structural validation.
10. Course publication and archival.
11. Catalog browsing and filtering.
12. Permission-controlled course management.
13. Auditability of significant catalog operations.
14. Integration with Academy IAM, People, Files, and future delivery modules.

### 2.2 Out of Scope

The following capabilities are outside the initial release:

- Course enrollment and learner registration.
- Course offerings, cohorts, and delivery schedules.
- Instructor assignments and teaching workloads.
- Attendance and classroom management.
- Learner progress tracking.
- Assignment submission and grading.
- Examination and assessment execution.
- Live meetings and video conferencing.
- Discussion forums and realtime chat.
- Payment collection and learner purchasing.
- Global marketplace or cross-Academy public catalog.
- AI-generated course content.
- Advanced learning analytics.
- Accreditation and certificate issuance.
- Physical file storage and media processing.

These capabilities may consume Catalog & Curriculum data through explicit contracts.

---

## 3. Domain Boundaries

### 3.1 Catalog & Curriculum Owns

Catalog & Curriculum is the source of truth for:

- Course identity and ownership.
- Course descriptive metadata.
- Course classification.
- Course version history.
- Learning outcomes.
- Curriculum structure.
- Sections and lessons.
- Publication state of course versions.
- Catalog visibility within the Academy.
- Course archival state.

### 3.2 Catalog & Curriculum Does Not Own

| Concept | Owning Context |
|---|---|
| Academy identity and lifecycle | Tenancy |
| Academy accounts and authorization | Academy IAM |
| Person and instructor profiles | People |
| Physical file storage | Files |
| Course offerings and cohorts | Offerings |
| Instructor assignments | Teaching |
| Enrollment | Enrollment |
| Timetable and scheduling | Scheduling |
| Attendance | Attendance |
| Learner progress | Learning |
| Assessments and grading | Assessment |
| Cross-Tenant joint programs | Programs / Collaboration |
| Subscription entitlements | Subscription & Billing |

Catalog may reference identifiers and consume published contracts from these contexts. It must not directly modify their authoritative data.

### 3.3 Course Versus Course Offering

A Course represents a reusable learning definition.

A CourseOffering represents a specific delivery instance of a course, owned by a separate delivery context.

For example:

- Course: Introduction to Database Systems.
- Course version: 2.0.
- Offering: Introduction to Database Systems delivered during the Spring 2027 term.

A course can have multiple offerings over time.

An offering must retain the exact published course version selected when it is created. Publishing a new version must not silently change existing offerings.

### 3.4 Academy Ownership

Every Course belongs to exactly one Academy.

The Academy is determined from trusted server-side Academy context. A client-provided Academy identifier must never establish ownership or select the authoritative database.

Two Academies may independently create courses with identical titles, descriptions, or codes. They remain distinct records.

No global course identity or automatic cross-Academy sharing is introduced in this release.

---

## 4. Stakeholders and Actors

| Actor | Responsibility |
|---|---|
| Academy Owner | Oversees Academy catalog governance |
| Academy Admin | Manages Academy catalog configuration and authorized content |
| Course Manager | Creates and manages courses within assigned scope |
| Curriculum Designer | Designs curriculum structure and learning outcomes |
| Instructor | May contribute to course content when explicitly authorized |
| Learner | Browses courses made visible to them |
| Academy IAM | Authenticates actors and evaluates permissions |
| Offerings Module | Consumes published course definitions |
| Learning Module | Consumes curriculum definitions for learning delivery |

A person may hold multiple roles. Access is determined by Academy IAM permissions and applicable scope, not by a hard-coded global role property.

---

## 5. Core Domain Concepts

### 5.1 Course

A Course is the stable identity of a learning product within one Academy.

It contains or references:

- Academy ownership.
- Course code, where configured.
- Title.
- Short description.
- Full description.
- Classification.
- Cover asset reference, if supplied.
- Language.
- Intended audience.
- Difficulty level.
- Estimated learning effort.
- Visibility.
- Lifecycle state.
- Current published version reference.
- Audit metadata.

Course identity remains stable across its versions.

### 5.2 Course Version

A CourseVersion is a versioned snapshot of the course's learning definition.

It includes:

- Version identifier.
- Version number.
- Version-specific title and description where applicable.
- Learning outcomes.
- Curriculum structure.
- Version status.
- Creation and publication metadata.
- Change summary.
- Authoring metadata.

Published versions are immutable.

A change to published course content requires a new draft version. It must never mutate a previously published version.

### 5.3 Course Category

A CourseCategory organizes courses into an Academy-local hierarchy.

Categories may have:

- Name.
- Description.
- Parent category.
- Display order.
- Active or archived state.

Category hierarchy must not cross Academy boundaries.

The initial implementation should support a finite, configurable hierarchy without requiring a global taxonomy.

### 5.4 Subject Classification

A Subject represents an Academy-defined academic or professional classification.

Examples include:

- Computer Science.
- Mathematics.
- Business Administration.
- Digital Marketing.

A Course may be associated with multiple subjects where the Academy's classification policy allows it.

Subject classification is distinct from course categories: categories organize the catalog, while subjects describe academic or professional areas.

### 5.5 Learning Outcome

A LearningOutcome describes a measurable capability or result expected from the course.

An outcome may contain:

- Stable identifier within its version.
- Statement.
- Optional description.
- Display order.
- Optional classification or proficiency level.

Learning outcomes belong to a specific CourseVersion.

Published learning outcomes are immutable with their version.

### 5.6 Curriculum

A Curriculum defines the ordered learning structure of a CourseVersion.

It contains an ordered collection of Sections.

The initial model should allow an empty curriculum while a course is in early drafting, but publication requires the minimum completeness rules defined in this specification.

### 5.7 Section

A Section is a logical grouping of lessons inside a Curriculum.

It may contain:

- Title.
- Description.
- Display order.
- Lessons.
- Optional estimated duration.

Sections belong to one CourseVersion.

### 5.8 Lesson

A Lesson represents an individual learning unit within a Section.

It may contain:

- Title.
- Description or introduction.
- Display order.
- Content blocks.
- Estimated duration.
- Lesson type.
- Optional learning outcome associations.

A lesson belongs to exactly one section in one course version.

### 5.9 Content Block

A ContentBlock is a structured element within a lesson.

Initial supported content types may include:

- Rich text.
- External link.
- File reference.
- Embedded media reference.
- Image reference.
- Video reference.

Content blocks preserve their order within a lesson.

The module stores structured content and references. It does not store uploaded file binaries or implement media transcoding.

### 5.10 Catalog Visibility

Catalog visibility determines whether a course appears in the Academy's catalog discovery experience.

Initial visibility values:

- **Private:** Not discoverable through ordinary learner catalog browsing.
- **Academy:** Discoverable by eligible authenticated Academy users.
- **Public:** Intended for public discovery through an explicitly enabled Academy-facing experience.

Visibility is not authorization.

A visible course does not grant permission to enroll, view restricted content, access unpublished versions, or perform administrative operations.

Public visibility does not automatically make a course available on a global Cohesio marketplace.

---

## 6. Functional Requirements

Priority definitions:

- **Must:** Required for initial release.
- **Should:** Expected capability, but may be sequenced after core functionality.
- **Could:** Optional future capability.

### 6.1 Course Management

**CAT-COURSE-001 — Create Course (Must)**

Authorized users must be able to create a course within the currently resolved Academy.

**CAT-COURSE-002 — Academy Ownership (Must)**

Every course must belong to exactly one Academy. Ownership cannot be changed through ordinary course editing.

**CAT-COURSE-003 — Course Metadata (Must)**

Authorized users must be able to maintain course title, description, code where enabled, language, difficulty, intended audience, and estimated effort.

**CAT-COURSE-004 — Unique Course Code (Should)**

When an Academy enables course codes, active course codes must be unique within the Academy according to its configured comparison policy.

**CAT-COURSE-005 — Duplicate Titles (Must)**

The system must allow multiple courses with the same title within an Academy. Title uniqueness must not be assumed.

**CAT-COURSE-006 — Course Details (Must)**

Authorized users must be able to retrieve course details, lifecycle state, and version information.

**CAT-COURSE-007 — Course Updates (Must)**

Editable course metadata may be updated according to lifecycle rules and permissions.

Changes to published learning content must use a new draft version.

**CAT-COURSE-008 — Archive Course (Must)**

Authorized users must be able to archive a course without physically deleting its historical records.

**CAT-COURSE-009 — Restore Course (Should)**

An archived course may be restored when its ownership and retention rules permit restoration.

**CAT-COURSE-010 — Course Search (Must)**

Users with appropriate access must be able to search courses using supported metadata, including title, code, category, subject, and lifecycle state.

### 6.2 Classification

**CAT-CLASS-001 — Manage Categories (Must)**

Authorized users must be able to create and manage Academy-local course categories.

**CAT-CLASS-002 — Category Hierarchy (Must)**

The system must support parent-child category relationships within the same Academy.

**CAT-CLASS-003 — Category Integrity (Must)**

A category cannot be its own parent or an ancestor of itself.

Circular category hierarchies must be rejected.

**CAT-CLASS-004 — Archive Categories (Must)**

Categories referenced by existing courses must not be physically deleted through ordinary operations.

**CAT-CLASS-005 — Subject Management (Should)**

Authorized users should be able to create and manage Academy-local subject classifications.

**CAT-CLASS-006 — Multiple Classifications (Should)**

A course should be able to reference multiple subjects while respecting Academy ownership.

### 6.3 Course Versioning

**CAT-VERSION-001 — Initial Draft (Must)**

Creating a course must create its initial draft version.

**CAT-VERSION-002 — Draft Version Creation (Must)**

Authorized users must be able to create a new draft based on the current published version.

**CAT-VERSION-003 — Version Numbering (Must)**

Course versions must have stable, unique, sequential version identifiers within their course.

**CAT-VERSION-004 — Published Immutability (Must)**

A published version must not be edited or overwritten.

**CAT-VERSION-005 — Version History (Must)**

Authorized users must be able to inspect the version history of a course.

**CAT-VERSION-006 — Version Comparison (Should)**

The system should support comparison of relevant metadata and curriculum changes between versions.

**CAT-VERSION-007 — Draft Abandonment (Must)**

Authorized users must be able to abandon an unpublished draft without changing an existing published version.

**CAT-VERSION-008 — Concurrent Editing (Must)**

Concurrent modifications to a draft must be detected using optimistic concurrency or an equivalent mechanism.

The system must not silently overwrite another author's changes.

**CAT-VERSION-009 — Published Version Reference (Must)**

A Course may identify its current published version. The reference must point to a version belonging to that Course.

**CAT-VERSION-010 — Existing Consumer Stability (Must)**

Consumers that reference a published CourseVersion must continue to resolve that exact version even after a newer version is published.

### 6.4 Learning Outcomes

**CAT-OUTCOME-001 — Manage Outcomes (Must)**

Authorized users must be able to create, update, reorder, and remove learning outcomes in a draft version.

**CAT-OUTCOME-002 — Version Ownership (Must)**

Every learning outcome must belong to exactly one CourseVersion.

**CAT-OUTCOME-003 — Published Outcome Immutability (Must)**

Published outcomes must not be changed in place.

**CAT-OUTCOME-004 — Outcome Association (Should)**

Lessons may be associated with relevant learning outcomes from the same CourseVersion.

Cross-version outcome references must be rejected.

### 6.5 Curriculum Management

**CAT-CURRICULUM-001 — Curriculum Structure (Must)**

Each CourseVersion must support one ordered curriculum.

**CAT-CURRICULUM-002 — Section Management (Must)**

Authorized users must be able to create, update, reorder, and remove sections in a draft version.

**CAT-CURRICULUM-003 — Lesson Management (Must)**

Authorized users must be able to create, update, reorder, and remove lessons in a draft version.

**CAT-CURRICULUM-004 — Parent Integrity (Must)**

A lesson must belong to exactly one section, and a section must belong to exactly one CourseVersion.

**CAT-CURRICULUM-005 — Ordering (Must)**

Sections, lessons, and content blocks must have deterministic ordering.

Reordering must preserve uniqueness and consistency of ordering within the affected collection.

**CAT-CURRICULUM-006 — Empty Structures (Must)**

Draft versions may contain empty sections or no sections during authoring.

Publication validation must enforce the configured minimum curriculum requirements.

**CAT-CURRICULUM-007 — Content Blocks (Must)**

Authorized users must be able to create and reorder supported content blocks in draft lessons.

**CAT-CURRICULUM-008 — Content Type Validation (Must)**

The system must validate content block type and required payload fields.

Unsupported content types must be rejected.

**CAT-CURRICULUM-009 — External References (Must)**

External URLs and media references must be validated against the supported reference policy.

The system must not assume an external resource is permanently available.

**CAT-CURRICULUM-010 — Content Limits (Should)**

The system should enforce configurable limits on content block count and payload size to protect performance and storage.

### 6.6 Publication

**CAT-PUBLISH-001 — Publication Validation (Must)**

A draft must pass publication validation before it can be published.

**CAT-PUBLISH-002 — Required Metadata (Must)**

Publication validation must require the configured minimum course metadata, including a valid title and description.

**CAT-PUBLISH-003 — Curriculum Validation (Must)**

Publication validation must enforce the Academy's minimum curriculum requirements.

The initial default should require at least one section and one lesson.

**CAT-PUBLISH-004 — Outcome Validation (Should)**

The Academy may require one or more learning outcomes before publication.

**CAT-PUBLISH-005 — Atomic Publication (Must)**

Publishing a version must be an atomic domain operation.

A partially published version must never be visible to consumers.

**CAT-PUBLISH-006 — Publication Authorization (Must)**

Only users with the required publication permission and scope may publish a version.

**CAT-PUBLISH-007 — Publication Audit (Must)**

The system must record who published a version and when.

**CAT-PUBLISH-008 — Current Version Replacement (Must)**

Publishing a new version may update the Course's current published version reference.

Previously published versions remain preserved.

**CAT-PUBLISH-009 — Publication Events (Must)**

A successful publication must produce an integration event through the module's reliable event publication mechanism.

**CAT-PUBLISH-010 — Failed Publication (Must)**

A failed publication must leave the previous published version and its references unchanged.

### 6.7 Catalog Discovery

**CAT-DISCOVERY-001 — Browse Published Courses (Must)**

Authorized users must be able to browse courses discoverable under Academy catalog visibility rules.

**CAT-DISCOVERY-002 — Draft Isolation (Must)**

Draft versions and unpublished courses must not appear in ordinary learner catalog discovery.

**CAT-DISCOVERY-003 — Filtering (Must)**

Catalog discovery must support relevant filters such as category, subject, language, difficulty, and visibility.

**CAT-DISCOVERY-004 — Sorting (Must)**

Catalog discovery must support deterministic sorting, including title and most recently published.

**CAT-DISCOVERY-005 — Pagination (Must)**

Catalog discovery must support bounded pagination.

**CAT-DISCOVERY-006 — Visibility Enforcement (Must)**

Visibility rules must be enforced server-side. Client-side filtering is insufficient.

**CAT-DISCOVERY-007 — Archived Course Exclusion (Must)**

Archived courses must not appear in ordinary learner discovery.

**CAT-DISCOVERY-008 — Course Detail Access (Must)**

Course details exposed to learners must contain only information permitted by the course visibility and applicable authorization rules.

### 6.8 Authorization and Audit

**CAT-AUTH-001 — Academy Context (Must)**

Every operation must execute within a trusted Academy context.

**CAT-AUTH-002 — Permission-Based Access (Must)**

The module must use Academy IAM permissions and applicable scopes.

It must not implement its own independent user-role system.

**CAT-AUTH-003 — Course Management Permissions (Must)**

Course creation, editing, classification, version management, publication, and archival must have distinct permission checks where appropriate.

**CAT-AUTH-004 — Resource Scope (Must)**

Where resource-scoped authorization is enabled, the module must evaluate access to the specific course and its associated resources.

**CAT-AUTH-005 — Fail Closed (Must)**

Missing, invalid, or unresolved Academy context and authorization state must deny protected operations.

**CAT-AUDIT-001 — Audit Significant Changes (Must)**

The system must record significant changes, including course creation, archival, version creation, publication, and visibility changes.

**CAT-AUDIT-002 — Actor and Time (Must)**

Audit records must identify the actor, operation, target, timestamp, and relevant correlation information.

**CAT-AUDIT-003 — Audit Integrity (Must)**

Ordinary course editing operations must not allow users to alter or delete security audit records.

---

## 7. Lifecycle Requirements

### 7.1 Course Lifecycle

Initial course states:

- Draft: Course is being prepared and has not been published.
- Published: Course has at least one published version and is available according to visibility rules.
- Archived: Course is withdrawn from ordinary discovery and normal editing workflows.

The exact transition model must be enforced by domain rules.

An archived course must preserve historical versions and references used by other modules.

Restoration, when supported, must not automatically restore old visibility or grant new access.

### 7.2 Course Version Lifecycle

Initial version states:

- Draft.
- Published.
- Retired.

Rules:

1. A new version begins as Draft.
2. A Draft may be edited.
3. A Draft may be published after successful validation.
4. A Published version is immutable.
5. A previously current Published version may become Retired when superseded.
6. Retired versions remain readable to authorized historical consumers.
7. A failed publication does not change the current published version.
8. A version number must never be reused after abandonment.

Retirement does not mean deletion.

### 7.3 Publication and Archival Relationship

Archiving a Course changes its availability in the catalog, not the historical state of its versions.

Archiving must not:

- Delete published versions.
- Rewrite existing offering references.
- Modify historical curriculum.
- Delete learning outcomes.
- Automatically cancel course offerings.
- Delete learner records owned by other modules.

Any operational consequences for existing offerings must be handled by the owning delivery module through explicit integration contracts.

---

## 8. Integration Requirements

### 8.1 Academy IAM

Academy IAM provides:

- Authenticated actor identity.
- Academy membership state.
- Permissions.
- Scoped role assignments.
- Authorization decisions.

Catalog & Curriculum owns no credentials or role assignments.

### 8.2 Tenancy

Tenancy provides trusted Academy context and Academy lifecycle information.

Catalog operations must be rejected when the Academy context is unavailable or the Academy is not eligible for the requested operation.

The module must not accept a client-supplied Academy ID as proof of access.

### 8.3 People

People may provide profile information for content attribution where appropriate.

Catalog must not own Person or InstructorProfile records.

Content authorship must reference a stable actor identifier and preserve attribution even if a profile changes.

### 8.4 Files

Files owns physical uploaded content and its lifecycle.

Catalog stores references to file assets, not file binaries.

A file reference must be validated through an explicit Files contract when attaching or publishing content.

The module must define behavior for unavailable, revoked, or deleted file references. A reference must not silently grant access to the underlying asset.

### 8.5 Offerings

Offerings consumes published Course and CourseVersion information.

An offering must reference an exact published version.

A newer publication must not silently update an existing offering.

Catalog archival or version retirement must not directly mutate offering state.

### 8.6 Learning

Learning consumes the curriculum structure associated with the version selected by an offering.

Learning progress belongs to the Learning module.

Catalog must not store learner progress or completion state.

### 8.7 Events

The module should publish reliable integration events for important lifecycle transitions.

Initial event candidates:

- `CourseCreated`
- `CourseUpdated`
- `CourseArchived`
- `CourseRestored`
- `CourseVersionCreated`
- `CourseVersionPublished`
- `CourseVersionRetired`
- `CourseVisibilityChanged`
- `CourseClassificationChanged`

Events must contain stable identifiers, Academy context, event identity, timestamp, schema version, and relevant version information.

Events must not expose credentials, unnecessary personal data, or complete course content when identifiers and version references are sufficient.

Publication events must be persisted reliably using the established Outbox pattern.

Consumers must process events idempotently.

---

## 9. Data and Consistency Requirements

1. Every catalog record must be Academy-owned.
2. All Academy-owned references must be validated against the current Academy.
3. Published course versions must be immutable.
4. Course and CourseVersion identifiers must be stable.
5. Version numbering must be unique within a Course.
6. A Course's current published version must belong to that Course.
7. Sections, lessons, outcomes, and content blocks must belong to the same CourseVersion.
8. Category and subject references must belong to the same Academy.
9. A published version must remain available for historical consumers according to retention policy.
10. Cross-Academy references must be rejected.
11. Operations involving publication must preserve atomicity.
12. Integration events must be delivered reliably and processed idempotently.
13. The module must use optimistic concurrency for mutable drafts.
14. Soft deletion or archival must not destroy records needed for historical business references.
15. No distributed transaction across Academy databases or bounded contexts is required.

The Academy database is the authoritative persistence boundary for its catalog.

---

## 10. Non-Functional Requirements

### 10.1 Security

- Academy isolation must be enforced at the persistence and application layers.
- Authorization must be server-side and permission-based.
- Draft content must not leak through public catalog endpoints.
- Unpublished versions must not be accessible to ordinary learners.
- File references must not bypass Files authorization.
- External URLs must not be fetched server-side without an explicit safe-fetch design.
- Audit data must be protected from ordinary modification.
- Errors must not disclose another Academy's data or identifiers.

### 10.2 Performance

- Catalog queries must support pagination and bounded result sizes.
- Search and filtering must use appropriate database indexes.
- Curriculum retrieval must avoid unbounded eager loading.
- Large content payloads must not be included in ordinary catalog list responses.
- Read models or caching may be introduced without changing authoritative ownership.
- Performance targets must be measured under representative Academy workloads before production release.

### 10.3 Reliability

- Publication must be atomic.
- Failed event delivery must be retried safely.
- Duplicate integration events must not cause duplicate state transitions.
- Concurrent draft editing must not silently lose changes.
- Historical published versions must remain retrievable while referenced.

### 10.4 Maintainability

- Domain rules must be independent of ASP.NET Core and persistence implementation.
- API contracts must not expose EF Core entities.
- Integration contracts must be explicit and versioned.
- Course versioning rules must be testable without infrastructure dependencies.
- Authorization must use the established Academy IAM integration.

### 10.5 Observability

The module must emit structured logs and operational metrics for:

- Course creation and updates.
- Version creation and publication.
- Publication validation failures.
- Catalog search and retrieval.
- Authorization failures.
- Integration event processing.
- Concurrency conflicts.
- File reference validation failures.

Logs must not contain secrets or unnecessary personal data.

---

## 11. API Capability Requirements

The module is expected to expose API capabilities for:

### Course Management
- Create course.
- Retrieve course.
- Update course metadata.
- Archive and restore course.
- List and search courses.

### Version Management
- Create draft version.
- Retrieve version.
- Update draft metadata.
- Inspect version history.
- Compare versions.
- Abandon draft.
- Publish version.

### Classification
- Manage categories.
- Manage category hierarchy.
- Manage subjects.
- Assign and remove course classifications.

### Curriculum
- Manage learning outcomes.
- Manage sections.
- Manage lessons.
- Reorder curriculum elements.
- Manage lesson content blocks.
- Validate a draft for publication.

### Catalog Discovery
- Browse discoverable courses.
- Filter and sort results.
- Retrieve permitted course details.
- Retrieve a published curriculum where access permits.

Exact route names and HTTP representations belong in the API contract artifact. This SRS defines capabilities, not final route syntax.

---

## 12. Testing Requirements

Testing must be included in the implementation lifecycle, not deferred until the end.

### 12.1 Domain Tests

Must cover:

- Course lifecycle transitions.
- Version lifecycle transitions.
- Published version immutability.
- Version number allocation.
- Curriculum ownership constraints.
- Section and lesson ordering.
- Category hierarchy integrity.
- Publication validation.
- Course archival behavior.
- Current published version consistency.

### 12.2 Application Tests

Must cover:

- Permission enforcement.
- Academy context enforcement.
- Course creation and editing workflows.
- Draft creation and abandonment.
- Publication workflow.
- Catalog discovery filtering.
- Cross-Academy reference rejection.
- Concurrency conflict handling.
- Idempotent command behavior where applicable.

### 12.3 Infrastructure Tests

Must cover:

- Persistence mappings and constraints.
- Academy database isolation.
- Version and ownership constraints.
- Query filtering and pagination.
- Outbox persistence.
- Transactional publication behavior.
- Migration correctness.

### 12.4 Integration Tests

Must cover:

- Academy IAM authorization integration.
- Tenancy context resolution.
- Files reference validation.
- Course publication event delivery.
- Offerings consumption of published versions.
- Learning consumption of curriculum snapshots.

### 12.5 Security Tests

Must verify:

- Cross-Academy access denial.
- Draft content isolation.
- Unauthorized publication denial.
- Resource-level authorization.
- No authorization based on client-supplied Academy IDs.
- No file authorization bypass.
- No disclosure of unpublished content through search or filtering.

### 12.6 Architecture Tests

Must verify:

- Domain does not depend on Infrastructure or Presentation.
- Catalog does not access other modules' DbContexts or repositories directly.
- Catalog does not own IAM or People persistence.
- Catalog does not own physical file storage.
- Published version immutability is enforced through supported application paths.

---

## 13. Acceptance Criteria

The initial release is acceptable when:

1. An authorized Academy user can create a course.
2. Every course is isolated to its owning Academy.
3. A course can be classified using Academy-local categories.
4. An authorized user can create and edit a draft version.
5. A draft can contain learning outcomes, sections, lessons, and supported content blocks.
6. Curriculum ordering is deterministic.
7. A draft can be validated against publication rules.
8. A valid draft can be published atomically.
9. A published version cannot be edited in place.
10. A new draft can be created without modifying the current published version.
11. Existing consumers can continue referencing an older published version.
12. Learners cannot discover unpublished courses or drafts.
13. Catalog discovery respects Academy visibility and authorization.
14. Archived courses are excluded from ordinary learner discovery.
15. Catalog operations use Academy IAM and trusted Academy context.
16. Important lifecycle transitions are audited.
17. Publication events are reliably persisted and delivered.
18. Automated tests cover domain rules, Academy isolation, publication, and integrations.

---

## 14. Assumptions and Constraints

- Each Academy has its own database.
- Catalog records are stored in the owning Academy database.
- ASP.NET Core Identity and Academy IAM are already established as the identity and authorization foundation.
- Course and CourseVersion identifiers are Academy-local in authority; external consumers must preserve Academy context when referencing them.
- The initial release does not provide a global course marketplace.
- Published course versions are immutable.
- Course delivery is owned by Offerings and related operational modules.
- Files owns binary storage and file lifecycle.
- No cross-Academy database joins are permitted.
- Cross-context integration uses explicit contracts and reliable messaging where asynchronous communication is appropriate.

---

## 15. Open Decisions

The following decisions require resolution before or during detailed design:

| ID | Decision | Initial Direction |
|---|---|---|
| CAT-OD-001 | Course identifier strategy | UUID/Guid, Academy-local authority |
| CAT-OD-002 | Course code uniqueness | Optional, configurable per Academy |
| CAT-OD-003 | Version numbering | Sequential integer per Course |
| CAT-OD-004 | Version branching | One active draft per Course initially |
| CAT-OD-005 | Course metadata versioning | Separate stable Course metadata from version-specific learning metadata |
| CAT-OD-006 | Curriculum nesting | CourseVersion → Sections → Lessons → ContentBlocks |
| CAT-OD-007 | Lesson types | Small extensible set; avoid premature plugin framework |
| CAT-OD-008 | Rich-text representation | Structured, validated format with explicit schema version |
| CAT-OD-009 | Course prerequisites | Defer to a later learning/delivery capability |
| CAT-OD-010 | Category hierarchy depth | Configurable bounded depth |
| CAT-OD-011 | Subject taxonomy | Academy-local initially |
| CAT-OD-012 | Course language | BCP 47 language tags |
| CAT-OD-013 | Publication requirements | Academy policy with safe initial defaults |
| CAT-OD-014 | Published version retirement | Retain while referenced; no physical deletion |
| CAT-OD-015 | File reference deletion | Explicit unavailable/revoked reference behavior |
| CAT-OD-016 | Public catalog | Academy-controlled public discovery; no global marketplace |
| CAT-OD-017 | Draft collaboration | Optimistic concurrency initially |
| CAT-OD-018 | Version comparison | Metadata and structural comparison |
| CAT-OD-019 | Content size limits | Configurable limits enforced at application boundaries |
| CAT-OD-020 | Course ownership transfer | No ordinary transfer; any exceptional workflow requires audited governance |

These are provisional design directions, not permission to introduce hidden behavior. Any decision that materially changes ownership, version integrity, or cross-module boundaries must be documented.

---

## 16. Traceability

| Requirement Area | Primary Design Artifact |
|---|---|
| Course identity and ownership | Catalog domain model |
| Version lifecycle | Course version lifecycle |
| Curriculum structure | Curriculum domain model |
| Publication | Publication workflow |
| Authorization | Catalog authorization catalog |
| Integration | Catalog integration contracts |
| API capabilities | Catalog API contract |
| Persistence | Catalog data model |
| Implementation | Catalog implementation plan |
| Verification | Catalog testing strategy |

---

## 17. Document Control

| Version | Status | Description |
|---|---|---|
| 0.1 | Initial Draft | Establishes Catalog & Curriculum scope and requirements |

**Next expected artifacts:**
1. Catalog & Curriculum domain model.
2. Course and CourseVersion lifecycle.
3. Catalog architecture and module boundaries.
4. Integration contracts.
5. Architecture decisions.
6. Authorization catalog.
7. API contract.
8. Data model.
9. Implementation plan.
10. Testing strategy.

