# Course Offerings — Persistence & Consistency Standard

**Status:** Proposed  
**Module:** Course Offerings & Delivery  
**Database:** PostgreSQL  
**ORM:** Entity Framework Core

---

## 1. Purpose

This document defines the persistence model and consistency requirements for the Course Offerings module.

It establishes:

- Module-owned persistence boundaries.
- Relational table responsibilities.
- Strongly typed identifier mapping.
- Foreign-key and uniqueness constraints.
- Indexing strategy.
- Optimistic concurrency.
- Transaction boundaries.
- Capacity-change consistency.
- Outbox and Inbox persistence.
- Audit and scheduling persistence.
- Persistence testing requirements.

The objective is to preserve the domain model and application workflows without allowing persistence implementation details to weaken module boundaries.

## 2. Persistence Ownership

### 2.1 Database topology

Each Academy has its own Academy database.

The initial deployment may host multiple module schemas within the same physical database. However, sharing a physical database does not mean modules share ownership of tables or persistence logic.

The Course Offerings module owns its schema and tables.

Other modules remain authoritative for their own data:

| Module | Owns |
|---|---|
| Tenancy | Academies and Branches |
| Catalog & Curriculum | Courses and CourseVersions |
| People | Persons and InstructorProfiles |
| Course Offerings | Availability, Offerings, Cohorts, schedules, instructor assignments |
| Enrollment | Enrollments, seat allocations, capacity reservations |
| Learning | Learning activities and progress |

### 2.2 Cross-module references

Course Offerings stores references to external entities using their strongly typed identifiers.

Examples:

- AcademyId
- BranchId
- CourseId
- CourseVersionId
- InstructorId

These references are validated through explicit module contracts.

The Offerings schema MUST NOT create foreign keys into tables owned by other modules.

This remains true even when those tables currently exist in the same physical PostgreSQL database.

Reasons:

1. Modules retain independent persistence ownership.
2. Database constraints must not silently create cross-module coupling.
3. Future database separation remains possible.
4. Cross-module consistency is managed through explicit contracts and integration events.

### 2.3 Local foreign keys

Foreign keys are appropriate for relationships between records owned by Course Offerings.

Examples:

- Cohort → CourseOffering.
- OfferingInstructorAssignment → CourseOffering.
- CohortInstructorAssignment → Cohort.
- CohortInstructorAssignment override → OfferingInstructorAssignment.
- ScheduledSession → Cohort.

Local foreign keys protect structural integrity without crossing module boundaries.

---

## 3. Schema Organization

Use a dedicated PostgreSQL schema:

`offerings`

The module's tables should be grouped under this schema.

Recommended tables:

| Table | Purpose |
|---|---|
| BranchCourseAvailabilities | Branch-level course availability |
| CourseOfferings | Concrete delivery instances |
| OfferingInstructorAssignments | Offering-level instructor assignments |
| Cohorts | Learner groups within Offerings |
| CohortInstructorAssignments | Cohort-specific instructor assignments |
| ScheduledSessions | Individual scheduled sessions |
| OutboxMessages | Outgoing integration events |
| InboxMessages | Incoming integration-event deduplication |

Shared infrastructure may introduce additional tables for idempotency, auditing, or operational processing. Those tables must follow the shared BuildingBlocks persistence standard.

Enrollment capacity reservations are NOT stored in this schema.

---

## 4. Identifier Mapping

All domain entity and aggregate identifiers use strongly typed Guid-backed IDs.

Example:

```csharp
public readonly record struct CourseOfferingId(Guid Value)
    : IStronglyTypedId;
```

PostgreSQL mapping:

| Domain ID | PostgreSQL |
|---|---|
| BranchCourseAvailabilityId | uuid |
| CourseOfferingId | uuid |
| CohortId | uuid |
| OfferingInstructorAssignmentId | uuid |
| CohortInstructorAssignmentId | uuid |
| ScheduledSessionId | uuid |

EF Core MUST configure explicit conversions between strongly typed IDs and PostgreSQL UUID columns.

Requirements:

- Do not expose raw Guid identifiers throughout domain code when a meaningful typed ID exists.
- IDs must be generated according to the shared identifier-generation standard.
- Empty IDs must not be accepted for persisted entities.
- Foreign-key properties must use the corresponding strongly typed identifiers.

The persistence layer must not weaken domain type safety merely to simplify EF Core mapping.

