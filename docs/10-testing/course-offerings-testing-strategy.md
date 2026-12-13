# Course Offerings — Testing Strategy

**Status:** Proposed  
**Module:** Course Offerings & Delivery  
**Testing Approach:** Layered Testing + PostgreSQL Testcontainers

---

## 1. Purpose

This document defines the testing strategy for the Course Offerings module.

It establishes:

- Test project responsibilities.
- Domain testing.
- Application workflow testing.
- Authorization testing.
- Persistence and infrastructure testing.
- API and presentation testing.
- Architecture testing.
- End-to-end integration testing.
- Capacity coordination testing.
- Test data, isolation, and execution standards.

The objective is to verify both business correctness and technical consistency while preserving Cohesio's modular architecture.

## 2. Testing Principles

The following principles are mandatory:

1. Test business rules independently from infrastructure.
2. Test Application workflows through their public use-case boundaries.
3. Test PostgreSQL behavior against PostgreSQL.
4. Test authorization independently from authentication.
5. Test module boundaries automatically.
6. Test integration contracts and failure scenarios.
7. Test concurrency explicitly.
8. Verify idempotency for retried operations and messages.
9. Prefer deterministic tests over timing-dependent tests.
10. Test observable behavior rather than private implementation details.

Tests must not become coupled to internal implementation details unless those details are themselves the subject of an infrastructure or architecture test.

---

## 3. Test Project Structure

Recommended projects:

```text
tests/
├── Modules/
│   └── CourseOfferings/
│       ├── CourseOfferings.Domain.Tests/
│       ├── CourseOfferings.Application.Tests/
│       ├── CourseOfferings.Infrastructure.Tests/
│       └── CourseOfferings.Presentation.Tests/
│
├── Architecture/
│   └── Cohesio.Architecture.Tests/
│
└── Integration/
    └── Cohesio.Api.IntegrationTests/
```

### 3.1 Domain Tests

`CourseOfferings.Domain.Tests`

Responsible for:

- Aggregate invariants.
- Lifecycle transitions.
- Domain validation.
- Value object behavior.
- Instructor assignment rules.
- Capacity configuration rules.
- Scheduling rules.
- Domain event generation.

Must not require:

- PostgreSQL.
- EF Core.
- ASP.NET Core.
- HTTP.
- External module services.

### 3.2 Application Tests

`CourseOfferings.Application.Tests`

Responsible for:

- Command and query behavior.
- Use-case orchestration.
- Validation.
- Authorization integration.
- Result contracts.
- External module contract interactions.
- Unit of Work coordination.
- Idempotency behavior.
- Failure handling.

Application tests should use controlled fakes or mocks for external module contracts.

They must not replace all internal application logic with mocks.

### 3.3 Infrastructure Tests

`CourseOfferings.Infrastructure.Tests`

Responsible for:

- EF Core entity mappings.
- PostgreSQL schema configuration.
- Database constraints.
- Indexes.
- Strongly typed ID conversions.
- Audit interceptors.
- Concurrency tokens.
- Transactions.
- Outbox and Inbox persistence.
- Repository implementations.
- Query translation.

These tests must execute against PostgreSQL-compatible infrastructure.

### 3.4 Presentation Tests

`CourseOfferings.Presentation.Tests`

Responsible for:

- Endpoint registration.
- HTTP request validation.
- Request-to-command mapping.
- Response envelope consistency.
- Result-to-HTTP status mapping.
- Authentication and authorization integration at the endpoint boundary.
- Problem Details behavior for unexpected exceptions.

Presentation tests must verify that internal Application Result types are not accidentally exposed as public API contracts.

### 3.5 Architecture Tests

`Cohesio.Architecture.Tests`

Responsible for enforcing:

- Domain independence from infrastructure.
- Application dependency restrictions.
- Module dependency boundaries.
- BuildingBlocks dependency direction.
- Presentation ownership.
- No direct cross-module repository access.
- No unauthorized references between modules.
- No dependency cycles.

### 3.6 API Integration Tests

`Cohesio.Api.IntegrationTests`

Responsible for verifying complete HTTP workflows through the composed API Host.

These tests exercise real application composition, dependency injection, authentication configuration, persistence, and module integration.

External systems may use controlled test implementations when a real external service is not required to verify the workflow.

---

## 4. Domain Testing

### 4.1 BranchCourseAvailability

Verify:

