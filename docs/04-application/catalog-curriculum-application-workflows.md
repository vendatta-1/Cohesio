# Catalog & Curriculum — Application Workflows and Use Cases

**Document ID:** COH-APP-CATALOG-WORKFLOWS  
**Version:** 0.1  
**Status:** Architecture Baseline  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio

---

## 1. Purpose

This document defines the Application layer responsibilities, use cases, workflows, and interaction boundaries for Catalog & Curriculum.

It translates the Catalog & Curriculum SRS, Domain Model, and Lifecycle Model into application-level operations.

It establishes:

- Command and query responsibilities.
- Use-case organization.
- Course management workflows.
- CourseVersion management workflows.
- Publication and validation workflows.
- Course discovery and retrieval.
- Classification management.
- Repository and Unit of Work responsibilities.
- Cross-module interaction boundaries.
- Authorization and validation requirements.
- Error handling and testing requirements.

The Application layer coordinates domain behavior. It does not own business rules that belong inside domain aggregates or infrastructure implementation details.

---

## 2. Application Architecture

### 2.1 Vertical Slice Organization

Catalog Application follows Vertical Slice Architecture.

Each use case owns its request, handler, validation requirements, and response contract.

Proposed structure:

```text
Catalog.Application/
│
├── Courses/
│   ├── CreateCourse/
│   ├── UpdateCourse/
│   ├── ArchiveCourse/
│   ├── RestoreCourse/
│   ├── GetCourse/
│   └── GetCourseSummary/
│
├── CourseVersions/
│   ├── CreateDraft/
│   ├── UpdateDraft/
│   ├── ValidateDraft/
│   ├── AbandonDraft/
│   ├── PublishVersion/
│   ├── RetireVersion/
│   ├── GetVersion/
│   └── GetVersionHistory/
│
├── Discovery/
│   ├── SearchCourses/
│   ├── BrowseCourses/
│   └── GetCourseDetails/
│
├── Classifications/
│   ├── Categories/
│   │   ├── CreateCategory/
│   │   ├── UpdateCategory/
│   │   ├── ArchiveCategory/
│   │   ├── RestoreCategory/
│   │   └── GetCategories/
│   │
│   └── Subjects/
│       ├── CreateSubject/
│       ├── UpdateSubject/
│       ├── ArchiveSubject/
│       ├── RestoreSubject/
│       └── GetSubjects/
│
└── Abstractions/
    ├── Persistence/
    ├── Discovery/
    └── Authorization/
```

The structure is a logical organization, not a requirement to create unnecessary abstractions or interfaces for every folder.

### 2.2 Use-Case Contracts

Every Application use case returns the shared Result contract.

Operations without returned data use:

```csharp
Task<Result> Handle(...);
```

Operations returning data use:

```csharp
Task<Result<T>> Handle(...);
```

This applies to both commands and queries.

Application handlers must not return raw entities, nullable values as failure signals, or unwrapped DTOs.

### 2.3 Command and Query Separation

Catalog follows CQRS.

Commands modify domain state through aggregate behavior.

Queries retrieve data through read-only projections.

The two paths have different responsibilities and persistence access patterns.

---

## 3. Command Responsibilities

Commands represent requests to change Catalog state.

They must:

1. Validate request structure and input constraints.
2. Establish the current Academy context.
3. Verify the required authorization.
4. Load the required aggregate roots.
5. Invoke domain behavior.
6. Coordinate multi-aggregate operations.
7. Persist changes through the Unit of Work.
8. Collect domain events and create applicable integration messages.
9. Return a Result contract.

Commands must not bypass aggregate invariants by directly modifying persisted domain state.

### 3.1 Command Persistence

Commands use repositories to load and persist aggregates.

Repositories expose aggregate-oriented operations rather than generic database manipulation.

The Application layer must not depend on EF Core DbContext or Dapper directly for command-side domain changes.