---

## 5. BranchCourseAvailabilities

### 5.1 Table

`offerings.branch_course_availabilities`

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Primary key |
| AcademyId | uuid | Academy reference |
| BranchId | uuid | Branch reference |
| CourseId | uuid | Course reference |
| Status | smallint | Availability lifecycle state |
| RequestedBy | jsonb or mapped actor columns | Requesting actor |
| ApprovedBy | jsonb or mapped actor columns | Approving actor |
| RequestedAtUtc | timestamptz | Request timestamp |
| ApprovedAtUtc | timestamptz | Approval timestamp |
| SuspendedAtUtc | timestamptz | Suspension timestamp |
| CreatedAtUtc | timestamptz | Audit |
| CreatedBy | mapped actor columns | Audit |
| ModifiedAtUtc | timestamptz | Audit |
| ModifiedBy | mapped actor columns | Audit |
| ConcurrencyVersion | bigint | Optimistic concurrency |

Actor references must follow the shared ActorReference persistence mapping. JSONB is acceptable for an immutable structured actor reference if the shared implementation standard selects that mapping; otherwise use explicit columns.

### 5.2 Uniqueness

A Branch has one current availability record for a particular Course.

Enforce:

`UNIQUE (AcademyId, BranchId, CourseId)`

The same record moves through its lifecycle:

- PendingApproval
- Available
- Suspended
- Unavailable

Repeated requests, approvals, suspensions, and restorations update the existing record rather than creating duplicate current records.

Historical changes are preserved through auditing and the relevant domain/integration event history.

### 5.3 Indexes

Recommended indexes:

- `(AcademyId, BranchId, Status)`
- `(AcademyId, CourseId, Status)`
- `(BranchId, Status)`

These support branch availability views and Academy-level management queries.

### 5.4 Integrity

The database does not verify that the referenced Branch belongs to the Academy or that the Course belongs to the Academy.

Those checks belong to the Tenancy and Catalog contracts respectively.

---

## 6. CourseOfferings

### 6.1 Table

`offerings.course_offerings`

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Primary key |
| AcademyId | uuid | Academy reference |
| BranchId | uuid | Exactly one Branch |
| CourseId | uuid | Catalog Course reference |
| CourseVersionId | uuid | Exact published version |
| Status | smallint | Offering lifecycle state |
| DeliveryMode | smallint | Online, InPerson, Hybrid |
| StartsAtUtc | timestamptz | Optional offering start |
| EndsAtUtc | timestamptz | Optional offering end |
| TimeZoneId | text | IANA timezone identifier |
| CapacityLimit | integer | Optional Offering ceiling |
| CapacityRevision | bigint | Capacity configuration revision |
| ConcurrencyVersion | bigint | Optimistic concurrency |
| CreatedAtUtc | timestamptz | Audit |
| CreatedBy | mapped actor columns | Audit |
| ModifiedAtUtc | timestamptz | Audit |
| ModifiedBy | mapped actor columns | Audit |

Additional columns may be introduced for confirmed domain attributes. Do not introduce fields merely because they are technically convenient.

### 6.2 Course version reference

An Offering must reference the exact published CourseVersion selected during creation.

Persist both:

- CourseId
- CourseVersionId

The reference must not silently change when Catalog publishes another version.

The database cannot independently establish that the referenced version belongs to the referenced Course or that it is Published because those records belong to Catalog.

The Application layer validates these conditions through the Catalog contract.

### 6.3 Branch ownership

Each Offering belongs to exactly one Branch.

`AcademyId` and `BranchId` are stored together to preserve the ownership context.

The Tenancy contract validates their relationship and operational status.

### 6.4 Capacity configuration

`CapacityLimit` is nullable.

- A null value means no Offering-level ceiling is configured.
- A positive value defines the maximum configured capacity across its Cohorts.
- Invalid or non-positive values must be rejected by domain validation.

The Offering's configured capacity is not the number of available seats.

Enrollment owns actual seat allocation and reservation.

### 6.5 Indexes

Recommended indexes:

- `(AcademyId, BranchId, Status)`
- `(AcademyId, Status, StartsAtUtc)`
- `(BranchId, StartsAtUtc)`
- `(CourseId, CourseVersionId)`
- `(Status, StartsAtUtc)`

Index selection should be confirmed against actual query patterns and execution plans.

Do not add indexes indiscriminately to every column.

