# Catalog & Curriculum — Testing Strategy

**Document ID:** COH-TEST-CATALOG  
**Version:** 0.1  
**Status:** Initial Testing Strategy  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio

---

## 1. Purpose

This document defines the testing strategy for the Catalog & Curriculum module.

It establishes the testing scope, test levels, critical scenarios, test data requirements, execution expectations, and acceptance criteria.

The strategy covers the complete module rather than limiting testing to its HTTP API.

It includes:

- Domain behavior.
- Application use cases.
- Persistence and database constraints.
- Transaction consistency.
- Concurrency.
- Cross-module integration.
- Authorization and Academy isolation.
- HTTP API behavior.
- End-to-end workflows.
- Outbox and Inbox reliability.

The objective is to verify business correctness, data integrity, security, and operational reliability.

---

## 2. Testing Principles

### 2.1 Test Observable Behavior

Tests should verify externally observable behavior and business guarantees rather than implementation details.

### 2.2 Protect Domain Invariants

Critical domain rules must be tested independently of persistence and HTTP infrastructure.

### 2.3 Test Against Real Infrastructure Where Required

Database-specific behavior must be tested against PostgreSQL.

EF Core InMemory must not be treated as a substitute for PostgreSQL integration tests.

### 2.4 Test Failure Paths

Tests must cover expected failures, rejected operations, transaction rollback, authorization failures, and infrastructure errors.

### 2.5 Preserve Module Boundaries

Tests must verify that Catalog does not assume ownership of CourseOffering, Branch availability, file binaries, or Learning records.

### 2.6 Prefer Deterministic Tests

Tests must avoid dependence on uncontrolled external services, real email delivery, production data, or unpredictable timing.

### 2.7 Test Security Explicitly

A successful operation in one Academy must not imply authorization in another Academy.

---

## 3. Test Levels

The module uses the following test levels:

| Test Level | Primary Responsibility |
|---|---|
| Domain Unit Tests | Business rules and aggregate invariants |
| Application Tests | Use-case orchestration and authorization |
| Persistence Integration Tests | EF Core, PostgreSQL, constraints, transactions |
| Module Integration Tests | Cross-module contracts and event handling |
| API Tests | HTTP contracts, validation, authentication, authorization |
| End-to-End Tests | Complete user-facing workflows |
| Reliability Tests | Concurrency, Outbox delivery, recovery |

Each level has a distinct purpose. Higher-level tests must not replace lower-level tests.

---

## 4. Domain Unit Tests

Domain tests must execute without a database, HTTP host, or external infrastructure.

### 4.1 Course Creation

Verify:

- A Course can be created with valid required information.
- Invalid Course metadata is rejected.
- CourseCode validation follows the domain rules.
- Course visibility defaults and transitions follow the agreed model.
- Course starts in the correct lifecycle state.
- Initial version allocation follows the lifecycle rules.

### 4.2 Course Lifecycle

Verify:

- Active Course can be archived.
- Archived Course cannot perform prohibited authoring operations.
- Archived Course can be restored.
- Restoration does not automatically publish a version.
- Archiving does not retire a Published version.
- Invalid lifecycle transitions are rejected.

### 4.3 CourseVersion Creation

Verify:

- Initial CourseVersion is Draft.
- Version numbers are sequential.
- An active Draft cannot be duplicated.
- Abandoned version numbers are never reused.
- A new Draft cannot be created for an Archived Course.
- Version ownership cannot change after creation.

### 4.4 Draft Editing

Verify:

- Draft metadata can be modified.
- Learning outcomes can be added, updated, and removed while Draft.
- Sections can be added, reordered, and removed while Draft.
- Lessons can be added, updated, reordered, and removed while Draft.
- ContentBlocks can be managed while Draft.
- Invalid curriculum structures are rejected.
- Drafts may remain incomplete until publication validation.

### 4.5 Publication Validation

Verify that publication validation detects:

- Missing required metadata.
- Missing required learning outcomes.
- Invalid section structures.
- Invalid lesson structures.
- Invalid content blocks.
- Invalid ordering.
- Invalid language or difficulty values.
- Invalid or unsupported references.
- Any other mandatory publication requirements.

Validation must not publish or mutate the Draft.

### 4.6 Publication

Verify:

- A valid Draft can be published.
- An invalid Draft cannot be published.
- Only a Draft can be published.
- Publishing an Archived Course is rejected.
- Publishing a new version retires the previous Published version.
- The Course current Published reference changes correctly.
- Published content becomes immutable.
- Publication produces the appropriate domain events.