### 3.2 Command Transactions

Operations affecting multiple aggregate roots must use the intended transactional Unit of Work.

Publication is the primary example because it coordinates:

- Course.
- New CourseVersion.
- Previous published CourseVersion, when one exists.
- Outbox messages.

The operation must preserve the lifecycle invariants defined in the Catalog lifecycle model.

---

## 4. Query Responsibilities

Queries retrieve Catalog information without modifying domain state.

They must:

- Use read-only projections.
- Return DTOs or dedicated read models.
- Respect Academy isolation.
- Apply authorization and visibility rules.
- Support pagination and filtering where appropriate.
- Avoid loading aggregate graphs unnecessarily.
- Avoid triggering domain events.
- Avoid modifying persisted state.

### 4.1 Query Persistence

Queries may use:

- EF Core no-tracking queries.
- Dapper.
- Dedicated read-side query abstractions.

The choice depends on query complexity, projection requirements, and performance.

Queries must not use repositories merely because repositories are used by commands.

### 4.2 Query Consistency

Initial Catalog queries may use the primary Academy database.

If read replicas or independently maintained read models are introduced later, their consistency guarantees must be explicitly documented.

### 4.3 Query Result Contracts

All queries return Result contracts.

Examples:

```csharp
Task<Result<CourseDetailsDto>> Handle(...);

Task<Result<PagedResult<CourseSummaryDto>>> Handle(...);
```

An empty search result is a successful query with an empty collection, not a NotFound failure.

A request for a specific nonexistent Course returns an appropriate NotFound error.

---

## 5. Academy Context and Isolation

Catalog data belongs to an Academy.

Every command and query must operate within an established Academy context.

### 5.1 Academy Context

The Academy context must be established by trusted server-side execution context.

A client-provided Academy identifier is not sufficient to establish authorization or data ownership.

### 5.2 Isolation Rules

- A Course belongs to exactly one Academy.
- A CourseVersion belongs to exactly one Course.
- Category and Subject references must belong to the same Academy where Academy-local classifications are used.
- Queries must never expose another Academy's Catalog records.
- Cross-Academy discovery is not part of the initial Catalog application scope.
- Administrative access must follow explicit authorization policies.

### 5.3 Ownership Validation

Commands must verify that referenced entities belong to the expected Academy and owning aggregate.

A mismatched Academy or ownership reference must not be accepted merely because the referenced identifier exists.

---

## 6. Course Management Use Cases

### 6.1 CreateCourse

**Purpose:** Establish a new Course and its initial Draft CourseVersion.

**Input:**

- Academy context.
- Course code.
- Stable course metadata.
- Initial version metadata.
- Initial language and educational configuration.
- Classification references where applicable.

**Workflow:**

1. Validate request structure.
2. Resolve Academy context.
3. Authorize course creation.
4. Verify CourseCode uniqueness within the applicable Academy scope.
5. Validate classification ownership and availability.
6. Create the Course aggregate.
7. Create its initial CourseVersion as Draft version 1.
8. Associate the Draft with the Course.
9. Persist both aggregates in one Unit of Work.
10. Record applicable domain events.
11. Return the created Course identifier and initial version information.

**Output:**

`Result<CreateCourseResponse>`

**Rules:**

- The initial version number is 1.
- The Course begins Active.
- The initial CourseVersion begins Draft.
- The Course has no current Published version.
- Duplicate CourseCodes are rejected according to the Academy's uniqueness policy.

### 6.2 UpdateCourse

**Purpose:** Update stable Course metadata.

**Workflow:**

1. Load the Course aggregate.
2. Verify Academy ownership.
3. Verify authorization.
4. Validate requested changes.
5. Invoke Course behavior.
6. Persist changes.
7. Return Result.

This operation must not modify published curriculum content.

Version-specific metadata must be changed through UpdateDraft.

### 6.3 ArchiveCourse

