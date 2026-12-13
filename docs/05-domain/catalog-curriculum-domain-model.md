# Catalog & Curriculum — Domain Model

**Document ID:** COH-DOM-CAT  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio

---

## 1. Purpose

This document defines the domain model for Cohesio's Catalog & Curriculum bounded context.

It establishes:

- Aggregate boundaries.
- Entities and value objects.
- Domain relationships.
- Ownership and identity rules.
- Invariants.
- Lifecycle constraints.
- Cross-context references.
- Domain events.
- Consistency requirements.

The model follows the established modular monolith architecture and Academy database isolation strategy.

---

## 2. Domain Responsibilities

Catalog & Curriculum owns the definition and organization of learning products inside an Academy.

Its responsibilities are:

1. Course identity and metadata.
2. Course classification.
3. Course version history.
4. Learning outcomes.
5. Curriculum organization.
6. Sections and lessons.
7. Structured lesson content.
8. Publication state.
9. Catalog visibility.
10. Course archival.

It does not own the operational delivery of a course.

---

## 3. Aggregate Boundaries

The initial domain model contains four primary aggregate roots:

| Aggregate Root | Responsibility |
|---|---|
| Course | Stable course identity, ownership, metadata, lifecycle, and version references |
| CourseVersion | Immutable published learning definition or editable draft |
| CourseCategory | Academy-local category hierarchy |
| Subject | Academy-local academic classification |

A CourseVersion owns its complete curriculum tree:

```text
CourseVersion
├── LearningOutcomes
└── Curriculum
    └── Sections
        └── Lessons
            └── ContentBlocks
```

The curriculum is not independently persisted as unrelated aggregate roots in the initial design. This keeps publication and curriculum consistency within one version boundary.

### 3.1 Course Aggregate

Course is the stable identity of a learning product.

It owns:

- AcademyId.
- CourseId.
- CourseCode, when configured.
- Stable metadata.
- Classification references.
- Catalog visibility.
- Course lifecycle state.
- Version sequence metadata.
- Current published version reference.
- Audit metadata.

Course does not own the full curriculum tree directly.

### 3.2 CourseVersion Aggregate

CourseVersion is the versioned learning definition.

It owns:

- Version identity.
- Version number.
- Version-specific metadata.
- Learning outcomes.
- Curriculum.
- Publication metadata.
- Version lifecycle state.
- Change summary.
- Concurrency version.

A CourseVersion is created and accessed through its owning Course identity.

It must not be modified independently of its Course ownership context.

### 3.3 CourseCategory Aggregate

CourseCategory owns:

- Category identity.
- Academy ownership.
- Name and description.
- Parent category reference.
- Display order.
- Lifecycle state.

Parent-child integrity is enforced within the same Academy.

### 3.4 Subject Aggregate

Subject owns:

- Subject identity.
- Academy ownership.
- Name and description.
- Optional classification code.
- Lifecycle state.

A Course may reference multiple Subjects.

---

## 4. Domain Entities

### 4.1 Course

**Aggregate Root:** Yes

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Course identifier |
| AcademyId | Guid | Owning Academy |
| Code | string? | Optional Academy-local code |
| Title | string | Stable course title |
| Summary | string? | Short description |
| Description | string? | General description |
| Language | string | BCP 47 language tag |
| DifficultyLevel | enum/value | Course difficulty |
| IntendedAudience | string? | Intended learner audience |
| EstimatedEffortMinutes | int? | Estimated learner effort |
| CategoryIds | collection | Academy-local category references |
| SubjectIds | collection | Academy-local subject references |
| Visibility | enum | Private, Academy, Public |
| Status | enum | Draft, Published, Archived |
| CurrentPublishedVersionId | Guid? | Current published version |
| NextVersionNumber | int | Next available version number |
| CreatedAtUtc | DateTimeOffset | Creation timestamp |
| CreatedBy | Guid | Creating actor |
| UpdatedAtUtc | DateTimeOffset | Last update timestamp |
| UpdatedBy | Guid | Last updating actor |
| RowVersion | concurrency token | Optimistic concurrency |

#### Course Rules