### 4.7 Retirement and Abandonment

Verify:

- A Published version can be retired according to lifecycle rules.
- Retiring the current Published version clears the Course current reference.
- Retirement does not archive the Course.
- Retired versions cannot be edited or republished.
- Draft abandonment preserves its version number.
- Abandoned versions cannot be edited or published.

### 4.8 Classification Rules

Verify:

- Categories and Subjects enforce their required properties.
- Duplicate classification identifiers or codes are rejected where applicable.
- Invalid classification relationships are rejected.
- Archival follows classification lifecycle rules.
- Historical classification references remain valid according to the retention policy.

### 4.9 ContentBlock Rules

Verify each supported content type:

- RichText.
- ExternalLink.
- FileReference.
- ImageReference.
- VideoReference.
- EmbeddedMediaReference.

Verify that:

- Required payload fields are present.
- Payload structure matches the content type.
- Invalid external references are rejected.
- File references use valid identifiers.
- Binary content is not stored inside Catalog content payloads.
- Unsupported content types are rejected.

---

## 5. Application Tests

Application tests verify use-case behavior and coordination between domain and infrastructure abstractions.

Infrastructure dependencies should be replaced with controlled test doubles where real infrastructure is not the subject of the test.

### 5.1 Course Use Cases

Test:

- CreateCourse.
- UpdateCourse.
- ArchiveCourse.
- RestoreCourse.
- GetCourseDetails.
- SearchCourses.
- BrowseCourses.

Verify:

- Correct aggregate loading.
- Correct repository calls.
- Correct Academy context.
- Correct authorization checks.
- Correct Result or Result<T> responses.
- No unintended state changes after failed operations.

### 5.2 CourseVersion Use Cases

Test:

- CreateCourseDraft.
- UpdateCourseDraft.
- ValidateCourseDraft.
- AbandonCourseDraft.
- PublishCourseVersion.
- RetireCourseVersion.
- GetCourseVersionDetails.
- GetCourseVersionHistory.

Verify:

- Ownership validation.
- Lifecycle enforcement.
- Publication revalidation.
- Transaction coordination.
- Correct domain-event collection.
- Correct Outbox integration.
- Expected conflict handling.

### 5.3 Classification Use Cases

Test:

- CreateCategory.
- UpdateCategory.
- ArchiveCategory.
- RestoreCategory.
- CreateSubject.
- UpdateSubject.
- ArchiveSubject.
- RestoreSubject.
- AssignCourseCategory.
- RemoveCourseCategory.
- AssignCourseSubject.
- RemoveCourseSubject.

Verify authorization, validation, persistence coordination, and expected Result contracts.

### 5.4 Result Contract

Verify that every Application use case returns the agreed Result or Result<T> contract.

Verify:

- Successful operations return the expected data.
- Expected business failures return stable error codes.
- Validation errors are represented consistently.
- Conflict errors are distinguishable from validation errors.
- Unexpected infrastructure failures are not silently converted into successful results.
- Failure results do not expose sensitive internal exception details.

### 5.5 Query Behavior

Verify:

- Queries do not mutate aggregates.
- Pagination metadata is correct.
- Filters are applied correctly.
- Sorting is deterministic.
- Academy boundaries are respected.
- Queries do not expose unpublished curriculum to unauthorized callers.
- Query projections contain only intended fields.

---

## 6. Persistence Integration Tests

Persistence integration tests must use PostgreSQL-compatible behavior.

Testcontainers for .NET is the preferred approach for disposable PostgreSQL test databases when supported by the development and CI environments.

### 6.1 EF Core Mapping

Verify:

- Strongly typed ID conversions.
- Value object conversions.
- Aggregate relationships.
- Required and optional fields.
- JSONB payload mapping.
- Audit field mapping.
- Delete behavior.
- Owned child persistence.
- Composite relationships.

### 6.2 Database Constraints

Verify:

- CourseCode uniqueness.
- CourseVersion number uniqueness.
- At most one Draft per Course.
- At most one Published version per Course.
- Current Published version belongs to the same Course.
- Curriculum foreign-key integrity.
- Classification relationship integrity.
- Required ownership fields.

Tests must attempt invalid database operations and verify that PostgreSQL rejects them.

### 6.3 Repository Behavior

Verify:

- Aggregate loading returns the expected children.
- Aggregate persistence saves child changes.
- Queries use the expected filters.
- No unintended cross-Academy data is returned.
- Historical versions remain available.
- Published content cannot be modified through normal persistence workflows.

### 6.4 Migration Tests