- Initial request creates the expected lifecycle state.
- Approval follows Academy policy.
- Approval is rejected when mandatory approval is missing.
- Suspension is permitted only from valid states.
- Restoration follows the permitted lifecycle.
- Withdrawal transitions to Unavailable.
- Invalid transitions are rejected.
- Repeated operations do not generate duplicate state changes.
- Relevant domain events are generated.

Test both mandatory-approval and automatic-approval policies.

### 4.2 CourseOffering

Verify:

- An Offering references an exact CourseVersion.
- An Offering cannot be created with invalid identity references.
- An Offering cannot use an unpublished CourseVersion.
- An Offering belongs to exactly one Branch.
- Valid lifecycle transitions succeed.
- Invalid lifecycle transitions fail.
- Publication and activation rules are respected.
- Cancellation preserves historical information.
- Completion follows the allowed lifecycle.
- Relevant domain events are generated.

The exact CourseVersion ownership and publication status are validated through Application contracts. Domain tests verify the validated information supplied to the aggregate.

### 4.3 Cohort

Verify:

- A Cohort belongs to one Offering.
- Invalid lifecycle transitions fail.
- A Cohort can be created without learner membership.
- Cohort activation follows the defined eligibility rules.
- Capacity configuration is valid.
- Cohort completion and cancellation preserve history.
- Domain events represent meaningful state changes.

### 4.4 Instructor Assignments

Verify:

- Offering-level assignments can be created and removed through valid transitions.
- Effective periods are valid.
- Cohort-specific additions supplement Offering assignments.
- Overrides identify the exact Offering assignment being replaced.
- An override cannot reference an unrelated Offering assignment.
- Effective instructor-team calculation follows the agreed rules.
- Invalid or conflicting assignments are rejected.

### 4.5 Capacity Rules

Verify:

- Offering capacity may be unconfigured.
- Configured capacities must be valid.
- Cohort capacities cannot exceed a configured Offering ceiling.
- Capacity reduction is rejected when local configuration becomes invalid.
- Capacity changes generate the appropriate domain event.
- CapacityRevision changes only when the relevant configuration changes.

Enrollment's actual seat allocation is not tested as an Offerings Domain responsibility.

### 4.6 Scheduling

Verify:

- Session start precedes session end.
- UTC instants are preserved.
- Timezone identifiers are validated.
- Daylight-saving transitions are handled correctly.
- Invalid schedule configurations are rejected.
- Schedule changes generate appropriate domain events.

---

## 5. Application Testing

### 5.1 General requirements

Every Application use case must be tested through its public execution boundary.

Every use case returns:

- `Result`
- `Result<T>`

Tests must verify consistent error codes and result behavior.

### 5.2 Availability workflows

Test:

- Request availability.
- Automatically approve when policy permits.
- Require approval when policy requires it.
- Reject unauthorized approval.
- Suspend availability.
- Restore availability.
- Withdraw availability.
- Reject invalid lifecycle transitions.
- Validate Academy, Branch, and Course ownership through their contracts.

### 5.3 Offering workflows

Test:

- Create Offering.
- Update permitted configuration.
- Schedule Offering.
- Publish Offering.
- Activate Offering.
- Complete Offering.
- Cancel Offering.

Verify:

- Catalog contract validation.
- Exact CourseVersion reference.
- Branch operational status.
- Branch-Course availability.
- Delivery-mode validation.
- Lifecycle requirements.
- Correct Result errors for expected failures.

### 5.4 Cohort workflows

Test:

- Create Cohort.
- Update Cohort.
- Schedule Cohort.
- Add scheduled sessions.
- Publish Cohort.
- Activate Cohort.
- Complete Cohort.
- Cancel Cohort.

Verify:

- Parent Offering ownership.
- Lifecycle requirements.
- Capacity invariants.
- Scheduling rules.
- Instructor assignment consistency.

### 5.5 Offering activation

Test the following scenarios:

1. An Offering without Cohorts cannot become Active in the initial cohort-based delivery model.
2. An Offering with an eligible Cohort may become Active.
3. A Draft or otherwise ineligible Cohort does not satisfy the activation requirement.
4. The Application layer checks eligibility without silently activating the Cohort.
5. Authorization is checked for the requested operation.

### 5.6 Instructor assignment workflows

Test:

- Assign an eligible instructor at Offering level.
- Reject an ineligible instructor.
- Add a Cohort-specific instructor.
- Override an Offering assignment.
- Remove an assignment.
- Reject an override referencing another Offering.
- Validate assignment effective periods.

People owns instructor profile eligibility. Offerings owns the assignment.