1. A Course belongs to exactly one Academy.
2. Academy ownership cannot be changed through ordinary update operations.
3. Course title is not globally unique.
4. Course code uniqueness is optional and controlled by Academy policy.
5. Category and subject references must belong to the same Academy.
6. CurrentPublishedVersionId must reference a version belonging to this Course.
7. Archiving a Course must preserve historical versions.
8. A Course must not directly contain learner progress or enrollment information.
9. Course metadata changes must not mutate published version content.
10. The Course aggregate must not contain unbounded curriculum collections.

### 4.2 CourseVersion

**Aggregate Root:** Yes

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Version identifier |
| AcademyId | Guid | Owning Academy |
| CourseId | Guid | Owning Course |
| VersionNumber | int | Sequential version number |
| Title | string | Version-specific title |
| Summary | string? | Version-specific summary |
| Description | string? | Version-specific description |
| ChangeSummary | string? | Description of changes |
| Status | enum | Draft, Published, Retired, Abandoned |
| LearningOutcomes | collection | Version-owned outcomes |
| Curriculum | Curriculum | Version-owned curriculum |
| CreatedAtUtc | DateTimeOffset | Creation timestamp |
| CreatedBy | Guid | Author |
| PublishedAtUtc | DateTimeOffset? | Publication timestamp |
| PublishedBy | Guid? | Publishing actor |
| RetiredAtUtc | DateTimeOffset? | Retirement timestamp |
| RetiredBy | Guid? | Retirement actor |
| RowVersion | concurrency token | Optimistic concurrency |

#### CourseVersion Rules

1. A CourseVersion belongs to exactly one Course.
2. A version number is unique within its Course.
3. Version numbers are never reused.
4. A new Course begins with an initial draft version.
5. Only Draft versions are editable.
6. Published versions are immutable.
7. Retired versions are immutable.
8. Abandoned versions cannot be published.
9. A published version must have valid publication metadata.
10. Publication is an atomic operation.
11. Existing consumers may continue referencing retired versions.
12. A version must never reference curriculum elements from another version.
13. A version must never reference a Course from another Academy.
14. A CourseVersion cannot independently change its owning Course.

**Important:** `Abandoned` is included as an explicit terminal state for discarded drafts. It is distinct from `Retired`, which applies to previously published versions.

### 4.3 LearningOutcome

**Entity:** Owned by CourseVersion

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Outcome identifier |
| Statement | string | Measurable learning result |
| Description | string? | Additional explanation |
| DisplayOrder | int | Presentation order |
| ProficiencyLevel | string? | Optional expected level |

Rules:

- Every outcome belongs to one CourseVersion.
- Outcome identifiers are unique within the version.
- Published outcomes cannot be modified.
- Display order must be deterministic.
- Optional lesson associations must reference lessons in the same version.

### 4.4 Curriculum

**Entity / Owned Component:** Owned by CourseVersion

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Curriculum identifier |
| Title | string? | Optional curriculum title |
| Description | string? | Optional introduction |
| Sections | collection | Ordered sections |

Rules:

- A CourseVersion has one curriculum.
- Curriculum belongs to one CourseVersion.
- Curriculum cannot be transferred between versions.
- Published curriculum is immutable.
- An empty curriculum may exist in a draft.
- Publication validation enforces minimum curriculum requirements.

### 4.5 Section

**Entity:** Owned by Curriculum

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Section identifier |
| Title | string | Section title |
| Description | string? | Section description |
| DisplayOrder | int | Ordering |
| EstimatedDurationMinutes | int? | Optional estimated duration |
| Lessons | collection | Ordered lessons |

Rules:

- A section belongs to one curriculum.
- A section cannot belong to multiple versions.
- Section ordering must be deterministic.
- Section deletion is permitted only while the owning version is Draft.
- A published section cannot be modified.

### 4.6 Lesson

**Entity:** Owned by Section

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Lesson identifier |
| Title | string | Lesson title |
| Description | string? | Lesson introduction |
| LessonType | enum | Initial supported lesson type |
| DisplayOrder | int | Ordering |
| EstimatedDurationMinutes | int? | Estimated duration |
| ContentBlocks | collection | Ordered content |
| LearningOutcomeIds | collection | Optional outcome associations |

Initial lesson types:

- Standard.
- Practical.
- Reading.
- Media.

This list is intentionally small. Additional types must be introduced only when they require distinct domain behavior.

Rules:

- A lesson belongs to exactly one section.
- A lesson's outcome associations must belong to the same CourseVersion.
- Content blocks belong to exactly one lesson.
- Published lessons cannot be modified.
- Lesson ordering must be deterministic.

### 4.7 ContentBlock

**Entity / Owned Component:** Owned by Lesson

Fields:

| Field | Type | Description |
|---|---|---|
| Id | Guid | Content block identifier |
| Type | enum | Supported content type |
| DisplayOrder | int | Ordering |
| SchemaVersion | int | Content schema version |
| Payload | structured value | Type-specific content |
| CreatedAtUtc | DateTimeOffset | Creation timestamp |
| UpdatedAtUtc | DateTimeOffset | Last update timestamp |

Initial content types:

- RichText.
- ExternalLink.
- FileReference.
- ImageReference.
- VideoReference.
- EmbeddedMediaReference.

Rules:

1. Payload must match the declared content type.
2. Payload must pass type-specific validation.
3. Content block ordering must be deterministic.
4. FileReference must reference an asset owned by Files.
5. ContentBlock must not store physical file binaries.
6. External URLs must follow the supported URL validation policy.
7. Embedded media must use an approved representation.
8. Published content blocks are immutable.
9. SchemaVersion enables controlled evolution of structured content.
10. Rendering untrusted rich text must use a secure rendering and sanitization policy.

---

## 5. Classification Entities

### 5.1 CourseCategory

**Aggregate Root:** Yes

Fields:

- Id.
- AcademyId.
- Name.
- Description.
- ParentCategoryId.
- DisplayOrder.
- Status.
- CreatedAtUtc.
- UpdatedAtUtc.
- RowVersion.

Rules:

1. A category belongs to exactly one Academy.
2. Parent category must belong to the same Academy.
3. A category cannot be its own parent.
4. Circular hierarchy is prohibited.
5. Category names are subject to Academy-specific uniqueness policy.
6. Archived categories remain available for historical references.
7. Archiving a category must not automatically archive its courses.
8. Category deletion must not break existing course references.

### 5.2 Subject

**Aggregate Root:** Yes

Fields:

- Id.
- AcademyId.
- Code.
- Name.
- Description.
- Status.
- CreatedAtUtc.
- UpdatedAtUtc.
- RowVersion.

Rules:

1. Subject belongs to exactly one Academy.
2. Subject code uniqueness is controlled by Academy policy.
3. A Course may reference multiple subjects.
4. Archived subjects remain identifiable for historical records.
5. Subject archival does not automatically archive associated courses.

### 5.3 Classification Associations

The Course aggregate maintains classification associations.

Conceptually:

```text
Course
├── CourseCategoryAssignment
└── CourseSubjectAssignment
```

These associations must preserve Academy ownership and prevent references to foreign Academy records.

---

## 6. Value Objects

### 6.1 CourseCode

Encapsulates an optional course code.

Validation:

- Non-empty when supplied.
- Length within configured limits.
- Normalized according to Academy code policy.
- Comparison semantics must be consistent.

### 6.2 CourseLanguage

Represents a valid BCP 47 language tag.

Examples:

- en.
- en-US.
- ar.
- ar-EG.

### 6.3 DifficultyLevel

Initial values:

- Beginner.
- Intermediate.
- Advanced.
- AllLevels.

The model must allow controlled extension without storing arbitrary inconsistent labels.

### 6.4 CourseVisibility

Values:

- Private.
- Academy.
- Public.

Visibility controls catalog discovery only. It does not establish authorization.

### 6.5 VersionNumber

Represents a positive sequential version number within a Course.

Version numbers cannot be reused after an abandoned draft.

### 6.6 DisplayOrder

Represents a non-negative ordering value within a defined parent collection.

The implementation must define deterministic ordering and handle concurrent reordering safely.

### 6.7 ContentPayload

Represents structured content specific to a ContentBlock type.

It must:

- Have a declared schema version.
- Pass type-specific validation.
- Avoid arbitrary executable content.
- Avoid storing file binaries.
- Be safely rendered by consumers.

---

## 7. Aggregate Relationships

```text
Academy
  |
  | owns
  v
Course
  |
  | has versions
  v
CourseVersion
  |
  +---- LearningOutcome
  |
  +---- Curriculum
          |
          +---- Section
                  |
                  +---- Lesson
                          |
                          +---- ContentBlock

Academy
  |
  +---- CourseCategory
  |
  +---- Subject

Course
  |
  +---- Category assignments
  |
  +---- Subject assignments
```

