# Catalog & Curriculum — Persistence and Consistency Design

**Document ID:** COH-ARCH-CATALOG-PERSISTENCE  
**Version:** 0.1  
**Status:** Architecture Baseline  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio

---

## 1. Purpose

This document defines the persistence architecture and consistency requirements for the Catalog & Curriculum module.

It establishes:

- Database ownership.
- Aggregate persistence boundaries.
- Relational storage strategy.
- EF Core mapping responsibilities.
- PostgreSQL constraints and indexes.
- CourseVersion lifecycle consistency.
- Transaction coordination.
- Concurrency control.
- Historical data preservation.
- Outbox persistence.
- Query-side persistence.
- Testing requirements.

The design must preserve the Catalog domain model while supporting reliable Course publication and historical curriculum references.

---

## 2. Database Ownership

### 2.1 Academy Database

Catalog data belongs to the corresponding Academy Database.

Each Academy has an independent database.

Catalog must not store Academy-owned Course or curriculum records in the Control Plane Database.

### 2.2 Data Ownership

Catalog owns its persistence structures, including:

- Courses.
- CourseVersions.
- LearningOutcomes.
- Curriculum.
- Sections.
- Lessons.
- ContentBlocks.
- CourseCategories.
- Subjects.
- Catalog-owned Outbox messages.

Other modules must not directly query or modify these tables.

### 2.3 Academy Context

Catalog operations must execute within an established Academy context.

AcademyId remains an explicit ownership attribute where required by the domain and persistence model.

Even when each database belongs to one Academy, explicit ownership information provides:

- Clear domain ownership.
- Additional integrity checks.
- Consistent application contracts.
- Safer migration and data export.
- Better support for future deployment models.

Database isolation does not replace application authorization.

---

## 3. Aggregate Persistence Boundaries

Catalog uses separate Aggregate Roots for Course and CourseVersion.

### 3.1 Course Aggregate

Course owns:

- Stable Course identity.
- Academy ownership.
- CourseCode.
- Stable Course metadata.
- Classification references.
- Visibility.
- Course lifecycle.
- Current Published CourseVersion reference.
- Version sequence allocation state.

Course does not own the entire curriculum object graph.

### 3.2 CourseVersion Aggregate

CourseVersion owns:

- Version number.
- Version-specific metadata.
- Learning outcomes.
- Curriculum structure.
- Sections.
- Lessons.
- Content blocks.
- Publication lifecycle.
- Version-specific timestamps and metadata.

The curriculum hierarchy belongs to its CourseVersion.

### 3.3 Curriculum Children

The following are children of CourseVersion:

- LearningOutcome.
- Curriculum.
- Section.
- Lesson.
- ContentBlock.

They are persisted as part of the CourseVersion aggregate.

They are not independently managed Aggregate Roots.

Their lifecycle is controlled by the owning CourseVersion.

### 3.4 Classification Aggregates

CourseCategory and Subject remain independent Academy-owned Aggregate Roots.

Course references classifications through identifiers and explicit relationships.

Classification lifecycle and integrity are controlled by Catalog.

---

## 4. Relational Storage Strategy

The initial implementation uses:

- PostgreSQL.
- Entity Framework Core.
- Explicit entity configurations.
- Relational persistence for aggregate structures.
- JSONB only for suitable structured payloads.

### 4.1 Proposed Tables

| Table | Responsibility |
|---|---|
| Courses | Stable Course identity, metadata, lifecycle |
| CourseVersions | Version identity, lifecycle, metadata |
| LearningOutcomes | Version-owned learning outcomes |
| Curricula | Version-owned curriculum structure |
| Sections | Curriculum sections |
| Lessons | Section-owned lessons |
| ContentBlocks | Lesson-owned content blocks |
| CourseCategories | Academy-owned categories |
| Subjects | Academy-owned subjects |
| CourseCategoryAssignments | Course-to-category relationships |
| CourseSubjectAssignments | Course-to-subject relationships |
| OutboxMessages | Durable integration event delivery |

The exact physical names may follow the Cohesio database naming convention.

### 4.2 Relational Curriculum Structure

Curriculum hierarchy should use normalized relational tables.

This supports:

- Independent ordering.
- Referential integrity.
- Efficient filtering.
- Targeted loading.
- Structured validation.
- Future curriculum analytics.