### 6.6 Offering code

No unique Offering code constraint is introduced in this standard.

A business identifier must first be established as an explicit domain requirement before persistence imposes uniqueness or allocation rules.

---

## 7. OfferingInstructorAssignments

### 7.1 Table

`offerings.offering_instructor_assignments`

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Primary key |
| OfferingId | uuid | Local Offering reference |
| InstructorId | uuid | People reference |
| AssignmentRole | smallint | Instructor responsibility |
| Status | smallint | Assignment lifecycle |
| EffectiveFromUtc | timestamptz | Optional start |
| EffectiveUntilUtc | timestamptz | Optional end |
| CreatedAtUtc | timestamptz | Audit |
| CreatedBy | mapped actor columns | Audit |
| ModifiedAtUtc | timestamptz | Audit |
| ModifiedBy | mapped actor columns | Audit |
| ConcurrencyVersion | bigint | Optimistic concurrency |

### 7.2 Constraints

- `OfferingId` has a local foreign key to CourseOfferings.
- `InstructorId` is validated through People.
- Effective date ranges must be valid.
- Assignment lifecycle rules are enforced by the Domain and Application layers.

Multiple assignments may exist over time.

Do not introduce a blanket unique constraint on `(OfferingId, InstructorId)` unless the domain explicitly prohibits historical or multiple-role assignments.

### 7.3 Indexes

- `(OfferingId, Status)`
- `(InstructorId, Status)`
- `(OfferingId, EffectiveFromUtc, EffectiveUntilUtc)`

---

## 8. Cohorts

### 8.1 Table

`offerings.cohorts`

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Primary key |
| OfferingId | uuid | Parent Offering |
| Code | text | Cohort code |
| Name | text | Display name |
| Status | smallint | Cohort lifecycle |
| CapacityLimit | integer | Optional Cohort ceiling |
| ConcurrencyVersion | bigint | Optimistic concurrency |
| CreatedAtUtc | timestamptz | Audit |
| CreatedBy | mapped actor columns | Audit |
| ModifiedAtUtc | timestamptz | Audit |
| ModifiedBy | mapped actor columns | Audit |

### 8.2 Relationship

Cohort has a local foreign key to CourseOffering.

The foreign key must prevent a Cohort from referencing a nonexistent Offering.

Deleting an Offering must not cascade-delete its Cohorts.

Historical delivery records must remain preserved.

### 8.3 Cohort code uniqueness

Cohort codes are unique within an Offering:

`UNIQUE (OfferingId, Code)`

If the domain later introduces code reuse or archival semantics that require different behavior, the constraint must be revised through an explicit architectural decision.

### 8.4 Capacity

A Cohort may have its own optional capacity limit.

When an Offering has a capacity ceiling:

`SUM(Cohort.CapacityLimit) <= Offering.CapacityLimit`

The rule must be validated whenever:

- An Offering capacity changes.
- A Cohort capacity changes.
- A Cohort is created.
- A Cohort is removed from active delivery or otherwise changes the capacity calculation.

Null capacities must be interpreted consistently by the Domain and Application layers. They must not be silently treated as zero when that would create an invalid capacity configuration.

Enrollment remains responsible for actual seat consumption.

### 8.5 Indexes

- `(OfferingId, Status)`
- `(OfferingId, Code)` — also supported by the unique constraint.
- `(Status, OfferingId)`

---

## 9. CohortInstructorAssignments

### 9.1 Table

`offerings.cohort_instructor_assignments`

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Primary key |
| CohortId | uuid | Local Cohort reference |
| InstructorId | uuid | People reference |
| AssignmentRole | smallint | Responsibility |
| AssignmentType | smallint | Addition or override |
| ReplacesAssignmentId | uuid | Optional Offering assignment reference |
| Status | smallint | Assignment lifecycle |
| EffectiveFromUtc | timestamptz | Optional start |
| EffectiveUntilUtc | timestamptz | Optional end |
| CreatedAtUtc | timestamptz | Audit |
| CreatedBy | mapped actor columns | Audit |
| ModifiedAtUtc | timestamptz | Audit |
| ModifiedBy | mapped actor columns | Audit |

### 9.2 Assignment behavior

Cohort assignments can:

1. Add an instructor to the Cohort's effective team.
2. Explicitly replace an Offering-level instructor assignment for that Cohort.

An override must identify the exact Offering assignment it replaces.