**Purpose:** Withdraw a Course from normal catalog operations.

**Workflow:**

1. Load Course.
2. Verify Academy ownership.
3. Verify authorization.
4. Check applicable archival rules.
5. Invoke Course archival behavior.
6. Persist changes.
7. Record domain event and audit information.

Archiving does not cancel existing CourseOfferings.

### 6.4 RestoreCourse

**Purpose:** Restore an archived Course.

**Workflow:**

1. Load Course.
2. Verify Academy ownership.
3. Verify authorization.
4. Validate restoration eligibility.
5. Invoke restoration behavior.
6. Persist changes.

Restoration does not automatically publish a version or reactivate existing offerings.

---

## 7. CourseVersion Use Cases

### 7.1 CreateDraft

**Purpose:** Create a new Draft CourseVersion.

**Workflow:**

1. Load Course aggregate.
2. Verify Academy ownership.
3. Verify Course is Active.
4. Verify authorization.
5. Verify no active Draft exists.
6. Allocate the next sequential version number.
7. Create a Draft CourseVersion.
8. Persist Course and CourseVersion changes.
9. Return the new version identifier and version number.

**Output:**

`Result<CreateDraftResponse>`

The version number must never be reused, including after abandonment.

Concurrent draft creation must be protected by application and persistence-level consistency safeguards.

### 7.2 UpdateDraft

**Purpose:** Modify a Draft CourseVersion.

**Supported changes:**

- Version-specific metadata.
- Learning outcomes.
- Curriculum sections.
- Lessons.
- Content blocks.
- Ordering and educational structure.
- Permitted content references.

**Workflow:**

1. Load the target CourseVersion aggregate.
2. Verify ownership and Academy context.
3. Verify authorization.
4. Verify the version is Draft.
5. Validate structural input.
6. Invoke aggregate behavior.
7. Persist changes.
8. Return Result.

The application must not allow editing Published, Retired, or Abandoned versions.

### 7.3 ValidateDraft

**Purpose:** Evaluate whether a Draft satisfies publication requirements.

**Contract:**

`Result<DraftValidationResponse>`

The response contains:

- Whether publication requirements are satisfied.
- Validation errors.
- Validation warnings where applicable.
- Relevant validation details.

**Workflow:**

1. Retrieve the Draft and the data required for validation.
2. Verify Academy ownership.
3. Verify authorization to inspect the Draft.
4. Evaluate publication requirements.
5. Return the validation report.

Validation is a read-only operation.

It must not publish the version or modify its state.

The response may include structured error codes, paths, and descriptions so clients can identify the affected curriculum element.

A successful validation request may return `IsPublishable = false`.

That is a successful execution of the validation operation, not an infrastructure failure.

### 7.4 AbandonDraft

**Purpose:** Permanently abandon an unpublished Draft.

**Workflow:**

1. Load Course and Draft CourseVersion.
2. Verify ownership and authorization.
3. Verify the version is Draft.
4. Invoke abandonment behavior.
5. Persist the state transition.
6. Preserve the version history.

Abandoned versions cannot be edited or published.

### 7.5 PublishVersion

**Purpose:** Publish a validated Draft and replace the previous current Published version when applicable.

**Workflow:**

1. Load Course.
2. Load the target Draft CourseVersion.
3. Load the previous current Published version if one exists.
4. Verify Academy ownership.
5. Verify authorization.
6. Verify Course is Active.
7. Verify the target version is Draft.
8. Revalidate all publication requirements.
9. Verify concurrency and lifecycle invariants.
10. Retire the previous Published version when present.
11. Publish the new CourseVersion.
12. Update the Course's current Published version reference.
13. Persist all aggregate changes in one transaction.
14. Persist applicable Outbox messages in the same transaction.
15. Return publication information.

**Output:**

`Result<PublishVersionResponse>`

The operation must not rely on a previous ValidateDraft result as proof of current publication readiness.