### 5.7 External contract failures

For each external contract, test:

- Valid response.
- Not found.
- Forbidden or unauthorized response where relevant.
- Unavailable dependency.
- Timeout.
- Invalid or inconsistent response.
- Retryable and non-retryable failure behavior.

A dependency outage must not be converted into a false business success.

---

## 6. Authorization Testing

Authorization tests must verify both permission and resource scope.

### 6.1 Availability permissions

Verify:

- Academy Administrator can manage availability within delegated scope.
- Branch Manager can request availability.
- Branch Manager cannot approve availability without explicit delegation.
- Unauthorized users cannot suspend or restore availability.
- Cross-Academy access is rejected.

### 6.2 Offering permissions

Verify:

- Authorized Academy administrators can manage Offerings within their scope.
- Branch Managers can perform only delegated Branch-level operations.
- Instructors cannot manage an Offering merely because they are assigned to it.
- Students cannot manage Offerings.
- Resource-level permissions are enforced.

### 6.3 Cohort permissions

Verify:

- Cohort management requires the relevant permission.
- Branch scope is enforced.
- Offering ownership is checked.
- An instructor assigned to one Cohort cannot automatically manage unrelated Cohorts.
- Cross-Branch and cross-Academy access is rejected.

### 6.4 Security invariants

Verify:

- Client-supplied AcademyId does not establish authorization.
- Client-supplied BranchId does not establish authorization.
- Resource identifiers do not bypass ownership validation.
- Missing authorization context fails closed.
- Role assignment does not automatically grant every permission.
- Delegation restrictions are respected.

---

## 7. PostgreSQL Persistence Testing

### 7.1 Database testing environment

Use Testcontainers with a real PostgreSQL instance.

The test infrastructure must:

- Start a known PostgreSQL image version.
- Apply actual EF Core migrations.
- Create isolated test database state.
- Execute real SQL constraints and indexes.
- Dispose test resources reliably.

Do not treat EF Core InMemory or SQLite as replacements for PostgreSQL.

They may be used for narrowly scoped tests only when their limitations are understood and PostgreSQL behavior is not under test.

### 7.2 Mapping tests

Verify:

- Strongly typed Guid IDs map to PostgreSQL UUID.
- Foreign-key properties map correctly.
- Audit fields map correctly.
- ActorReference persistence is correct.
- DateTimeOffset values persist and materialize correctly.
- Timezone identifiers are preserved.
- ConcurrencyVersion is configured as a concurrency token.
- Tables are created in the `offerings` schema.

### 7.3 Constraint tests

Verify:

- Duplicate Branch-Course availability records are rejected.
- Duplicate Cohort codes within an Offering are rejected.
- Cohorts cannot reference nonexistent Offerings.
- Assignments cannot reference nonexistent local aggregates.
- Invalid local foreign-key relationships are rejected.
- Cross-module references are not accidentally implemented as cross-module foreign keys.

### 7.4 Query tests

Verify:

- Branch availability queries use correct Academy and Branch filters.
- Offering queries respect lifecycle and date filters.
- Cohort queries are restricted to the requested Offering.
- Instructor assignment queries respect effective periods and status.
- Scheduled session queries return correct UTC values and ordering.

### 7.5 Migration tests

Verify:

- A clean database can be created from migrations.
- Existing databases upgrade successfully.
- Required constraints and indexes exist.
- No migration silently drops historical data.
- Migration rollback behavior is understood for the operations that support it.

---

## 8. Concurrency Testing

Concurrency tests must use multiple independent database contexts.

A single DbContext cannot adequately simulate concurrent aggregate updates.

### 8.1 Aggregate concurrency

Verify:

1. Two contexts load the same aggregate.
2. The first context modifies and commits.
3. The second context attempts to commit its stale version.
4. The second operation receives a concurrency conflict.
5. The Application layer returns the expected conflict Result.

### 8.2 Capacity concurrency

Verify:

- Concurrent Offering capacity changes cannot violate capacity invariants.
- Concurrent Cohort capacity updates cannot exceed the Offering ceiling.
- Concurrent Cohort creation cannot bypass capacity validation.
- Parent Offering locking or serialization works as designed.
- Lock ordering avoids known deadlock patterns.
- Failed transactions leave no partial changes.

### 8.3 Instructor assignment concurrency

Verify that concurrent assignment changes cannot produce invalid effective assignment state or bypass required override validation.

---

## 9. Transaction and Domain Event Testing