A replacement reference must point to an assignment belonging to the same Offering as the Cohort.

This rule requires application/domain validation because it spans the Cohort and Offering assignment relationship.

### 9.3 Constraints

- CohortId has a local foreign key to Cohorts.
- ReplacesAssignmentId, when present, has a local foreign key to OfferingInstructorAssignments.
- InstructorId is validated through People.
- AssignmentType and ReplacesAssignmentId must be consistent.

The Domain and Application layers must reject an override referencing an unrelated Offering assignment.

### 9.4 Indexes

- `(CohortId, Status)`
- `(InstructorId, Status)`
- `(ReplacesAssignmentId)`

---

## 10. ScheduledSessions

### 10.1 Table

`offerings.scheduled_sessions`

ScheduledSession is a child entity of Cohort.

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Primary key |
| CohortId | uuid | Local Cohort reference |
| StartsAtUtc | timestamptz | Session start |
| EndsAtUtc | timestamptz | Session end |
| TimeZoneId | text | IANA timezone identifier |
| DeliveryMode | smallint | Session delivery mode |
| Status | smallint | Session lifecycle |
| LocationReference | text | Optional location reference |
| CreatedAtUtc | timestamptz | Audit |
| CreatedBy | mapped actor columns | Audit |
| ModifiedAtUtc | timestamptz | Audit |
| ModifiedBy | mapped actor columns | Audit |

Additional scheduling details should be introduced only when supported by the domain requirements.

### 10.2 Time handling

Persist actual session instants in UTC using PostgreSQL `timestamptz`.

Persist the relevant timezone identifier separately.

The timezone identifier preserves the intended local scheduling context and supports correct display and future schedule operations.

Requirements:

- Start must be earlier than end.
- Persisted instants must be normalized to UTC.
- Timezone identifiers must be validated.
- Daylight-saving transitions must be handled explicitly when converting local schedule input into UTC instants.
- Do not rely on the database server's local timezone.

### 10.3 Indexes

- `(CohortId, StartsAtUtc)`
- `(StartsAtUtc, EndsAtUtc)`
- `(CohortId, Status, StartsAtUtc)`

### 10.4 Scheduling conflicts

A simple unique index is not sufficient to enforce all scheduling and resource-conflict rules.

Conflicts can involve:

- Instructor availability.
- Room availability.
- Branch resources.
- Delivery-mode restrictions.
- Other scheduled sessions.

These rules require explicit scheduling validation and coordination.

PostgreSQL constraints may be added for narrowly defined conflicts where the relevant data is locally owned and the rule can be expressed reliably.

Do not treat an application-level availability check as a concurrency-safe reservation.

---

## 11. Audit Persistence

All persisted entities inherit from the shared BaseEntity standard.

Required audit properties:

- Id
- CreatedAtUtc
- CreatedBy
- ModifiedAtUtc
- ModifiedBy

### 11.1 ActorReference

CreatedBy and ModifiedBy represent ActorReference, not merely a Guid.

The persisted representation must retain:

- ActorId
- ActorType
- IdentityContext
- ContextId

The exact EF Core mapping is owned by BuildingBlocks.Infrastructure.

### 11.2 Audit population

A shared persistence interceptor or equivalent infrastructure component populates audit values.

Requirements:

1. Creation metadata is assigned when a new entity is persisted.
2. Modification metadata is updated when an existing entity changes.
3. Creation metadata is preserved on updates.
4. Normal application operations have an identifiable actor.
5. Controlled imports or legacy operations may have a null actor only when explicitly permitted.
6. System and service operations use identifiable system/service actors.

The Domain layer must not depend on EF Core or HttpContext.

### 11.3 Audit history

Entity audit columns are not a complete audit history.

Security-sensitive and business-significant operations require dedicated audit records or immutable audit events.

Examples:

- Availability approval.
- Availability suspension.
- Offering publication.
- Offering activation.
- Instructor assignment changes.
- Cohort cancellation.
- Capacity changes.

---

## 12. Concurrency Control

### 12.1 Strategy

Use an application-managed `long ConcurrencyVersion` as an EF Core concurrency token.

PostgreSQL does not provide SQL Server-style `rowversion` behavior.

The application-managed token provides a consistent strategy across persisted aggregate roots.

### 12.2 Update behavior

When an aggregate changes:

1. EF Core includes the original ConcurrencyVersion in the update predicate.
2. The update increments the version.
3. If no row matches the expected version, EF Core reports a concurrency conflict.
4. The Application layer translates the conflict into the agreed Result error contract.

The version must be incremented consistently by the shared persistence infrastructure.

Do not increment the token multiple times for the same aggregate during one logical save operation.

### 12.3 Conflict handling

A concurrency conflict is an expected operational outcome.

It must not be returned as a successful operation.

The Application layer may:

- Return a stable conflict error.
- Reload and retry when the operation is safe and retryable.
- Require the user to refresh and resubmit.

Do not automatically overwrite newer state.

### 12.4 Multi-aggregate operations

Operations involving CourseOffering and Cohort must execute within a consistent local transaction.

Where concurrent capacity modifications are possible, all relevant workflows must coordinate through the same Offering-level serialization mechanism.

A transaction may acquire a PostgreSQL row lock on the parent Offering before modifying its capacity configuration or related Cohort capacities.

Use a consistent lock order to reduce deadlock risk.

Optimistic concurrency remains required even when explicit locks are used.

---

## 13. Capacity Consistency

### 13.1 Ownership

Capacity responsibilities are separated:

| Responsibility | Owner |
|---|---|
| Offering capacity ceiling | Course Offerings |
| Cohort capacity configuration | Course Offerings |
| Enrollment seat allocation | Enrollment |
| Capacity reservations | Enrollment |
| Actual available-seat calculation | Enrollment |
| Capacity-change coordination | Both modules through explicit contracts |

Course Offerings must not create a second authoritative reservation or enrollment table.

### 13.2 Local capacity invariants

Course Offerings validates:

`SUM(Cohort capacities) <= Offering capacity ceiling`

when the Offering ceiling is configured.

All changes affecting this invariant must use a transaction and the agreed concurrency strategy.

### 13.3 Cross-module capacity-change protocol

Changing a capacity configuration may affect existing seat commitments.

The operation must use the agreed reservation protocol.

**Step 1 — Prepare**

Offerings sends Enrollment:

`PrepareCapacityChange`

The request contains:

- CapacityChangeId
- Target scope
- Proposed capacity
- Expected CapacityRevision
- Correlation and idempotency information

**Step 2 — Reserve**

Enrollment validates existing allocations and commitments.

If valid, Enrollment creates a durable pending reservation.

While the reservation is pending, Enrollment must prevent allocations that would violate the proposed configuration.

**Step 3 — Commit Offerings configuration**

Offerings opens a local transaction and:

1. Verifies the expected capacity revision.
2. Updates the Offering or Cohort capacity configuration.
3. Increments CapacityRevision.
4. Persists a CapacityChanged Outbox message containing CapacityChangeId and the new revision.
5. Commits the transaction.

The aggregate update and Outbox message must be atomic.

**Step 4 — Finalize Enrollment reservation**

Enrollment consumes CapacityChanged.

It finalizes the pending reservation idempotently.

**Step 5 — Failure handling**

If the Offerings transaction fails, Offerings requests reservation abortion.

Enrollment releases the reservation idempotently.

If a process crashes or the outcome is uncertain, reconciliation determines the correct final state.

### 13.4 Reservation ownership

Pending reservation state, reservation expiration policy, seat allocation, and reservation reconciliation are owned by Enrollment.

Offerings may persist its own CapacityRevision and correlation identifiers, but it must not duplicate Enrollment's reservation state.

### 13.5 No silent expiration

A pending reservation must not silently expire in a way that permits conflicting allocations while the Offerings change may still commit.

Unresolved reservations require explicit reconciliation.

### 13.6 Capacity-change idempotency

CapacityChangeId must remain stable across retries of the same logical operation.

Both modules must make repeated processing safe.

A new logical capacity change must use a new identifier.

---

## 14. Transactions and Unit of Work

### 14.1 Local transaction boundary

Course Offerings uses the shared Unit of Work abstraction.

The following changes must be atomic when they belong to one logical operation:

- Aggregate state changes.
- Local child-entity changes.
- Audit metadata.
- Domain event processing.
- Corresponding Outbox messages.

### 14.2 Example: Publishing an Offering

Within one local transaction:

1. Validate the Offering lifecycle transition.
2. Update Offering state.
3. Persist audit changes.
4. Collect relevant domain events.
5. Translate applicable events into integration events.
6. Persist Outbox messages.
7. Commit.