A complete CourseVersion aggregate does not need to be loaded for every read operation.

### 4.3 Content Payload Storage

ContentBlock metadata and relationships remain relational.

The content payload may use PostgreSQL JSONB where the content type requires flexible structured data.

Examples include:

- Rich text document structure.
- Embedded media configuration.
- Structured interactive content.
- Provider-specific presentation metadata.

JSONB must not become a replacement for relational ownership, lifecycle, or identity.

Payloads must have explicit schemas and validation rules.

### 4.4 File References

ContentBlocks may reference Files resources.

Catalog stores stable file identifiers and the minimum metadata required by its domain.

Catalog does not store file binaries.

File access remains independently authorized through the Files module.

---

## 5. Entity Framework Core Mapping

### 5.1 Explicit Configurations

Each persisted entity must have an explicit EF Core configuration.

Configurations should define:

- Table names.
- Primary and alternate keys.
- Column types.
- Maximum lengths.
- Required and optional fields.
- Value conversions.
- Relationships.
- Delete behaviors.
- Indexes.
- Concurrency tokens.

Avoid relying on conventions for important domain constraints.

### 5.2 Aggregate Mapping

Each Aggregate Root has a repository responsible for loading and persisting its aggregate.

Child entities are mapped through the owning aggregate.

The Infrastructure layer owns EF Core implementation details.

The Domain and Application layers must not depend on EF Core.

### 5.3 Strongly Typed IDs

Catalog identifiers must follow the Cohesio strongly typed ID standard.

Examples:

- CourseId.
- CourseVersionId.
- CourseCategoryId.
- SubjectId.
- SectionId.
- LessonId.

IDs should be represented as value types where appropriate.

EF Core conversions map them to the underlying PostgreSQL column types.

The implementation should centralize reusable conversions and conventions rather than duplicating mapping code across entities.

### 5.4 Value Object Mapping

Domain value objects such as:

- CourseCode.
- CourseLanguage.
- DifficultyLevel.
- VersionNumber.
- DisplayOrder.
- CourseVisibility.

Must be mapped according to their intended semantics.

Use value conversions for single-column value objects.

Use owned or complex mappings where a value object genuinely contains multiple persisted properties.

Do not turn every value object into a separate table automatically.

---

## 6. Primary and Foreign Keys

### 6.1 Course

Course has a stable primary key.

CourseCode uniqueness must be enforced within the applicable Academy ownership boundary.

### 6.2 CourseVersion

CourseVersion has its own primary key and references its owning Course.

A CourseVersion must never be associated with a different Course after creation.

### 6.3 Current Published Version Reference

Courses may store a nullable CurrentPublishedVersionId.

The reference must point to a CourseVersion belonging to the same Course.

The persistence design should enforce this relationship using a composite foreign key where supported:

- Courses: (CourseId, CurrentPublishedVersionId).
- CourseVersions: (CourseId, CourseVersionId).

The CourseVersion table must expose the corresponding alternate key or unique constraint.

The nullable reference permits a Course to exist without a Published version.

Creation can proceed in this order:

1. Insert Course with no current Published version.
2. Insert its initial Draft CourseVersion.
3. Commit both aggregate changes.

Publication updates the reference within the publication transaction.

The database relationship protects ownership consistency, while aggregate and application logic enforce that the referenced version is actually Published.

### 6.4 Curriculum Relationships

Foreign keys must preserve the curriculum hierarchy:

```text
Course
  └── CourseVersion
       ├── LearningOutcomes
       └── Curriculum
            └── Sections
                 └── Lessons
                      └── ContentBlocks
```

Child records must not survive independently of their owning CourseVersion.

Cascade deletion may be used for controlled deletion of eligible Draft-owned children, but not as a general mechanism for deleting published historical data.

---

## 7. Database Constraints and Indexes

Important domain invariants must be protected by database constraints wherever possible.

### 7.1 CourseCode Uniqueness

Enforce uniqueness for the applicable Academy and normalized CourseCode combination.

The normalization and case-sensitivity policy must be consistent between application validation and database indexing.

### 7.2 Version Number Uniqueness

Create a unique constraint on:

`(CourseId, VersionNumber)`

This prevents duplicate version numbers for a Course.

Version numbers are never reused after abandonment or retirement.