Publication always revalidates server-side.

The previous Published version remains immutable and historically available after retirement.

### 7.6 RetireVersion

**Purpose:** Retire the current Published version without necessarily archiving its Course.

**Workflow:**

1. Load Course and current Published version.
2. Verify ownership and authorization.
3. Verify the version is Published and is the current version.
4. Invoke retirement behavior.
5. Clear the Course's current Published version reference.
6. Persist the operation transactionally.
7. Record relevant events and audit information.

Existing offerings retain their references.

Retirement does not automatically archive the Course.

### 7.7 GetVersion

**Purpose:** Retrieve a specific version's details.

Returns a read-only version projection.

The query must respect Academy isolation and applicable permissions.

### 7.8 GetVersionHistory

**Purpose:** Retrieve the historical versions of a Course.

The response includes relevant version information:

- Version identifier.
- Version number.
- Lifecycle status.
- Creation timestamp.
- Publication timestamp where applicable.
- Retirement or abandonment information where applicable.

The query does not load unnecessary curriculum content.

---

## 8. Course Discovery Use Cases

### 8.1 SearchCourses

**Purpose:** Search permitted Courses within the current Academy.

Possible filters:

- Search text.
- Course code.
- Category.
- Subject.
- Language.
- Difficulty.
- Lifecycle status where authorized.
- Visibility where applicable.

The query supports pagination and sorting.

Search results must not reveal Courses that the current actor is not authorized to discover.

### 8.2 BrowseCourses

**Purpose:** Browse Courses using available classifications.

Possible dimensions:

- Categories.
- Subjects.
- Difficulty.
- Language.
- Publication status.
- Other supported catalog facets.

The query returns read models rather than aggregate instances.

### 8.3 GetCourseDetails

**Purpose:** Retrieve detailed Course information and its relevant version information.

The response may contain:

- Stable Course metadata.
- Current Published version summary.
- Classification information.
- Visibility information.
- Relevant curriculum projection when the actor is authorized.

Draft content must not be exposed to unauthorized actors.

A retired version may be retrieved for authorized historical or administrative purposes.

---

## 9. Classification Management

Categories and Subjects are Academy-local classification concepts.

Catalog owns their lifecycle and relationships with Courses.

### 9.1 Category Operations

Initial operations:

- CreateCategory.
- UpdateCategory.
- ArchiveCategory.
- RestoreCategory.
- GetCategories.

Categories may support hierarchical organization if enabled by the approved domain model.

Hierarchy operations must preserve ownership and prevent invalid cycles.

### 9.2 Subject Operations

Initial operations:

- CreateSubject.
- UpdateSubject.
- ArchiveSubject.
- RestoreSubject.
- GetSubjects.

Subjects classify Courses and must not become authorization mechanisms.

### 9.3 Classification Assignment

Course classification changes must be performed through Catalog-owned application operations.

The application must verify:

- Classification existence.
- Academy ownership.
- Active status where required.
- Valid relationship rules.

Archiving a Category or Subject must not silently delete historical Course classification references.

The exact handling of existing references must follow the classification domain rules.

---

## 10. Application Abstractions

The Application layer defines only abstractions required to coordinate its use cases.

Potential abstractions include:

### 10.1 Repositories

- `ICourseRepository`
- `ICourseVersionRepository`
- `ICourseCategoryRepository`
- `ISubjectRepository`

Repositories must remain aggregate-oriented.

They must not become unrestricted generic database access abstractions.

### 10.2 Unit of Work

A Unit of Work abstraction coordinates persistence for commands.

Its responsibilities include:

- Persisting tracked aggregate changes.
- Coordinating the intended transaction.
- Integrating domain-event dispatch.
- Persisting Outbox messages.
- Reporting persistence failures through the appropriate execution mechanism.

The implementation belongs to Infrastructure.

### 10.3 Read-Side Abstractions

Queries may use dedicated read-side abstractions.

