# Catalog & Curriculum — Business Rules Catalogue

**Status:** Accepted milestone decisions

## 1. Course Rules

### CAT-001 — Academy ownership
Every Course belongs to exactly one Academy.

- Enforcement: Domain + persistence.
- Error: `catalog.course.academy_required`.

### CAT-002 — Course lifecycle
A Course is Active or Archived.

- Archived Courses cannot receive ordinary new Offerings.
- Archival preserves historical versions and existing academic references.

### CAT-003 — Visibility is not authorization
Private, Academy, and Public visibility controls discoverability only.

- Authorization must still be evaluated independently.

## 2. Course Version Rules

### CAT-004 — Initial Draft
Creating a Course creates its first Draft CourseVersion.

### CAT-005 — Single active Draft
A Course may have at most one active Draft version.

- Enforcement: Course workflow + PostgreSQL partial unique index.
- Error: `catalog.course.draft_already_exists`.

### CAT-006 — Version allocation
Version numbers are unique and monotonically allocated within a Course.

- Abandoned version numbers are not reused.
- Concurrent version creation must be serialized or rejected safely.

### CAT-007 — Draft-only editing
Only Draft versions may be edited.

- Published, Retired, and Abandoned versions are immutable.
- Error: `catalog.course_version.not_editable`.

### CAT-008 — Publication validation
A Draft must pass all required curriculum validation before publication.

- Exact completeness rules belong to the approved curriculum validation specification.
- Error: `catalog.course_version.publication_validation_failed`.

### CAT-009 — Single current Published version
A Course has at most one current Published version.

### CAT-010 — Atomic publication
Publishing a new version retires the previous Published version, publishes the new version, updates the Course current published reference, and writes relevant Outbox messages in one transaction.

### CAT-011 — Retirement
Explicitly retiring the current Published version clears the Course current published reference.

Retirement does not automatically archive the Course or cancel existing Offerings.

### CAT-012 — No republishing retired versions
A Retired version cannot be republished.

### CAT-013 — Abandonment
An abandoned Draft remains historical and its version number is not reused.

## 3. Offering Compatibility Rules

### CAT-014 — Exact version reference
A CourseOffering must reference a specific published CourseVersion.

### CAT-015 — No silent version migration
Publishing a new CourseVersion does not silently change existing Offerings.

### CAT-016 — Archived Course restriction
An Archived Course cannot be used to create a new Offering through normal workflows.

Existing Offerings and historical academic records remain intact.

## 4. Branch Availability Rules

### CAT-017 — Availability is separate
A Course can exist in the Academy Catalog without being available to every Branch.

### CAT-018 — Availability does not imply delivery
Making a Course available to a Branch does not create a CourseOffering.

The Offering capability owns availability and delivery instances.

## 5. Enforcement

- Domain: lifecycle invariants and immutable version behavior.
- Application: multi-aggregate publication workflow and authorization.
- Database: uniqueness, referential integrity, and concurrency protection.
- Outbox: reliable publication events.
- Tests: lifecycle, concurrency, immutability, and historical Offering references.