### 7.3 Single Active Draft

Create a PostgreSQL partial unique index on CourseId for CourseVersions whose status is Draft.

Conceptually:

```sql
CREATE UNIQUE INDEX ux_course_versions_one_draft
ON course_versions (course_id)
WHERE status = 'Draft';
```

This enforces at most one Draft per Course.

### 7.4 Single Current Published Version

Create a partial unique index on CourseId for CourseVersions whose status is Published.

Conceptually:

```sql
CREATE UNIQUE INDEX ux_course_versions_one_published
ON course_versions (course_id)
WHERE status = 'Published';
```

This enforces at most one Published version per Course.

The lifecycle and Course current-version reference must remain consistent with this constraint.

### 7.5 Relationship Integrity

Foreign keys must protect:

- CourseVersion-to-Course ownership.
- Curriculum child ownership.
- Course classification relationships.
- Current Published version ownership.
- Outbox message identity and persistence.

### 7.6 Indexing Strategy

Initial indexes should support:

- Academy and Course lookup.
- CourseCode lookup.
- Course lifecycle filtering.
- CourseVersion history.
- CourseVersion status lookup.
- Section and Lesson ordering.
- Category and Subject lookup.
- Course classification filtering.
- Outbox pending-message retrieval.

Additional indexes must be driven by actual query patterns and measured performance.

Avoid indexing every field without a demonstrated need.

---

## 8. Course and CourseVersion Transaction Coordination

Course and CourseVersion are separate Aggregate Roots.

The Application layer coordinates operations involving both.

### 8.1 Shared Database Transaction

When an operation changes multiple Catalog aggregates, the changes must participate in one database transaction where atomic consistency is required.

Examples:

- Course creation with initial Draft.
- Draft creation and version sequence allocation.
- Publication.
- Retirement of the current Published version.

### 8.2 Unit of Work

The Application layer uses the shared Unit of Work abstraction.

Infrastructure implements it using EF Core and the configured relational transaction.

The Unit of Work coordinates:

- Aggregate persistence.
- Transaction boundaries.
- Domain-event collection and dispatch.
- Outbox persistence.
- Commit and rollback.

The Application layer must not manually manipulate EF Core transactions.

### 8.3 Domain Event Coordination

Domain events are collected from the affected aggregates.

Internal domain handlers execute according to the shared BuildingBlocks transaction model.

Relevant integration events are converted into Outbox messages.

All changes requiring atomic persistence must commit together.

If an internal handler or persistence operation fails, the transaction must roll back.

---

## 9. Publication Transaction

Publishing a CourseVersion is the most important multi-aggregate operation in Catalog.

### 9.1 Preconditions

Before publication:

- Course must be Active.
- Target CourseVersion must belong to the Course.
- Target CourseVersion must be Draft.
- Draft publication validation must succeed.
- No conflicting publication operation may have completed.
- Required authorization must be satisfied.

### 9.2 Transaction Workflow

```text
BEGIN TRANSACTION

1. Load Course.
2. Load target Draft CourseVersion.
3. Load previous Published CourseVersion, if present.
4. Verify ownership and lifecycle.
5. Revalidate publication requirements.
6. Verify concurrency conditions.
7. Retire previous Published CourseVersion.
8. Publish target CourseVersion.
9. Update Course.CurrentPublishedVersionId.
10. Persist domain changes.
11. Persist Outbox messages.

COMMIT
```

The implementation may order persistence operations according to its transaction and constraint requirements.

### 9.3 Atomicity

The operation must not expose an intermediate committed state where:

- The old version is retired but the new version is not published.
- The new version is published but the Course points to an unrelated version.
- The Course references a version that belongs to another Course.
- The publication event is missing after a successful commit.

All publication changes and corresponding Outbox messages must be committed atomically.

### 9.4 Rollback

If any step fails:

- The previous version remains Published.
- The target version remains Draft.
- The Course current Published reference remains unchanged.
- No publication integration event is committed.

### 9.5 Concurrent Publication

Concurrent attempts to publish different Drafts for the same Course must not produce two Published versions.

The implementation must use transaction isolation, locking, concurrency checks, and database constraints as appropriate.

A losing operation must return a meaningful conflict Result.

---

## 10. Version Sequence Allocation

Version numbers are sequential and never reused.