No external message is published directly before the transaction commits.

### 14.3 Example: Creating a Cohort

Within one local transaction:

1. Validate the Offering.
2. Validate the Cohort configuration.
3. Validate capacity invariants.
4. Create the Cohort.
5. Persist audit changes.
6. Persist applicable Outbox messages.
7. Commit.

### 14.4 Rollback

If any required local operation fails:

- Aggregate changes are rolled back.
- Child entity changes are rolled back.
- Outbox records are rolled back.
- The operation returns the appropriate Result or propagates an unexpected exception.

The Unit of Work must not report success when the transaction did not commit.

---

## 15. Outbox and Inbox Persistence

### 15.1 Outbox

`offerings.outbox_messages`

The Outbox belongs to the Offerings module.

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Message ID |
| MessageType | text | Contract/event type |
| SchemaVersion | integer | Contract version |
| Payload | jsonb | Serialized integration event |
| OccurredAtUtc | timestamptz | Event occurrence |
| CreatedAtUtc | timestamptz | Persistence time |
| CorrelationId | uuid | Operation correlation |
| CausationId | uuid | Causing message/operation |
| CapacityChangeId | uuid | Optional capacity-change reference |
| Status | smallint | Dispatch state |
| AttemptCount | integer | Delivery attempts |
| NextAttemptAtUtc | timestamptz | Retry scheduling |
| DispatchedAtUtc | timestamptz | Successful dispatch time |
| LastError | text | Operational diagnostic |

The exact shared Outbox model may add lease, lock, or dispatcher ownership fields.

### 15.2 Outbox requirements

- Persist the Outbox record in the same transaction as the aggregate change.
- Dispatch only committed records.
- Assume at-least-once delivery.
- Use stable message identifiers.
- Retry transient failures.
- Prevent multiple dispatchers from incorrectly claiming the same message.
- Retain enough operational information for reconciliation.
- Do not silently discard failed messages.

### 15.3 Inbox

`offerings.inbox_messages`

The Inbox deduplicates incoming integration events.

Suggested columns:

| Column | Type | Description |
|---|---|---|
| Id | uuid | Local record ID |
| ConsumerName | text | Logical consumer |
| MessageId | uuid | Original message ID |
| MessageType | text | Event type |
| ReceivedAtUtc | timestamptz | Receipt time |
| ProcessedAtUtc | timestamptz | Successful processing time |
| Status | smallint | Processing state |
| Error | text | Last processing error |

Enforce:

`UNIQUE (ConsumerName, MessageId)`

The Inbox record and local business changes must be committed atomically when processing a message.

A duplicate message must not repeat its business effect.

### 15.4 Ownership

Each module owns its own Outbox and Inbox persistence.

Do not create a single shared table that allows modules to bypass independent ownership and operational responsibilities.

Shared infrastructure may provide reusable implementations and abstractions.

---

## 16. Deletion and Historical Preservation

Course Offerings must preserve historical delivery information.

Requirements:

- Do not physically delete published Offerings.
- Do not physically delete Cohorts with historical delivery activity.
- Do not cascade-delete scheduled sessions or assignments when their parent is archived or cancelled.
- Use lifecycle transitions and archival rules.
- Preserve historical references to CourseVersions.
- Preserve audit and integration history according to retention policy.

The exact retention and privacy-erasure policies are governed by the platform-wide data-retention standard.

---

## 17. JSONB Usage

JSONB is appropriate for data that is genuinely flexible or envelope-oriented.

Acceptable examples:

- Outbox event payloads.
- Flexible integration metadata.
- A structured ActorReference if selected by the shared audit mapping.

Do not use JSONB to avoid modeling relational domain concepts.

The following remain relational:

- Cohorts.
- ScheduledSessions.
- Instructor assignments.
- Capacity configuration.
- Course and CourseVersion references.
- Lifecycle state.

This preserves queryability, referential integrity, and meaningful constraints.

---

## 18. Persistence Testing Strategy

Persistence tests must use PostgreSQL-compatible behavior.

Do not rely exclusively on EF Core InMemory or SQLite for validating PostgreSQL-specific constraints and transaction semantics.

### 18.1 Mapping tests

Verify:

- Strongly typed ID conversions.
- UUID mappings.
- Audit column mappings.
- ActorReference mappings.
- UTC timestamp handling.
- Concurrency token configuration.
- Schema and table ownership.

