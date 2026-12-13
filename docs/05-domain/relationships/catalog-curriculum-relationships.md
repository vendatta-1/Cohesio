# Catalog & Curriculum — Relationship Reference

**Status:** Accepted domain direction

## 1. Conceptual Model

```mermaid
erDiagram
    COURSE ||--o{ COURSE_VERSION : has
    COURSE_VERSION ||--o{ LEARNING_OUTCOME : defines
    COURSE_VERSION ||--o{ SECTION : contains
    SECTION ||--o{ LESSON : contains
    LESSON ||--o{ CONTENT_BLOCK : contains
    COURSE ||--o{ COURSE_CATEGORY_ASSIGNMENT : classified_by
    COURSE_CATEGORY ||--o{ COURSE_CATEGORY_ASSIGNMENT : classifies
```

## 2. Course → CourseVersion

- One Course may have many versions.
- Every CourseVersion belongs to exactly one Course.
- Course and CourseVersion are separate Aggregate Roots.
- Course coordinates the current published version reference.
- CourseVersion owns its curriculum structure.
- A version number is unique within its Course.
- A CourseVersion must never be reassigned to another Course.

## 3. CourseVersion → Curriculum Children

- One CourseVersion may contain many LearningOutcomes.
- One CourseVersion contains ordered Sections.
- One Section contains ordered Lessons.
- One Lesson contains ordered ContentBlocks.
- These are owned child entities, not independent aggregates in the initial model.
- Child mutations are allowed only while the owning CourseVersion is Draft.

## 4. Course → Classification

A Course may be associated with categories and subjects according to the Academy's classification model.

- Classification does not grant access.
- Classification does not imply Branch availability.
- Taxonomy hierarchy and multi-classification cardinality must follow the approved taxonomy design.

## 5. Course → Branch Availability

Branch availability is not owned by Catalog.

- Course Offering/availability capability owns Branch-Course availability.
- Catalog exposes validation/query contracts.
- A Branch may make a subset of Academy Courses available.
- Availability does not create a CourseOffering.

## 6. CourseVersion → CourseOffering

- An Offering references an exact CourseVersion.
- An Offering must not dynamically follow the Course's latest published version.
- Existing Offerings retain their historical CourseVersion reference.
- Catalog does not own Offering lifecycle.

## 7. Aggregate Boundaries

Course and CourseVersion are distinct aggregates. Operations spanning both must be coordinated by an Application use case and a local transaction.

CourseVersion's curriculum children are persisted as part of its aggregate consistency boundary.

## 8. Database Relationships

Catalog-owned FKs:
- CourseVersion → Course.
- LearningOutcome → CourseVersion.
- Section → CourseVersion.
- Lesson → Section.
- ContentBlock → Lesson.
- Course classification assignment → Course and classification.

Cross-module references:
- Offerings' CourseId and CourseVersionId are contract references.
- Do not create cross-module ownership or repository dependencies.
- If modules share one physical Academy database, module ownership still applies; no direct cross-module table access is permitted.

## 9. Historical Behavior

- Retired versions remain stored.
- Abandoned version numbers are not reused.
- Existing Offerings retain exact version references.
- Course archival does not delete curriculum history.
- Classification changes must not rewrite historical course version content.