The Course aggregate owns version sequence allocation state.

Draft creation must allocate the next available version number safely.

### 10.1 Concurrency

Concurrent Draft creation must not allocate the same version number.

The implementation should use aggregate concurrency control when updating the sequence.

The unique `(CourseId, VersionNumber)` constraint is the final persistence safeguard.

### 10.2 Abandoned Versions

Abandoning a Draft does not free its version number.

The next Draft receives the next sequential number.

### 10.3 Historical Preservation

Retired and Abandoned versions remain in persistence.

Their identifiers and version numbers are never reassigned.

---

## 11. Concurrency Control

### 11.1 Aggregate Concurrency

Course and CourseVersion require concurrency protection for operations that can conflict.

Examples:

- Updating Course metadata.
- Creating a Draft.
- Editing a Draft.
- Publishing.
- Retiring a version.
- Archiving a Course.

### 11.2 PostgreSQL Strategy

Concurrency tokens must be compatible with PostgreSQL and the selected EF Core provider.

Possible implementation choices include:

- Application-managed concurrency tokens.
- Provider-supported PostgreSQL system-column concurrency mapping.

The initial implementation should select one consistent strategy and apply it explicitly.

Do not assume SQL Server's `rowversion` behavior exists in PostgreSQL.

### 11.3 Conflict Handling

A concurrency conflict representing an expected business or operational conflict must be translated into a stable Result error.

Unexpected database or infrastructure failures remain exceptions.

### 11.4 Race Protection

Database constraints remain necessary even when application-level checks exist.

An application check alone cannot safely enforce uniqueness under concurrent requests.

---

## 12. Published Version Immutability

Published CourseVersions are immutable.

Retired CourseVersions are also immutable.

The application and domain layers must reject modification attempts.

Infrastructure should provide additional safeguards where appropriate.

### 12.1 Allowed Changes

Lifecycle transitions may update lifecycle-related metadata, such as:

- Status.
- PublishedAtUtc.
- RetiredAtUtc.
- Relevant audit fields.

These changes must follow the lifecycle rules.

### 12.2 Prohibited Changes

The following must not change after publication:

- Learning outcomes.
- Curriculum structure.
- Sections.
- Lessons.
- Content blocks.
- Version-specific educational metadata.

Corrections require a new Draft CourseVersion.

### 12.3 Historical References

Existing CourseOfferings may continue referencing Retired versions.

Historical Learning records must preserve the exact CourseVersion used for delivery.

Retirement must not trigger physical deletion.

---

## 13. Deletion and Retention

### 13.1 Physical Deletion

Physical deletion is not the normal lifecycle operation for Courses or CourseVersions.

Course archival and version retirement are preferred.

### 13.2 Published Data

Published or historically referenced CourseVersions must not be physically deleted through ordinary application operations.

### 13.3 Draft Cleanup

Abandoned Draft retention and eventual cleanup require an explicit retention policy.

A cleanup process must verify that the Draft has no protected references or retention obligations.

### 13.4 Classification Deletion

Classification archival must preserve historical references.

Physical deletion must be restricted when existing Course assignments or historical records depend on the classification.

### 13.5 Audit Preservation

Deletion or archival must respect the shared audit and retention policies.

---

## 14. Outbox Persistence

Catalog uses the shared transactional Outbox mechanism.

Outbox messages belong to the Academy Database.

### 14.1 Atomic Persistence

Catalog state changes and corresponding Outbox messages must commit within the same transaction.

### 14.2 Message Contents

Messages contain:

- Event identifier.
- Event type.
- Event schema version.
- Academy context.
- Aggregate identifier.
- Payload.
- Creation timestamp.
- Delivery state and retry metadata.

The exact Outbox schema is owned by shared BuildingBlocks.

### 14.3 Dispatch

A background dispatcher retrieves pending messages and publishes them through the configured transport.

Delivery is assumed to be at least once.

### 14.4 Consumer Reliability

Consumers must use Inbox or equivalent idempotency mechanisms.

Duplicate messages must not produce duplicate business effects.

Failed messages must support retries and eventual dead-letter handling.

### 14.5 Outbox Ownership

Catalog does not implement a separate Outbox framework.

It uses the shared BuildingBlocks Infrastructure implementation.

---

## 15. Query-Side Persistence