### 9.1 Local transaction atomicity

Verify that the following persist together:

- Aggregate changes.
- Child entity changes.
- Audit changes.
- Outbox records.

If any required operation fails, the transaction must roll back.

### 9.2 Domain event dispatch

Verify:

- Domain events are collected from aggregates.
- Internal handlers execute within the owning module.
- Handler failures cause transaction rollback.
- Events are cleared only after the appropriate successful processing lifecycle.
- Recursive event dispatch is prevented or bounded according to the shared event-dispatch standard.
- Event ordering follows the agreed implementation contract.

### 9.3 Integration event translation

Verify:

- Only approved domain events produce integration events.
- Integration contracts contain stable identifiers and schema versions.
- External side effects are not executed directly inside domain event handlers.
- Outbox messages are persisted atomically with aggregate changes.

---

## 10. Outbox and Inbox Testing

### 10.1 Outbox

Verify:

- Aggregate changes and Outbox records commit atomically.
- Rolled-back transactions do not leave publishable Outbox records.
- Only committed messages are dispatched.
- Transient failures are retried.
- Attempt counts and retry scheduling are updated.
- Permanent failures remain observable.
- Multiple dispatchers cannot incorrectly claim the same message.
- Duplicate publication does not corrupt consumer state.

### 10.2 Inbox

Verify:

- A new message is processed once.
- A duplicate message is recognized.
- Duplicate processing does not repeat the business effect.
- Inbox records and local business changes commit atomically.
- Failed processing can be retried safely.
- Message schema incompatibility is handled explicitly.

### 10.3 Delivery guarantees

The integration model assumes at-least-once delivery.

Tests must not assume exactly-once message delivery.

Idempotent processing is mandatory.

---

## 11. Capacity-Change Coordination Testing

This is a critical cross-module integration area.

The test suite must verify the complete protocol between Offerings and Enrollment.

### 11.1 Successful capacity change

1. Offerings receives a capacity-change request.
2. Offerings sends PrepareCapacityChange.
3. Enrollment validates existing commitments.
4. Enrollment creates a durable pending reservation.
5. Conflicting new allocations are blocked.
6. Offerings commits its capacity configuration.
7. Offerings persists CapacityChanged in its Outbox.
8. Enrollment consumes the event.
9. Enrollment finalizes the reservation.
10. The operation reaches its consistent completed state.

### 11.2 Rejected capacity change

Verify:

- Enrollment rejects an invalid proposed capacity.
- Offerings does not commit the new configuration.
- No CapacityChanged event is published.
- Existing allocation state remains unchanged.

### 11.3 Offerings commit failure

Verify:

- Enrollment has already created a reservation.
- Offerings local transaction fails.
- Offerings requests reservation abortion.
- Enrollment releases the reservation.
- Repeated abort requests are safe.

### 11.4 Message delivery failure

Verify:

- CapacityChanged delivery can fail temporarily.
- Outbox retry eventually delivers the event.
- Duplicate delivery does not finalize the reservation more than once.
- The reservation remains durable until resolved.

### 11.5 Process interruption

Simulate interruption after each meaningful protocol step:

- Before reservation.
- After reservation.
- Before Offerings commit.
- After Offerings commit.
- Before Enrollment finalization.
- During finalization.

Verify that retry and reconciliation recover the operation without creating contradictory capacity state.

### 11.6 Reconciliation

Verify:

- Unresolved reservations are discoverable.
- Reconciliation distinguishes committed and uncommitted capacity changes.
- Unknown outcomes are not resolved through unsafe assumptions.
- Repeated reconciliation is idempotent.
- Reconciliation actions are observable and auditable.

The tests must exercise actual integration contracts or production-equivalent implementations rather than testing only mocked method calls.

---

## 12. Presentation Testing

Verify:

- Valid requests map to the correct Application use cases.
- Invalid request payloads return the expected validation response.
- Application Result success maps to the correct HTTP status.
- Validation errors map consistently.
- NotFound maps to HTTP 404.
- Conflict maps to HTTP 409.
- Unauthorized maps to HTTP 401.
- Forbidden maps to HTTP 403.
- Unexpected exceptions map to safe Problem Details responses.
- Trace and correlation information is included according to the API standard.
- Internal exceptions and infrastructure details are not leaked.
- The public response envelope remains consistent across endpoints.

---

## 13. End-to-End API Integration Tests

Use the composed Cohesio API Host.

Verify representative workflows:

### 13.1 Availability to Offering