Examples:

- `ICourseReadService`
- `ICourseVersionReadService`
- `ICatalogDiscoveryService`

These are optional abstractions.

A separate interface should be introduced only when it provides a meaningful boundary, test seam, or implementation flexibility.

Dapper and EF Core implementations belong to Infrastructure.

---

## 11. Authorization

Application use cases must enforce authorization through the shared authorization infrastructure and Academy IAM policies.

Proposed permission identifiers:

| Use case | Permission |
|---|---|
| CreateCourse | Catalog.Courses.Create |
| UpdateCourse | Catalog.Courses.Update |
| ArchiveCourse | Catalog.Courses.Archive |
| RestoreCourse | Catalog.Courses.Restore |
| CreateDraft | Catalog.CourseVersions.Create |
| UpdateDraft | Catalog.CourseVersions.Update |
| ValidateDraft | Catalog.CourseVersions.Read |
| AbandonDraft | Catalog.CourseVersions.Abandon |
| PublishVersion | Catalog.CourseVersions.Publish |
| RetireVersion | Catalog.CourseVersions.Retire |
| GetCourse | Catalog.Courses.Read |
| GetVersion | Catalog.CourseVersions.Read |
| GetVersionHistory | Catalog.CourseVersions.Read |
| SearchCourses | Catalog.Courses.Discover |
| BrowseCourses | Catalog.Courses.Discover |
| GetCourseDetails | Catalog.Courses.Read |

These identifiers are proposed contracts.

Final permission registration, delegation, and scope restrictions are owned by Academy IAM.

Visibility settings do not independently grant access.

---

## 12. Validation

Validation occurs at multiple levels.

### 12.1 Request Validation

Application validators check:

- Required fields.
- String lengths.
- Valid identifiers.
- Supported enum values.
- Pagination boundaries.
- Request structure.
- Basic input formats.

### 12.2 Domain Validation

Aggregates enforce:

- Valid state transitions.
- Aggregate invariants.
- Ownership consistency within the aggregate.
- Curriculum structure rules.
- Version lifecycle constraints.

### 12.3 Publication Validation

Publication validation checks the complete set of publication requirements.

It is reusable by ValidateDraft and PublishVersion.

PublishVersion must always execute authoritative validation again.

### 12.4 Persistence Constraints

Infrastructure enforces applicable database constraints, uniqueness, foreign keys, and concurrency controls.

Persistence constraints complement domain validation; they do not replace it.

---

## 13. Error Handling

Every use case returns Result or Result<T>.

Expected failures use stable module-owned error codes.

Examples:

```text
Catalog.CourseNotFound
Catalog.CourseCodeAlreadyExists
Catalog.CourseArchived
Catalog.CourseVersionNotFound
Catalog.ActiveDraftAlreadyExists
Catalog.CourseVersionNotDraft
Catalog.CourseVersionNotPublishable
Catalog.CourseVersionConcurrencyConflict
Catalog.CategoryNotFound
Catalog.SubjectNotFound
Catalog.ClassificationBelongsToAnotherAcademy
Catalog.CourseAccessDenied
```

Unexpected infrastructure failures remain exceptions.

The shared Presentation layer maps application errors to consistent HTTP responses.

Queries returning no matching collection entries return successful empty results.

Queries for a specific missing resource return an appropriate NotFound Result.

---

## 14. Cross-Module Boundaries

Catalog owns:

- Course.
- CourseVersion.
- CourseCategory.
- Subject.
- Curriculum structure.
- Publication lifecycle.

Catalog does not own:

- CourseOffering.
- Enrollment.
- Instructor assignment.
- Scheduling.
- Attendance.
- Learning progress.
- Assessment delivery.
- Student submissions.
- Grades.

### 14.1 Offerings Integration

Offerings consumes the published CourseVersion reference and permitted curriculum information.

New CourseOfferings must reference an eligible Published version.