Queries use read-only projections.

### 15.1 EF Core

EF Core queries must use no-tracking behavior where appropriate.

Projection should select only the required columns.

Avoid loading complete aggregate graphs for list and search operations.

### 15.2 Dapper

Dapper may be used for complex projections or performance-sensitive read operations.

It remains an Infrastructure implementation detail.

### 15.3 Query Consistency

The initial implementation reads from the Academy's primary database.

Independent read replicas and separately maintained search indexes are future optimizations.

Queries requiring current authoritative lifecycle state must not rely solely on stale projections.

### 15.4 Search

Initial discovery may use relational search capabilities.

Dedicated search infrastructure may be introduced when requirements and measured scale justify it.

---

## 16. Migration Strategy

Database schema changes must use versioned migrations.

### 16.1 Migration Requirements

Migrations must:

- Be deterministic.
- Preserve existing data.
- Include necessary indexes and constraints.
- Avoid destructive changes without an approved migration plan.
- Support the Academy database provisioning process.

### 16.2 Multi-Academy Deployment

Catalog schema migrations must be compatible with the platform's Academy database provisioning and upgrade process.

A migration must not assume that all Academy databases can be updated atomically.

The platform must track migration state and handle partial deployment failures.

### 16.3 Backward Compatibility

Where application deployment and database migration are not simultaneous, changes must use an appropriate expand-and-contract strategy.

---

## 17. Testing Requirements

### 17.1 Mapping Tests

Verify:

- Strongly typed ID conversions.
- Value object conversions.
- Aggregate relationship mapping.
- Delete behavior.
- JSONB payload mapping.
- Required and optional fields.

### 17.2 Constraint Tests

Verify:

- CourseCode uniqueness.
- CourseVersion number uniqueness.
- Single Draft constraint.
- Single Published constraint.
- Current Published version ownership.
- Curriculum foreign-key integrity.

### 17.3 Transaction Tests

Verify:

- Course creation and initial Draft are atomic.
- Draft creation and version allocation are atomic.
- Publication is atomic.
- Retirement is atomic.
- Outbox messages commit with aggregate changes.
- Failed transactions roll back completely.

### 17.4 Concurrency Tests

Verify:

- Concurrent Draft creation.
- Concurrent version sequence allocation.
- Concurrent publication.
- Concurrent Draft editing and publication.
- Conflicting Course lifecycle operations.

Tests must run against PostgreSQL-compatible behavior rather than relying exclusively on an in-memory database.

### 17.5 Historical Integrity Tests

Verify:

- Published versions cannot be edited.
- Retired versions cannot be edited.
- Existing Offerings preserve exact CourseVersion references.
- Archival does not delete historical records.
- New publication does not migrate existing Offerings.
- Abandoned version numbers are not reused.

### 17.6 Outbox Tests

Verify:

- Outbox atomicity.
- Retry behavior.
- Duplicate event handling.
- Failed dispatch recovery.
- Consumer idempotency.

---

## 18. Architectural Constraints

1. Each Academy owns its Catalog data in its Academy Database.
2. PostgreSQL is the initial relational database.
3. EF Core is the primary persistence technology.
4. Course and CourseVersion remain separate Aggregate Roots.
5. Curriculum children belong to CourseVersion.
6. Application coordinates multi-aggregate transactions.
7. Unit of Work owns transaction coordination.
8. Database constraints protect critical invariants.
9. Only one Draft and one Published version may exist per Course.
10. Version numbers are unique, sequential, and never reused.
11. Publication is atomic.
12. Published and Retired curriculum content is immutable.
13. Existing Offering references remain unchanged by new publication.
14. Historical records are preserved.
15. Outbox messages commit atomically with domain changes.
16. Queries use read-only projections.
17. Concurrency control must be PostgreSQL-compatible.
18. Cross-module database access is prohibited.

---

## 19. Outcome

The Catalog persistence architecture provides independent aggregate boundaries with coordinated transactional consistency.

Course and CourseVersion remain separate Aggregate Roots without sacrificing atomic publication.

PostgreSQL constraints protect important lifecycle and uniqueness invariants.

Historical versions remain stable for existing Offerings and Learning records.

The shared Unit of Work and Outbox infrastructure provide reliable transaction coordination and cross-module event delivery.