1. Create or establish a valid Academy and Branch.
2. Establish a valid Catalog Course and Published CourseVersion.
3. Request Branch-Course availability.
4. Complete the required approval.
5. Create a CourseOffering.
6. Publish the Offering.
7. Verify the Offering references the exact CourseVersion.

### 13.2 Offering to Cohort

1. Create an Offering.
2. Create a Cohort.
3. Configure Cohort capacity.
4. Schedule sessions.
5. Assign instructors.
6. Publish the Cohort.
7. Verify its lifecycle and scheduling state.

### 13.3 Authorization boundaries

Verify that the same operation produces different outcomes depending on:

- Identity context.
- Permission.
- Academy scope.
- Branch scope.
- Resource ownership.
- Delegation.

### 13.4 Cancellation

Verify:

- Offering cancellation is authorized.
- The expected lifecycle event is produced.
- Enrollment receives the relevant integration event.
- Historical Offering and Cohort data remain available.
- Communication consumers can receive lifecycle events without Offerings directly sending messages.

---

## 14. Test Data and Fixtures

### 14.1 Test builders

Provide reusable builders for:

- BranchCourseAvailability.
- CourseOffering.
- Cohort.
- OfferingInstructorAssignment.
- CohortInstructorAssignment.
- ScheduledSession.

Builders must create valid defaults.

Tests should explicitly override values relevant to the scenario.

### 14.2 Strongly typed IDs

Provide deterministic ID generation where useful.

Avoid unnecessary conversion to raw Guid values in test assertions.

### 14.3 Time

Use an injectable clock abstraction.

Tests must not depend on the machine's current time.

Verify boundary conditions with fixed timestamps.

### 14.4 External contracts

Use controlled fakes for:

- Catalog.
- Tenancy.
- People.
- Enrollment.
- Communication.

Fakes must model relevant success and failure responses.

For cross-module integration tests, use production-equivalent implementations where available.

### 14.5 Database isolation

Each test or isolated test collection must have independent database state.

Avoid test-order dependencies.

Do not rely on a shared mutable database state across unrelated tests.

---

## 15. Asynchronous Test Reliability

Background workers and message dispatchers require deterministic testing.

Requirements:

- Prefer directly invoking a dispatcher or worker in tests.
- Use controlled test clocks when scheduling affects behavior.
- Use bounded polling for genuinely asynchronous integration behavior.
- Avoid arbitrary fixed sleeps.
- Ensure background tasks are stopped and disposed after tests.
- Capture failures rather than allowing unobserved background exceptions.
- Test retry behavior without relying on long real-world delays.

---

## 16. Test Execution Strategy

Tests should be executable independently and through the solution's standard test commands.

Recommended execution order:

1. Domain tests.
2. Application tests.
3. Architecture tests.
4. Presentation tests.
5. Infrastructure tests.
6. API integration tests.

Fast tests should provide rapid feedback during development.

PostgreSQL and full integration tests may run in a separate CI stage but must remain mandatory before merging relevant changes.

The final CI configuration will be defined in the technical baseline and repository structure milestones.

---

## 17. Minimum Acceptance Criteria

The Course Offerings module is not considered adequately tested until:

- All aggregate lifecycle rules have tests.
- Capacity invariants have domain and application tests.
- Authorization boundaries have tests.
- Strongly typed ID mappings have PostgreSQL tests.
- Local foreign-key and uniqueness constraints have PostgreSQL tests.
- Optimistic concurrency has multi-context tests.
- Transaction rollback has integration tests.
- Outbox and Inbox idempotency have tests.
- Capacity reservation coordination has failure and recovery tests.
- Historical records are verified as preserved.
- API response mapping is consistent.
- Architecture dependency rules are enforced.
- CI executes the required test suites.

---

## 18. Final Testing Position

Course Offerings requires more than unit tests.

Its correctness depends on business rules, authorization boundaries, persistence constraints, concurrency, and coordination with Enrollment.

The testing strategy therefore combines:

- Isolated Domain tests.
- Application workflow tests.
- Authorization tests.
- PostgreSQL integration tests.
- Architecture tests.
- API tests.
- Cross-module consistency tests.
- Failure-recovery tests.

PostgreSQL Testcontainers provides realistic persistence behavior, while deterministic fakes and controlled integration environments keep the broader test suite reliable.

The goal is not simply to prove that individual methods work. It is to prove that Course Offerings remains correct under real workflows, concurrent operations, message retries, and partial failures.