Verify:

- A clean database can be created using migrations.
- Existing schema can be upgraded.
- Constraints and indexes exist after migration.
- Migration behavior preserves existing data.
- Academy database provisioning can apply the Catalog schema.

### 6.5 Transaction Tests

Verify:

- Course creation and initial Draft creation are atomic.
- Draft creation and sequence allocation are atomic.
- Publication is atomic.
- Retirement is atomic.
- Outbox records commit with domain changes.
- Failure at any required stage rolls back all related changes.

---

## 7. Concurrency Tests

Concurrency tests must run against PostgreSQL.

### 7.1 Concurrent Draft Creation

Simulate two or more requests attempting to create a Draft for the same Course.

Verify:

- No more than one Draft is committed.
- Version numbers are not duplicated.
- Losing requests receive an appropriate conflict Result.
- No partial aggregate data remains.

### 7.2 Concurrent Version Allocation

Simulate simultaneous Draft creation requests.

Verify:

- Version numbers remain unique.
- Sequence allocation remains monotonic.
- Abandoned version numbers are not reused.
- Database uniqueness constraints protect against races.

### 7.3 Concurrent Publication

Simulate concurrent publication attempts.

Verify:

- At most one Published version exists per Course.
- The Course current Published reference is consistent.
- The previous Published version is not incorrectly retired twice.
- Failed publication transactions leave the prior state intact.
- Conflicting operations return appropriate errors.

### 7.4 Draft Editing and Publication

Simulate an edit request racing with publication.

Verify:

- A published version cannot contain partially applied edits.
- Concurrency conflicts are detected.
- Publication uses a consistent Draft state.
- The resulting state respects the immutable Published version rule.

### 7.5 Course Archival and Publication

Simulate publication racing with Course archival.

Verify:

- The final committed state respects the Course lifecycle rules.
- No publication succeeds against an invalid lifecycle state.
- Transaction ordering and concurrency checks prevent inconsistent state.

---

## 8. Module Integration Tests

Module integration tests verify Catalog contracts with other Cohesio modules.

### 8.1 Academy IAM

Verify:

- Catalog accepts only valid Academy identity context.
- Permission checks use the correct Academy scope.
- Invalid or missing authorization context fails closed.
- Platform or Tenant permissions do not automatically grant Catalog permissions.

### 8.2 People

Verify:

- Author and actor references are handled through approved identity contracts.
- Catalog does not own Person or InstructorProfile data.
- Catalog does not assume that an author identifier grants permission to edit or publish.

### 8.3 Offerings

Verify:

- Offerings can reference a valid Published CourseVersion.
- Existing Offerings preserve their exact CourseVersion reference.
- Publishing a new version does not silently update existing Offerings.
- Archiving a Course prevents prohibited new Offering creation.
- Retiring a version does not silently delete existing Offerings.
- Branch-Course availability is owned by Offerings, not Catalog.
- Branch Managers cannot bypass the Academy-controlled availability workflow.

### 8.4 Files

Verify:

- Catalog stores file identifiers and permitted metadata only.
- Catalog does not persist file binaries.
- Invalid file references are rejected according to integration contracts.
- File access is independently authorized by Files.
- File deletion or unavailability follows the agreed cross-module behavior.

### 8.5 Learning

Verify:

- Learning can obtain the published curriculum through approved contracts.
- Learning records preserve the exact CourseVersion used.
- New publication does not mutate historical learning records.
- Retired versions remain resolvable for historical records where permitted.

### 8.6 Integration Event Contracts

Verify:

- Event names and schemas match published contracts.
- Event schema versions are supported.
- Academy context is included.
- Aggregate identifiers are correct.
- Consumers handle duplicate delivery.
- Unknown or unsupported event versions fail safely.

---

## 9. Authorization and Security Tests

### 9.1 Permission Enforcement

Verify the Catalog permission model.

Test:

- Course creation permission.
- Course update permission.
- Course archival permission.
- Course restoration permission.
- Draft creation permission.
- Draft editing permission.
- Publication permission.
- Version retirement permission.
- Category management permission.
- Subject management permission.
- Discovery permission.

### 9.2 Separation of Authoring and Publishing

Verify:

- Authoring permission does not imply publishing permission.
- Publishing permission does not bypass publication validation.
- A user without publishing permission cannot publish a valid Draft.
- A user with publishing permission cannot publish an invalid Draft.
- Role templates do not grant permissions beyond their explicit assignments.

### 9.3 Academy Isolation

Verify:

- Academy A cannot read Academy B Courses.
- Academy A cannot modify Academy B Courses.
- Academy A cannot publish Academy B CourseVersions.
- Cross-Academy identifiers cannot bypass ownership checks.
- Academy context is established server-side.
- Client-supplied Academy identifiers are not trusted as authorization proof.

### 9.4 Resource Ownership

Verify:

- A CourseVersion cannot be modified through another Course.
- A classification cannot be assigned across Academy boundaries.
- A file reference cannot be used to bypass Files authorization.
- Resource-level authorization is enforced wherever applicable.

### 9.5 API Security

Verify:

- Missing authentication is rejected.
- Invalid credentials are rejected.
- Expired credentials are rejected.
- Missing permissions produce the expected response.
- Unauthorized resource access does not disclose protected data.
- Validation errors do not expose internal implementation details.

---

## 10. API Tests

API tests verify the HTTP behavior of Catalog Presentation endpoints.

Use an integration test host with controlled authentication and a real PostgreSQL test database where persistence behavior matters.

### 10.1 HTTP Contracts

Verify:

- Route structure.
- HTTP methods.
- Request contracts.
- Response contracts.
- Status code mapping.
- Error response structure.
- Pagination metadata.
- OpenAPI contract consistency.

### 10.2 Validation

Verify:

- Missing required fields.
- Invalid field formats.
- Maximum and minimum lengths.
- Invalid identifiers.
- Invalid enum values.
- Invalid nested curriculum structures.
- Unsupported content types.

### 10.3 Lifecycle Endpoints

Verify:

- Draft creation.
- Draft update.
- Draft validation.
- Publication.
- Retirement.
- Course archival.
- Course restoration.

Verify that HTTP responses reflect the actual persisted state.

### 10.4 Discovery Endpoints

Verify:

- Search filters.
- Pagination.
- Sorting.
- Visibility behavior.
- Academy scope.
- Published versus unpublished visibility.
- Archived Course handling.

### 10.5 Error Mapping

Verify centralized mapping from Application errors to HTTP responses.

Expected categories include:

- Validation.
- Unauthorized.
- Forbidden.
- Not Found.
- Conflict.
- Unexpected Failure.

The Presentation layer owns HTTP mapping.

Application and Domain layers must not depend on HTTP status codes.

---

## 11. End-to-End Tests

End-to-end tests validate important business workflows through the deployed application composition.

### 11.1 Initial Course Creation

1. Authorized Academy user creates a Course.
2. Course is persisted.
3. Initial Draft CourseVersion is created.
4. Initial version number is assigned.
5. Course details can be retrieved.

Expected outcome: Course and initial Draft exist consistently.

### 11.2 Draft Authoring and Publication

1. Authorized author updates Draft metadata.
2. Author adds learning outcomes.
3. Author creates sections and lessons.
4. Author adds valid content blocks.
5. Author validates the Draft.
6. Authorized publisher publishes the version.
7. Published version becomes immutable.
8. Discovery returns the published Course according to visibility and permissions.

Expected outcome: A valid Published CourseVersion is available.

### 11.3 Version Replacement

1. Create a new Draft.
2. Modify curriculum.
3. Validate the new Draft.
4. Publish the new version.
5. Verify previous version is Retired.
6. Verify Course points to the new Published version.
7. Verify existing Offerings still reference the previous exact version.

Expected outcome: New publication does not mutate historical Offering references.

### 11.4 Course Archival and Restoration

1. Archive an Active Course.
2. Verify new Offering creation is prohibited through the appropriate integration contract.
3. Verify existing Offerings and historical records remain.
4. Restore the Course.
5. Verify restoration does not automatically create a Draft or publish a version.

Expected outcome: Course lifecycle and version lifecycle remain independent.

### 11.5 Academy Isolation

1. Create separate Academy contexts.
2. Create a Course in Academy A.
3. Attempt to access it through Academy B.
4. Attempt to modify and publish it through Academy B.

Expected outcome: Cross-Academy operations are denied without data disclosure.

---

## 12. Outbox and Inbox Reliability Tests

### 12.1 Outbox Atomicity

Verify that domain changes and Outbox messages commit together.

If the transaction fails, neither the domain changes nor the corresponding Outbox message may remain committed.

### 12.2 Dispatcher Reliability

Verify:

- Pending messages are selected.
- Successful delivery updates delivery state.
- Failed delivery is retried.
- Retry limits are respected.
- Dead-letter handling works.
- Restarting the dispatcher does not lose pending messages.

### 12.3 Duplicate Delivery

Simulate repeated delivery of the same event.