External relationships:

```text
CourseVersion
      |
      | referenced by
      v
CourseOffering (Offerings Context)

CourseVersion
      |
      | consumed by
      v
Learning Delivery (Learning Context)

ContentBlock
      |
      | references
      v
File Asset (Files Context)

Course metadata / attribution
      |
      | references actor identity
      v
Academy IAM / People
```

These are logical relationships. They do not authorize direct persistence access across bounded contexts.

---

## 8. Domain Invariants

The following invariants must be enforced by domain and application boundaries.

### Ownership

- Every Course has one Academy owner.
- Every CourseVersion belongs to its Course.
- Every category and subject belongs to one Academy.
- Every curriculum element belongs to one CourseVersion.
- Every lesson belongs to one section.
- Every content block belongs to one lesson.
- Cross-Academy references are rejected.

### Version Integrity

- Version numbers are unique within a Course.
- Version numbers are never reused.
- Published versions are immutable.
- Retired versions are immutable.
- Abandoned versions cannot be published.
- A Course's current published version must belong to it.
- Publication validation occurs before publication.
- Publication is atomic.
- Existing consumer references remain stable.

### Curriculum Integrity

- Section order is deterministic.
- Lesson order is deterministic within its section.
- Content block order is deterministic within its lesson.
- Learning outcome associations reference outcomes in the same version.
- Content block payloads must match their declared types.

### Classification Integrity

- Category parent references remain within the same Academy.
- Category cycles are prohibited.
- Course classifications remain Academy-local.
- Archival does not invalidate historical references.

### Security

- Academy ownership is established from trusted context.
- Protected operations require Academy IAM authorization.
- Visibility does not grant access.
- Draft content is not exposed through learner discovery.
- Published content access is subject to the applicable access policy.

---

## 9. Domain Events

Initial domain events:

| Event | Trigger |
|---|---|
| CourseCreated | Course created |
| CourseMetadataUpdated | Stable metadata changed |
| CourseArchived | Course archived |
| CourseRestored | Archived Course restored |
| CourseVersionCreated | Draft version created |
| CourseVersionUpdated | Draft version changed |
| CourseVersionAbandoned | Draft abandoned |
| CourseVersionPublished | Draft successfully published |
| CourseVersionRetired | Published version superseded |
| CourseVisibilityChanged | Visibility changed |
| CourseCategoryCreated | Category created |
| CourseCategoryUpdated | Category updated |
| CourseCategoryArchived | Category archived |
| SubjectCreated | Subject created |
| SubjectUpdated | Subject updated |
| SubjectArchived | Subject archived |

Events should contain:

- EventId.
- AcademyId.
- AggregateId.
- AggregateVersion where applicable.
- OccurredAtUtc.
- ActorId where appropriate.
- CorrelationId.
- SchemaVersion.

Events must not contain unnecessary personal information or full curriculum payloads when stable references are sufficient.

The Outbox pattern guarantees durable event publication.

Consumers must support idempotent processing.

---

## 10. Cross-Context Ownership Rules

| Concern | Owner | Catalog Responsibility |
|---|---|---|
| Academy lifecycle | Tenancy | Validate trusted Academy context |
| Accounts and permissions | Academy IAM | Consume authorization |
| People and profiles | People | Reference stable actor/person identifiers |
| Physical assets | Files | Store and validate asset references |
| Course delivery | Offerings | Expose published course versions |
| Teaching assignment | Teaching | No ownership |
| Enrollment | Enrollment | No ownership |
| Learner progress | Learning | Provide immutable curriculum definitions |
| Assessment execution | Assessment | No ownership |
| Billing | Subscription & Billing | Respect externally supplied entitlements where required |

No module may modify Catalog-owned entities through another module's database context.

---

## 11. Persistence Considerations

### 11.1 Academy Database

All Catalog & Curriculum authoritative data resides in the owning Academy database.

The module must not write course content into the Control Plane database.

### 11.2 Identity Strategy

Course, CourseVersion, CourseCategory, Subject, Section, Lesson, and ContentBlock identifiers use stable identifiers.

The initial recommendation is Guid identifiers.

### 11.3 Concurrency

Mutable aggregates use optimistic concurrency.

