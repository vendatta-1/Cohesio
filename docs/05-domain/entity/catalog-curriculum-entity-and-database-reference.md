# Catalog & Curriculum — Entity and Database Reference

**Status:** Accepted milestone domain direction
**Database:** Academy Database
**Module:** Catalog & Curriculum

## 1. Responsibility

Owns the Academy's learning catalogue and course curriculum:
- Courses.
- Course versions.
- Curriculum structure.
- Learning outcomes.
- Course classification and discovery metadata.

It does not own:
- Branch availability of courses.
- Actual delivery instances.
- Cohorts or schedules.
- Enrollment or learner membership.
- Learning progress or grades.

## 2. Aggregate Roots

### 2.1 Course

**Identity:** `CourseId`  
**Type:** Aggregate Root

Represents the enduring identity of a course.

Responsibilities:
- Own course identity and metadata.
- Maintain lifecycle state.
- Coordinate version identity and current published version reference.
- Enforce rules around draft creation and archival.

Expected properties:
- `CourseId`
- `AcademyId`
- `Code` (uniqueness policy to be finalized)
- `Title`
- `Description`
- `Visibility`
- `Status`
- `CurrentPublishedVersionId` (nullable)
- Audit metadata
- `ConcurrencyVersion`

Visibility values represent discoverability, not authorization.

### 2.2 CourseVersion

**Identity:** `CourseVersionId`  
**Type:** Aggregate Root

Represents a versioned curriculum definition.

Expected properties:
- `CourseVersionId`
- `CourseId`
- `VersionNumber`
- `Status`
- `Title` or version-specific title snapshot where required
- `Description` or version-specific description snapshot where required
- Publication metadata
- Audit metadata
- `ConcurrencyVersion`

A published or retired version is immutable.

## 3. Child Entities and Curriculum Structure

The initial curriculum model includes:
- `LearningOutcome`
- `Section`
- `Lesson`
- `ContentBlock`

These are owned by a CourseVersion unless later requirements justify a separate aggregate.

Expected responsibilities:

### LearningOutcome
A measurable learning result associated with a version.

### Section
An ordered curriculum grouping within a version.

### Lesson
An ordered learning unit within a Section.

### ContentBlock
A typed content component within a Lesson.

Exact content block types, media metadata, external resource handling, and rich-text format require the curriculum content specification.

## 4. Classification Concepts

The module includes course classification and discovery concepts such as:
- CourseCategory.
- Subject/classification assignment.
- Course-to-category relationship.
- Course-to-subject relationship.

Exact taxonomy ownership and whether category hierarchies are independently managed must follow the approved classification design.

## 5. Strongly Typed IDs

Use Guid-backed IDs:
- `CourseId`
- `CourseVersionId`
- `LearningOutcomeId`
- `SectionId`
- `LessonId`
- `ContentBlockId`
- Classification IDs as appropriate.

## 6. Lifecycle Enumerations

### CourseStatus
- Active
- Archived

### CourseVersionStatus
- Draft
- Published
- Retired
- Abandoned

### CourseVisibility
- Private
- Academy
- Public

Visibility is not a substitute for permission checks.

## 7. Database Tables

Expected tables:

| Table | Purpose |
|---|---|
| `Courses` | Course identity and current lifecycle |
| `CourseVersions` | Versioned curriculum definitions |
| `LearningOutcomes` | Version-owned outcomes |
| `Sections` | Version-owned curriculum sections |
| `Lessons` | Section-owned lessons |
| `ContentBlocks` | Lesson-owned content components |
| `CourseCategories` | Category taxonomy |
| Course-category assignment table | Course classification |
| Subject/classification tables | Approved subject taxonomy and assignments |
| `OutboxMessages` | Reliable integration events |

Exact assignment table names depend on the final taxonomy model.

## 8. Required Constraints and Indexes

- Unique `(CourseId, VersionNumber)`.
- At most one active Draft per Course.
- At most one current Published version per Course.
- Published and Retired versions cannot be mutated through ordinary update paths.
- Ordered child collections require stable ordering rules.
- Foreign keys remain within Catalog-owned tables.
- Composite integrity should ensure the Course's current published version belongs to that Course.
- Use PostgreSQL partial unique indexes for Draft and Published uniqueness.
- Use an explicit application-managed `ConcurrencyVersion` unless provider-specific concurrency is deliberately selected.

The database cannot alone guarantee that a referenced version has Published status without additional enforcement; the application transaction must maintain that invariant.

## 9. Views

No required business-critical views are approved.

Potential read projections:
- Published course catalogue.
- Course curriculum outline.
- Academy course search.
- Course version history.

These are query optimizations and not authoritative domain state.

## 10. Functions and Stored Procedures

No required business stored procedures are approved.

Course publication and version allocation remain explicit application/domain workflows.

## 11. Triggers

No business lifecycle triggers are approved.

Do not implement publication, retirement, or archival through hidden triggers.

## 12. Background Jobs

No mandatory recurring job is currently established.

Potential future processes:
- Content/media validation.
- Search projection rebuilding.
- Publication-related indexing.
- Orphaned media reconciliation.

Each requires a separate approved requirement.

## 13. Outbox and Integration

Course publication and other relevant lifecycle changes must persist their Outbox messages atomically with the originating database transaction.

Offerings consumes Catalog contracts/events to validate exact published versions.

## 14. Audit and History

- All persisted entities use shared audit metadata.
- Published curriculum versions are immutable.
- Historical versions remain available for existing Offerings.
- Archiving a Course does not erase its historical versions or academic references.