Verify that consumers process the event idempotently.

### 12.4 Ordering

Where event ordering is required for a particular aggregate, verify that the dispatch and consumption strategy preserves the required ordering guarantees.

Do not assume global ordering across unrelated aggregates.

### 12.5 Recovery

Verify that failed messages can be inspected, retried, and reconciled through approved operational procedures.

---

## 13. Test Data and Environment

### 13.1 Test Data

Use deterministic test data with explicit Academy boundaries.

Test fixtures should support:

- Multiple Academies.
- Multiple Courses per Academy.
- Multiple CourseVersions per Course.
- Draft, Published, Retired, and Abandoned states.
- Multiple categories and subjects.
- Different permission assignments.
- Multiple Offering references to historical versions.

### 13.2 Isolation

Tests must not share mutable state unexpectedly.

Each test should use an isolated database or isolated transaction strategy appropriate to the test.

Tests must clean up reliably.

### 13.3 External Dependencies

External systems should be replaced with controlled test doubles unless the test explicitly targets their integration contract.

Do not send real email or perform production operations during automated tests.

### 13.4 Test Configuration

Test configuration must be separate from production configuration.

Secrets must not be committed to the repository.

---

## 14. Execution Strategy

### 14.1 Fast Feedback

Run Domain Unit Tests and lightweight Application Tests frequently during development.

These tests should provide fast feedback on business rule changes.

### 14.2 Integration Test Suite

Run PostgreSQL, persistence, API, and module integration tests during development and CI.

### 14.3 End-to-End Suite

Run the critical end-to-end workflows in CI before accepting changes to the module.

### 14.4 Concurrency and Reliability Suite

Run concurrency and Outbox/Inbox reliability tests in CI and before releases.

Longer-running stress or load tests may run separately when justified.

### 14.5 CI Quality Gates

A change must not be accepted when:

- Required tests fail.
- Critical invariants are untested.
- Database migrations fail.
- Authorization tests reveal cross-Academy access.
- Publication consistency is broken.
- Outbox atomicity is broken.
- Historical Offering references are altered unexpectedly.

---

## 15. Coverage and Completion Criteria

Coverage percentages are useful indicators, not acceptance criteria by themselves.

The module is considered adequately tested when:

1. Every documented Course lifecycle transition is tested.
2. Every documented CourseVersion lifecycle transition is tested.
3. Critical publication invariants are tested.
4. Draft uniqueness and version uniqueness are tested against PostgreSQL.
5. Multi-aggregate transaction rollback is tested.
6. Concurrency-sensitive workflows are tested.
7. Academy isolation is tested.
8. Permission boundaries are tested.
9. Cross-module contracts are tested.
10. Historical CourseVersion references are protected.
11. Outbox atomicity and duplicate delivery are tested.
12. Critical HTTP contracts and error mappings are tested.
13. Database migrations are verified.
14. The main authoring and publication workflows pass end-to-end tests.

No critical business invariant should depend exclusively on manual testing.

---

## 16. Ownership and Maintenance

Catalog domain tests are maintained with the Catalog module.

Application tests are maintained with the Catalog Application layer.

Persistence tests are maintained with Catalog Infrastructure.

API tests are maintained with Catalog Presentation or the dedicated API test project according to solution conventions.

Cross-module contract tests must be coordinated with the owning modules.

Changes to Catalog requirements, domain models, application workflows, or integration contracts must trigger a review of affected tests.

Testing requirements are part of the module's engineering contract, not a separate optional activity.

---

## 17. Architectural Constraints

1. Domain rules must be tested independently of infrastructure.
2. Application workflows must be tested for success and expected failure.
3. PostgreSQL-specific behavior must be tested against PostgreSQL.
4. EF Core InMemory must not replace relational integration tests.
5. Concurrency-sensitive invariants must be tested under concurrent execution.
6. Academy isolation must be explicitly tested.
7. Cross-module behavior must use approved contracts.
8. API tests must verify HTTP behavior and centralized error mapping.
9. Outbox and Inbox reliability must be tested.
10. Historical CourseVersion references must remain stable.
11. Critical workflows must have end-to-end coverage.
12. Test data and environments must be isolated and deterministic.

---

## 18. Outcome

This strategy provides a complete testing approach for Catalog & Curriculum.

It protects domain correctness, persistence integrity, publication consistency, Academy isolation, integration reliability, and the external API contract.

Testing is performed at the level appropriate to each responsibility, with PostgreSQL-backed integration tests for database guarantees and end-to-end tests for critical user workflows.