Concurrent edits to a draft must return an explicit conflict rather than silently overwrite another update.

Version number allocation must be safe under concurrent draft creation.

### 11.4 Referential Integrity

Where practical, database constraints should enforce:

- CourseVersion → Course ownership.
- Course → current published version ownership.
- Curriculum element parent relationships.
- Academy-local classification relationships.
- Unique version number per Course.

Composite ownership-aware foreign keys should be considered to prevent cross-Academy and cross-version references.

### 11.5 Published Content

Published versions must be immutable through supported application commands.

The implementation should additionally consider database-level safeguards for critical immutability guarantees.

### 11.6 Large Content

The model must avoid unbounded aggregate loading.

If curriculum content grows beyond practical aggregate boundaries, the design may introduce controlled internal persistence partitions while preserving CourseVersion as the publication consistency boundary.

---

## 12. Security and Authorization

The module uses Academy IAM.

Initial permission namespaces:

- `catalog.courses`
- `catalog.course-versions`
- `catalog.categories`
- `catalog.subjects`
- `catalog.curriculum`
- `catalog.publication`
- `catalog.discovery`

Authorization must evaluate:

1. Authenticated actor.
2. Active Academy membership.
3. Required permission.
4. Applicable scope.
5. Resource ownership.
6. Course lifecycle state.
7. Requested operation.

The module must fail closed when context or authorization cannot be established.

---

## 13. Design Constraints and Deferred Concepts

The initial design deliberately avoids:

- A global course marketplace.
- Cross-Academy course ownership.
- Course inheritance between Academies.
- Automatic synchronization between duplicate courses.
- Multiple simultaneous active draft versions.
- Arbitrary executable lesson content.
- A generic plugin system for content blocks.
- Complex prerequisite graphs.
- Automatic migration of existing offerings to new versions.
- Independent curriculum versioning outside CourseVersion.

These capabilities require separate design decisions and must not be introduced implicitly.

---

## 14. Open Domain Decisions

| ID | Decision | Initial Direction |
|---|---|---|
| CAT-DOM-001 | Multiple active drafts | One active draft per Course initially |
| CAT-DOM-002 | Course metadata versioning | Stable metadata on Course; learning metadata on CourseVersion |
| CAT-DOM-003 | Curriculum root | One Curriculum per CourseVersion |
| CAT-DOM-004 | Lesson content model | Structured ContentBlocks |
| CAT-DOM-005 | Rich text format | Versioned structured document format |
| CAT-DOM-006 | Lesson prerequisites | Deferred |
| CAT-DOM-007 | Course prerequisite graph | Deferred |
| CAT-DOM-008 | Category hierarchy | Bounded and Academy-local |
| CAT-DOM-009 | Subject associations | Many-to-many |
| CAT-DOM-010 | Version retention | Retain while referenced and under retention policy |
| CAT-DOM-011 | File deletion behavior | Explicit unavailable/revoked reference state |
| CAT-DOM-012 | Publication policy | Academy-configurable with safe defaults |
| CAT-DOM-013 | Draft collaboration | Optimistic concurrency |
| CAT-DOM-014 | Version diff | Structural and metadata comparison |
| CAT-DOM-015 | Course ownership transfer | No ordinary transfer |
| CAT-DOM-016 | Content schema migration | Explicit versioned migration |

---

## 15. Testing Requirements

Domain tests must cover:

- Course creation and ownership.
- Course lifecycle.
- Version number allocation.
- Published version immutability.
- Draft abandonment.
- Publication transitions.
- Course current-version consistency.
- Curriculum parent integrity.
- Lesson and content ordering.
- Outcome associations.
- Category cycle prevention.
- Academy-local classification.

Application tests must cover:

- Trusted Academy context.
- Authorization and resource scopes.
- Cross-Academy reference rejection.
- Concurrent editing.
- Publication atomicity.
- Event persistence.
- Idempotent workflows.

Integration tests must cover:

- Academy IAM.
- Tenancy.
- Files.
- Offerings.
- Learning.
- Outbox and event consumers.

Architecture tests must verify module boundaries and prohibit direct persistence access into other bounded contexts.

---

## 16. Document Control

| Version | Status | Description |
|---|---|---|
| 0.1 | Initial Draft | Defines Catalog & Curriculum aggregates, entities, relationships, and invariants |