### 18.2 Constraint tests

Verify:

- One availability record per Academy/Branch/Course.
- Unique Cohort code within an Offering.
- Valid local foreign keys.
- Invalid Cohort-to-Offering references are rejected.
- Invalid assignment override references are rejected.
- Invalid capacity configurations are rejected.

### 18.3 Transaction tests

Verify:

- Aggregate changes and Outbox messages commit together.
- Failed operations roll back both.
- Domain event handler failures roll back the transaction.
- Inbox processing and local changes commit atomically.

### 18.4 Concurrency tests

Verify:

- Concurrent updates detect stale ConcurrencyVersion values.
- Conflicting capacity changes cannot violate Offering capacity.
- Concurrent Cohort creation or capacity updates preserve aggregate invariants.
- Duplicate integration messages do not repeat business effects.
- Concurrent Outbox dispatch does not incorrectly claim the same message.

### 18.5 Capacity coordination tests

Verify the full protocol:

1. Enrollment accepts a valid reservation.
2. Enrollment rejects an invalid proposed capacity.
3. Pending reservations block conflicting allocations.
4. Offerings commits the new capacity and Outbox message atomically.
5. Enrollment finalizes the reservation idempotently.
6. Failed Offerings commits trigger reservation abortion.
7. Interrupted operations are recoverable through reconciliation.

### 18.6 Historical data tests

Verify:

- Published CourseVersion references remain unchanged.
- Cancelled and completed Offerings remain readable.
- Historical Cohorts and Sessions are preserved.
- Archiving does not cascade-delete historical records.

---

## 19. Operational Observability

Persistence and background processing must expose sufficient diagnostic information.

Capture:

- Aggregate identifiers.
- Academy and Branch context.
- CorrelationId.
- CausationId.
- CapacityChangeId where applicable.
- Outbox message identifiers.
- Inbox consumer and message identifiers.
- Concurrency conflict information.
- Retry and reconciliation outcomes.

Do not log credentials, tokens, or unnecessary personal information.

Metrics should include:

- Pending Outbox count.
- Oldest pending Outbox age.
- Failed dispatch count.
- Inbox processing failures.
- Pending capacity reservations reported by Enrollment.
- Capacity reconciliation failures.
- Concurrency conflict count.

---

## 20. Implementation Rules

The implementation must follow these rules:

1. Course Offerings owns its persistence schema.
2. Cross-module references do not create cross-module database foreign keys.
3. Local aggregate relationships use appropriate local constraints.
4. Strongly typed IDs map to PostgreSQL UUID.
5. Audit fields follow the shared BaseEntity standard.
6. All persisted timestamps use UTC.
7. Scheduling retains its timezone context.
8. Aggregate updates use optimistic concurrency.
9. Capacity invariants are protected against concurrent changes.
10. Enrollment owns seat reservations and actual allocations.
11. Capacity changes follow the agreed reservation protocol.
12. Aggregate changes and Outbox records commit atomically.
13. Incoming messages are processed idempotently through Inbox.
14. Historical delivery records are preserved.
15. Persistence tests run against PostgreSQL-compatible infrastructure.

---

## 21. Decisions Deferred to Implementation

The following details may be finalized during technical implementation without changing the domain ownership model:

- Exact EF Core configuration style.
- Exact ActorReference column mapping.
- Outbox dispatcher lease strategy.
- Inbox retention and cleanup policy.
- PostgreSQL index tuning after query-plan analysis.
- Whether specific scheduling conflicts justify database-level exclusion constraints.
- Exact transaction isolation level for individual workflows.
- Exact concurrency-token increment implementation.
- Exact reconciliation worker scheduling.

Any decision that changes aggregate ownership, module boundaries, capacity ownership, or the agreed consistency protocol requires an explicit architectural decision.

---

## 22. Final Architectural Position

Course Offerings persistence follows a module-owned relational model.

The module owns BranchCourseAvailability, CourseOffering, Cohort, instructor assignments, and scheduled sessions.

Catalog, Tenancy, and People remain authoritative for their respective referenced entities.

Enrollment remains authoritative for reservations and actual seat allocation.

Local transactions, optimistic concurrency, database constraints, and the Outbox/Inbox pattern protect consistency without introducing distributed ACID transactions or cross-module persistence coupling.

This design preserves the modular monolith architecture while keeping a practical path open for future independent module databases.