Catalog does not create or modify Offerings.

### 14.2 People Integration

Catalog does not manage Person, StudentProfile, or InstructorProfile.

Instructor assignment is owned by the appropriate teaching or Offering workflow.

### 14.3 Files Integration

Catalog may reference files through stable file references and explicit file contracts.

Catalog does not own binary storage or file-processing infrastructure.

File availability and access must be checked through the Files module's authorized mechanisms.

### 14.4 Learning Integration

Learning consumes published curriculum information as required for delivery.

Historical learning records remain associated with the exact version originally delivered.

### 14.5 Integration Events

Catalog may publish integration events for meaningful externally relevant transitions.

Examples:

- CoursePublishedIntegrationEvent.
- CourseArchivedIntegrationEvent.
- CourseRestoredIntegrationEvent.

Integration events are persisted through the Outbox.

Other modules must not depend on Catalog's internal domain-event types.

---

## 15. Idempotency and Concurrency

Operations with meaningful duplicate-execution risk must define idempotency behavior.

Examples:

- Course creation requests.
- Draft creation requests.
- Publication requests.
- Administrative lifecycle operations.

The implementation must distinguish an intentional repeated request from a new business operation.

Concurrency safeguards are required for:

- CourseCode uniqueness.
- Single active Draft.
- Sequential version allocation.
- Current Published version changes.
- Concurrent publication.

Concurrency conflicts must return an appropriate Result where they represent an expected operational conflict.

---

## 16. Testing Requirements

### 16.1 Command Tests

Verify:

- Correct aggregate loading.
- Authorization enforcement.
- Academy ownership checks.
- Domain behavior invocation.
- Correct persistence coordination.
- Expected Result contracts.
- No direct bypass of aggregate invariants.

### 16.2 Query Tests

Verify:

- Read-only behavior.
- Correct projection results.
- Academy isolation.
- Filtering and pagination.
- Visibility and authorization.
- Empty result behavior.
- No unintended aggregate mutations.

### 16.3 Workflow Tests

Verify:

- Course creation with initial Draft.
- Draft creation and editing.
- Draft validation.
- Draft abandonment.
- Initial publication.
- Replacement publication.
- Automatic previous-version retirement.
- Explicit retirement.
- Course archival and restoration.

### 16.4 Transaction Tests

Verify:

- Multi-aggregate persistence.
- Atomic publication.
- Rollback after handler or persistence failures.
- Outbox atomicity.
- Domain-event dispatch behavior.
- Concurrency conflict handling.

### 16.5 Integration Tests

Verify interactions with:

- Academy IAM.
- Files.
- Offerings.
- Learning.
- Shared BuildingBlocks.

Tests must confirm that Catalog does not assume ownership of another module's data.

---

## 17. Architectural Constraints

1. Every Application use case returns Result or Result<T>.
2. Commands modify state through aggregate behavior.
3. Queries use read-only projections.
4. Queries must not load aggregate graphs unnecessarily.
5. Application handlers must not depend directly on EF Core or Dapper.
6. Course and CourseVersion lifecycle rules remain owned by their aggregates.
7. Publication is a coordinated transactional operation.
8. Academy isolation is enforced server-side.
9. Visibility does not replace authorization.
10. Catalog does not own CourseOfferings or learning records.
11. Cross-module communication uses explicit contracts.
12. Integration events are persisted through the Outbox.
13. Expected operational failures use Results.
14. Unexpected technical failures remain exceptions.
15. Query operations must not produce domain-state mutations.

---

## 18. Outcome

The Catalog Application layer provides a consistent CQRS and Vertical Slice implementation boundary.

Commands coordinate domain behavior and transactional persistence.

Queries provide efficient read-only projections.

Course and CourseVersion lifecycle operations preserve curriculum history and protect existing delivery.

The module remains independent of Offering, People, Learning, and Files internals while exposing explicit contracts for their integration.
