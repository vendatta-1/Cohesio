# Course Offerings & Delivery — Application Workflows

**Document ID:** COH-APP-OFFERINGS  
**Version:** 0.1  
**Status:** Initial Application Workflow Specification  
**Bounded Context:** Course Offerings & Delivery  
**Product:** Cohesio  
**Architecture:** Modular Monolith, Clean Architecture, DDD, CQRS

---

## 1. Purpose

This document defines the Application-layer workflows for the Course Offerings & Delivery module.

It specifies:

- Commands and queries.
- Application use-case responsibilities.
- Aggregate coordination.
- Preconditions and postconditions.
- Authorization requirements.
- Transaction boundaries.
- Expected business failures.
- Domain event collection and integration event publication.
- Cross-module interactions.
- Idempotency and concurrency expectations.

The Application layer coordinates domain behavior. It must not replace aggregate invariants or take ownership of another module's business rules.

---

## 2. Application Layer Responsibilities

The Application layer is responsible for:

1. Receiving and validating use-case requests.
2. Enforcing application-level authorization.
3. Loading the required aggregate roots.
4. Obtaining external module information through explicit contracts.
5. Coordinating operations across aggregates.
6. Managing Unit of Work boundaries.
7. Persisting aggregate changes.
8. Coordinating domain event dispatch and Outbox persistence.
9. Returning standardized Result contracts.
10. Exposing query results through read DTOs.

The Application layer must not:

- Contain HTTP-specific logic.
- Depend on ASP.NET Core controllers or endpoint implementations.
- Access another module's internal repositories.
- Modify another module's aggregates directly.
- Perform direct external side effects inside domain event handlers.
- Return EF Core entities or domain aggregates from public use cases.
- Treat client-supplied identifiers as authorization proof.

---

## 3. Architectural Structure

The module follows the shared Cohesio architecture:

```text
CourseOfferings.Presentation
        |
        v
CourseOfferings.Application
        |
        v
CourseOfferings.Domain

CourseOfferings.Infrastructure
        |
        +---- Application
        |
        +---- Domain
        |
        +---- BuildingBlocks.Infrastructure
```

The Application layer depends on its own Domain and shared BuildingBlocks abstractions.

Infrastructure implements repositories, persistence, and external integration adapters.

Presentation exposes HTTP contracts and maps use-case results to public API responses.

---

## 4. Use-Case Conventions

### 4.1 Commands

Commands represent requests to change domain state.

Examples:

```text
RequestBranchCourseAvailabilityCommand
ApproveBranchCourseAvailabilityCommand
CreateCourseOfferingCommand
ScheduleCourseOfferingCommand
PublishCourseOfferingCommand
ActivateCourseOfferingCommand
CreateCohortCommand
ScheduleCohortCommand
AssignOfferingInstructorCommand
CancelCourseOfferingCommand
```

Commands must:

- Represent one application operation.
- Contain the minimum required input.
- Avoid embedding domain entities.
- Avoid carrying trusted authorization claims from clients.
- Support idempotency where retries could repeat a business operation.

### 4.2 Queries

Queries retrieve information without changing domain state.

Examples:

```text
GetBranchCourseAvailabilityQuery
GetCourseOfferingByIdQuery
GetCourseOfferingsByBranchQuery
GetCohortsByOfferingQuery
GetCohortScheduleQuery
GetEffectiveCohortInstructorsQuery
GetOfferingCapacitySummaryQuery
```

Queries return read DTOs or paged read DTOs.

They do not return domain aggregates.

### 4.3 Result Contract

Every Application use case returns the shared:

```text
Result
Result<T>
```

This applies to every command and query, including operations that are expected to succeed under normal conditions.

Examples:

```csharp
Task<Result> Handle(
    CreateCourseOfferingCommand request,
    CancellationToken cancellationToken);

Task<Result<CourseOfferingDetailsDto>> Handle(
    GetCourseOfferingByIdQuery request,
    CancellationToken cancellationToken);
```

No Application use case returns a raw DTO, entity, collection, or nullable object as its result.

Expected business failures use standardized error codes.

Unexpected technical failures remain exceptions.

### 4.4 Error Ownership

The Offerings module owns its business error codes.

Examples:

```text
offerings.availability.not_found
offerings.availability.already_available
offerings.availability.approval_required
offerings.availability.not_approved

offerings.offering.not_found
offerings.offering.course_not_available
offerings.offering.course_archived
offerings.offering.course_version_not_published
offerings.offering.invalid_lifecycle_transition
offerings.offering.cohort_required
offerings.offering.branch_mismatch
offerings.offering.capacity_exceeded

offerings.cohort.not_found
offerings.cohort.invalid_lifecycle_transition
offerings.cohort.schedule_required
offerings.cohort.capacity_exceeded

offerings.instructor.not_eligible
offerings.instructor.assignment_conflict

offerings.schedule.invalid_time_range
offerings.schedule.resource_conflict
```

These are representative codes. The final error catalog is established in the module's API and implementation standards.

---

## 5. External Module Contracts

Application workflows must use explicit contracts to obtain information owned by other modules.

### 5.1 Catalog Contract

Required information:

- Course identity.
- Academy ownership.
- Course lifecycle.
- Course Version identity.
- Course Version ownership.
- Course Version publication status.

Representative abstraction:

```csharp
public interface ICourseCatalogReader
{
    Task<Result<CourseReferenceDto>> GetCourseAsync(
        CourseId courseId,
        CancellationToken cancellationToken);

    Task<Result<CourseVersionReferenceDto>> GetPublishedVersionAsync(
        CourseId courseId,
        CourseVersionId courseVersionId,
        CancellationToken cancellationToken);
}
```

The exact interface and DTO definitions follow the shared integration contract standard.

### 5.2 Tenancy Contract

Required information:

- Academy identity and lifecycle.
- Branch identity.
- Branch ownership by Academy.
- Branch operational eligibility.

Representative abstraction:

```csharp
public interface IBranchContextReader
{
    Task<Result<BranchReferenceDto>> GetBranchAsync(
        AcademyId academyId,
        BranchId branchId,
        CancellationToken cancellationToken);
}
```

### 5.3 People Contract

Required information:

- Instructor identity.
- Academy affiliation.
- Instructor Profile status.
- Eligibility to receive an assignment.

Representative abstraction:

```csharp
public interface IInstructorEligibilityReader
{
    Task<Result<InstructorReferenceDto>> GetEligibleInstructorAsync(
        AcademyId academyId,
        InstructorId instructorId,
        CancellationToken cancellationToken);
}
```

### 5.4 Academy Policy Contract

Required information:

- Branch Course Availability approval policy.
- Relevant operational policies.

The Application layer obtains policy through an explicit contract or a locally maintained policy projection.

Policy changes must not be silently inferred from a user role.

### 5.5 Enrollment Contract

Required information when changing capacity or handling cancellation:

- Existing enrollment counts.
- Relevant capacity commitments.
- Whether a proposed capacity reduction would invalidate existing enrollments.

Enrollment remains authoritative for actual enrollment and seat allocation.

The Offerings Application layer must not directly query Enrollment's database tables.

---

## 6. Branch Course Availability Workflows

### 6.1 Request Branch Course Availability

**Command:** `RequestBranchCourseAvailabilityCommand`

**Purpose:** Request permission for a Course to be offered in a Branch.

#### Preconditions

1. The Academy exists and is operational.
2. The Branch belongs to the Academy.
3. The Course belongs to the same Academy.
4. No active availability record already exists for the Branch and Course.
5. The caller is authorized to request availability.

#### Workflow

1. Authenticate the actor through the shared request pipeline.
2. Authorize `offerings.availability.request` at the appropriate Academy or Branch scope.
3. Load Branch and Course references through their owning module contracts.
4. Retrieve the Academy availability approval policy.
5. Check whether an existing availability record exists.
6. Create the aggregate in the appropriate state:
   - `Available` for automatic approval.
   - `PendingApproval` for mandatory approval.
7. Record the actor and audit information.
8. Persist the aggregate.
9. Collect and dispatch its domain events.
10. Persist relevant integration events through the Outbox.
11. Return `Result<BranchCourseAvailabilityDto>`.

#### Expected Failures

```text
offerings.branch.not_found
offerings.course.not_found
offerings.academy.mismatch
offerings.availability.already_exists
offerings.availability.request_forbidden
```

#### Transaction Boundary

One local transaction for creating the availability aggregate and its Outbox records.

---

### 6.2 Approve Branch Course Availability

**Command:** `ApproveBranchCourseAvailabilityCommand`

#### Preconditions

1. The availability record exists.
2. Its state is `PendingApproval`.
3. The caller is authorized to approve availability.
4. The approval policy permits manual approval.

#### Workflow

1. Load the availability aggregate.
2. Authorize the actor at the applicable scope.
3. Verify the current lifecycle state.
4. Invoke the aggregate approval operation.
5. Record the approving actor.
6. Persist the aggregate.
7. Dispatch domain events.
8. Persist relevant integration events through the Outbox.
9. Return `Result`.

#### Expected Failures

```text
offerings.availability.not_found
offerings.availability.not_pending
offerings.availability.approval_not_allowed
offerings.availability.approval_forbidden
```

Approval must not create a Course Offering automatically.

---

### 6.3 Suspend Branch Course Availability

**Command:** `SuspendBranchCourseAvailabilityCommand`

#### Workflow

1. Load the availability aggregate.
2. Authorize the actor.
3. Verify the aggregate can be suspended.
4. Execute the aggregate operation.
5. Persist the state transition and Outbox records.
6. Return `Result`.

Suspension prevents new Offerings from being created against this availability.

Existing Offerings remain unchanged unless a separate authorized workflow explicitly changes their state.

---

### 6.4 Restore Branch Course Availability

**Command:** `RestoreBranchCourseAvailabilityCommand`

#### Workflow

1. Load the availability aggregate.
2. Authorize the actor.
3. Validate the transition from Suspended to Available.
4. Restore availability.
5. Persist changes and events.
6. Return `Result`.

Restoration does not automatically publish or activate existing Offerings.

---

### 6.5 Withdraw Branch Course Availability

**Command:** `WithdrawBranchCourseAvailabilityCommand`

#### Workflow

1. Load the availability aggregate.
2. Authorize the actor.
3. Validate that withdrawal is allowed.
4. Execute the aggregate transition.
5. Persist changes and events.
6. Return `Result`.

Withdrawal must preserve historical records.

---

## 7. Course Offering Workflows

### 7.1 Create Course Offering

**Command:** `CreateCourseOfferingCommand`

**Purpose:** Create a delivery instance from an exact published Course Version.

#### Preconditions

1. Academy exists and is operational.
2. Branch belongs to the Academy.
3. Course belongs to the Academy.
4. Course is not archived.
5. Course Version belongs to the Course.
6. Course Version is Published.
7. Branch Course Availability is Available.
8. Caller has the required scoped permission.

#### Workflow

1. Authenticate the actor.
2. Authorize `offerings.offering.create` at the Branch scope.
3. Load the Branch reference.
4. Load the Course reference.
5. Load the exact published Course Version reference.
6. Load the Branch Course Availability aggregate.
7. Verify the availability state is `Available`.
8. Validate the Course and Branch belong to the same Academy.
9. Validate that the Course Version belongs to the Course.
10. Validate that the Course Version is currently Published.
11. Construct the Course Offering aggregate with:
    - AcademyId.
    - BranchId.
    - CourseId.
    - CourseVersionId.
    - Delivery configuration.
    - Initial Draft state.
12. Persist the aggregate.
13. Dispatch domain events.
14. Persist relevant Outbox events.
15. Return `Result<CourseOfferingDto>`.

#### Expected Failures

```text
offerings.academy.not_found
offerings.branch.not_found
offerings.branch.academy_mismatch
offerings.course.not_found
offerings.course.archived
offerings.course_version.not_found
offerings.course_version.course_mismatch
offerings.course_version.not_published
offerings.availability.not_found
offerings.availability.not_available
offerings.offering.create_forbidden
```

#### Transaction Boundary

The new Offering and its Outbox records are committed atomically.

External references are validated before the local transaction is committed.

If the source module changes state concurrently, the system must use an explicit consistency strategy. A local transaction cannot provide distributed ACID consistency across module databases.

---

### 7.2 Update Course Offering

**Command:** `UpdateCourseOfferingCommand`

#### Allowed Changes

Subject to lifecycle policy:

- Name.
- Description.
- Delivery instructions.
- Eligible delivery configuration.
- Operational dates.
- Capacity configuration.

#### Immutable Identity

The following cannot be changed:

- AcademyId.
- BranchId.
- CourseId.
- CourseVersionId.

A different Branch or Course Version requires a new Offering.

#### Workflow

1. Load the Offering aggregate.
2. Authorize `offerings.offering.update`.
3. Validate the current lifecycle state.
4. Validate proposed changes against the aggregate.
5. Coordinate external checks where required.
6. Apply the changes.
7. Persist changes and domain events.
8. Persist relevant Outbox records.
9. Return `Result`.

Published Offering changes must preserve audit history.

---

### 7.3 Schedule Course Offering

**Command:** `ScheduleCourseOfferingCommand`

#### Preconditions

- Offering exists.
- Offering is in Draft.
- Required delivery configuration exists.
- Start date is valid.
- End date is later than start date.
- Required branch and delivery constraints are satisfied.

#### Workflow

1. Load the Offering.
2. Authorize `offerings.offering.schedule`.
3. Validate the requested schedule.
4. Check relevant scheduling constraints.
5. Invoke the aggregate transition.
6. Persist changes and events.
7. Return `Result`.

#### Expected Failures

```text
offerings.offering.not_found
offerings.offering.invalid_lifecycle_transition
offerings.schedule.invalid_time_range
offerings.schedule.resource_conflict
```

---

### 7.4 Publish Course Offering

**Command:** `PublishCourseOfferingCommand`

#### Preconditions

1. Offering is Scheduled.
2. Required Offering configuration is complete.
3. Its Course Version remains a valid historical reference.
4. The Offering satisfies Academy publication policy.
5. The caller is authorized.

#### Workflow

1. Load the Offering.
2. Authorize `offerings.offering.publish`.
3. Validate publication requirements.
4. Invoke the aggregate publication operation.
5. Persist the new state.
6. Dispatch domain events.
7. Persist integration events through the Outbox.
8. Return `Result`.

Publishing does not automatically enroll learners.

Enrollment independently determines whether enrollment is open and who is eligible.

---

### 7.5 Activate Course Offering

**Command:** `ActivateCourseOfferingCommand`

Activation requires coordination between the Offering and Cohort aggregates.

#### Preconditions

1. Offering is Published.
2. At least one eligible Cohort exists for cohort-based delivery.
3. The Offering's delivery dates and configuration permit activation.
4. Required operational checks have passed.
5. Caller is authorized.

#### Workflow

1. Load the Offering aggregate.
2. Authorize `offerings.offering.activate`.
3. Retrieve eligible Cohorts belonging to the Offering.
4. Verify at least one Cohort is ready for activation.
5. Verify Cohorts reference the same Offering.
6. Verify required scheduling configuration.
7. Begin the local Unit of Work.
8. Invoke the Offering activation operation.
9. Persist the Offering.
10. Dispatch domain events.
11. Persist relevant Outbox records.
12. Commit the transaction.
13. Return `Result`.

The Offering aggregate cannot independently verify the complete state of Cohort aggregates.

The Application layer coordinates this cross-aggregate invariant.

#### Concurrency

The workflow must protect against concurrent operations that could invalidate the activation preconditions.

If the number or state of eligible Cohorts changes during activation, the operation must either use a suitable transactional consistency mechanism or fail and be retried.

---

### 7.6 Complete Course Offering

**Command:** `CompleteCourseOfferingCommand`

#### Preconditions

- Offering is Active.
- Its delivery period has ended or an authorized completion condition is satisfied.
- Required completion checks have passed.

#### Workflow

1. Load the Offering.
2. Authorize `offerings.offering.complete`.
3. Validate completion conditions.
4. Execute the aggregate transition.
5. Persist the state and events.
6. Publish the relevant integration event through the Outbox.
7. Return `Result`.

Completion does not itself finalize learner grades, certificates, or enrollment records.

Those remain owned by their respective modules.

---

### 7.7 Cancel Course Offering

**Command:** `CancelCourseOfferingCommand`

#### Preconditions

- Offering exists.
- Offering is in a cancellable state.
- Caller has cancellation permission.
- Required cancellation reason is supplied.

#### Workflow

1. Load the Offering.
2. Authorize `offerings.offering.cancel`.
3. Validate cancellation eligibility.
4. Execute the aggregate cancellation operation.
5. Record the cancellation reason and actor.
6. Persist the aggregate.
7. Dispatch domain events.
8. Persist an Offering cancellation integration event through the Outbox.
9. Commit.
10. Return `Result`.

Enrollment consumes the cancellation event and handles affected enrollments according to its own policies.

Offerings must not directly modify enrollment records.

---

## 8. Cohort Workflows

### 8.1 Create Cohort

**Command:** `CreateCohortCommand`

#### Preconditions

1. Parent Offering exists.
2. Parent Offering permits Cohort creation.
3. Caller has permission within the Offering's Branch scope.
4. Cohort code is unique within the Offering.

#### Workflow

1. Load the Offering.
2. Authorize `offerings.cohort.create`.
3. Verify the Offering is not Cancelled or Completed.
4. Validate the Cohort details.
5. Create the Cohort aggregate with Draft state.
6. Persist the Cohort and relevant events.
7. Return `Result<CohortDto>`.

The Cohort references the Offering by ID.

It does not copy or own the Course Version.

---

### 8.2 Update Cohort

**Command:** `UpdateCohortCommand`

#### Workflow

1. Load the Cohort.
2. Authorize `offerings.cohort.update`.
3. Validate lifecycle eligibility.
4. Apply permitted detail changes.
5. Preserve historical information.
6. Persist changes and events.
7. Return `Result`.

A Cohort cannot change its parent Offering.

---

### 8.3 Configure Cohort Schedule

**Command:** `ConfigureCohortScheduleCommand`

#### Preconditions

- Cohort exists.
- Cohort is in an eligible lifecycle state.
- Time zone identifier is valid.
- Schedule boundaries are valid.
- Proposed sessions satisfy basic time constraints.

#### Workflow

1. Load the Cohort.
2. Authorize `offerings.cohort.schedule`.
3. Validate the schedule and time zone.
4. Resolve local scheduling values into UTC instants where applicable.
5. Check instructor and resource conflicts using available contracts.
6. Update the Cohort schedule.
7. Persist changes and events.
8. Return `Result`.

Recurring schedules must preserve their local time-zone meaning when daylight-saving rules apply.

---

### 8.4 Create Scheduled Session

**Command:** `CreateScheduledSessionCommand`

#### Workflow

1. Load the Cohort.
2. Authorize the relevant scheduling permission.
3. Validate the session time range.
4. Validate delivery-mode requirements.
5. Check applicable scheduling conflicts.
6. Create the ScheduledSession child entity.
7. Persist the Cohort aggregate.
8. Persist relevant Outbox records.
9. Return `Result<ScheduledSessionDto>`.

A session cannot be created independently of its Cohort.

---

### 8.5 Publish Cohort

**Command:** `PublishCohortCommand`

#### Preconditions

- Cohort is Scheduled.
- Required schedule is configured.
- Required delivery details exist.
- Parent Offering permits publication.

#### Workflow

1. Load the Cohort.
2. Load or validate the parent Offering.
3. Authorize publication.
4. Validate Cohort readiness.
5. Validate parent Offering eligibility.
6. Publish the Cohort.
7. Persist the Cohort and events.
8. Return `Result`.

---

### 8.6 Activate Cohort

**Command:** `ActivateCohortCommand`

#### Preconditions

- Cohort is Published.
- Parent Offering is eligible for delivery.
- Cohort schedule and delivery requirements are satisfied.

#### Workflow

1. Load the Cohort.
2. Load the parent Offering.
3. Authorize activation.
4. Verify parent Offering state.
5. Verify Cohort readiness.
6. Execute the Cohort activation operation.
7. Persist changes and events.
8. Publish relevant integration events through the Outbox.
9. Return `Result`.

The Cohort cannot become Active while its parent Offering is in an incompatible state.

---

### 8.7 Complete Cohort

**Command:** `CompleteCohortCommand`

#### Workflow

1. Load the Cohort.
2. Authorize completion.
3. Verify Cohort is Active.
4. Verify completion conditions.
5. Execute the aggregate transition.
6. Persist changes and events.
7. Publish relevant integration events.
8. Return `Result`.

Completing a Cohort does not automatically complete its parent Offering.

---

### 8.8 Cancel Cohort

**Command:** `CancelCohortCommand`

#### Workflow

1. Load the Cohort.
2. Authorize cancellation.
3. Validate the current state.
4. Require a cancellation reason.
5. Execute the aggregate transition.
6. Persist changes and events.
7. Publish the Cohort cancellation event through the Outbox.
8. Return `Result`.

Enrollment handles the consequences for its learner records.

---

## 9. Instructor Assignment Workflows

### 9.1 Assign Offering Instructor

**Command:** `AssignOfferingInstructorCommand`

#### Preconditions

1. Offering exists.
2. Instructor exists.
3. Instructor belongs to the same Academy.
4. Instructor is eligible for assignment.
5. Assignment does not violate duplicate or overlapping assignment rules.
6. Caller is authorized.

#### Workflow

1. Load the Offering.
2. Authorize `offerings.instructor.assign`.
3. Retrieve instructor eligibility from People.
4. Validate the assignment period.
5. Check existing assignments.
6. Add the assignment child entity.
7. Persist the aggregate.
8. Dispatch domain events.
9. Return `Result`.

The assignment is an Offering-level default for its Cohorts.

---

### 9.2 Remove Offering Instructor

**Command:** `RemoveOfferingInstructorCommand`

#### Workflow

1. Load the Offering.
2. Authorize `offerings.instructor.remove`.
3. Locate the assignment.
4. Validate that removal is permitted.
5. End or deactivate the assignment without deleting its history.
6. Persist changes and events.
7. Return `Result`.

Existing academic records remain unchanged.

---

### 9.3 Assign Cohort Instructor

**Command:** `AssignCohortInstructorCommand`

#### Supported Assignment Modes

- Additional: Adds an instructor to the inherited Offering team.
- Override: Explicitly replaces a specified Offering-level assignment for this Cohort.

An override must identify the assignment being superseded.

#### Workflow

1. Load the Cohort.
2. Load the parent Offering when required.
3. Authorize the assignment.
4. Validate instructor eligibility.
5. Validate assignment mode.
6. Validate the referenced Offering assignment for an override.
7. Check overlapping assignment conflicts.
8. Add the Cohort assignment.
9. Persist changes and events.
10. Return `Result`.

---

### 9.4 Calculate Effective Cohort Instructors

**Query:** `GetEffectiveCohortInstructorsQuery`

The effective team is calculated from:

1. Applicable Offering-level default assignments.
2. Cohort-specific additional assignments.
3. Explicit overrides that supersede identified Offering assignments.

This is a query concern.

It must not mutate either aggregate.

The query returns an `EffectiveCohortInstructorDto` collection.

---

## 10. Capacity Workflows

### 10.1 Set Offering Capacity

**Command:** `SetOfferingCapacityCommand`

#### Workflow

1. Load the Offering.
2. Authorize `offerings.capacity.manage`.
3. Validate the proposed positive capacity.
4. Retrieve relevant Cohort capacity configuration.
5. Validate that combined Cohort allocations do not exceed the proposed Offering ceiling.
6. Obtain relevant enrollment information through the Enrollment contract.
7. Reject a reduction that would invalidate existing enrollment commitments.
8. Apply the capacity change.
9. Persist changes and events.
10. Return `Result`.

The Enrollment module remains authoritative for actual seat allocation.

### 10.2 Set Cohort Capacity

**Command:** `SetCohortCapacityCommand`

#### Workflow

1. Load the Cohort.
2. Load the parent Offering.
3. Authorize capacity management.
4. Validate the proposed capacity.
5. Verify it does not exceed the Offering ceiling.
6. Retrieve current enrollment information.
7. Reject a reduction that would invalidate existing enrollment commitments.
8. Apply the change.
9. Persist changes and events.
10. Return `Result`.

### 10.3 Capacity Concurrency

A capacity update and a concurrent enrollment operation must not silently violate the configured limits.

Enrollment owns atomic seat allocation.

The cross-module contract must support a reliable capacity-change validation or coordination mechanism.

A read-only enrollment count alone is insufficient as a permanent guarantee against concurrent enrollment.

Where strict coordination is required, the design must introduce a reservation or capacity-change protocol rather than pretending separate module transactions are atomic.

---

## 11. Query Workflows

Queries use read DTOs and do not expose domain aggregates.

Representative queries:

| Query | Purpose |
|---|---|
| GetBranchCourseAvailabilityQuery | Retrieve availability details |
| GetAvailableCoursesByBranchQuery | List available Courses for a Branch |
| GetCourseOfferingByIdQuery | Retrieve Offering details |
| GetCourseOfferingsByBranchQuery | List Offerings within a Branch |
| GetCourseOfferingsByCourseQuery | List delivery instances for a Course |
| GetCohortByIdQuery | Retrieve Cohort details |
| GetCohortsByOfferingQuery | List Cohorts within an Offering |
| GetCohortScheduleQuery | Retrieve schedule and sessions |
| GetEffectiveCohortInstructorsQuery | Resolve effective instructors |
| GetOfferingCapacitySummaryQuery | Retrieve configured capacity information |

### Query Rules

1. Queries must enforce the appropriate read authorization.
2. Queries must enforce Academy and Branch data boundaries.
3. Query results must use explicit DTOs.
4. List queries must support pagination where appropriate.
5. No query returns EF Core entities or domain aggregates.
6. No query modifies domain state.
7. Query performance may use projections and read-optimized database access.
8. Query results must not expose internal authorization data or credentials.

All query handlers return `Result<T>` or `Result<PagedResult<T>>`.

---

## 12. Transaction and Unit of Work Strategy

### 12.1 Single-Aggregate Operations

Examples:

- Approve availability.
- Suspend availability.
- Update Offering details.
- Assign Offering instructor.
- Update Cohort details.
- Cancel a Cohort.

Each operation uses one local transaction or Unit of Work as required by the persistence implementation.

### 12.2 Multi-Aggregate Operations

Examples:

- Activating an Offering after validating Cohorts.
- Updating Offering capacity after validating Cohort capacities.
- Coordinating changes that affect more than one Cohort.

These operations require explicit Application-layer coordination.

The Unit of Work must cover the local aggregate changes and Outbox records that require atomic persistence.

### 12.3 Cross-Module Operations

A workflow that reads Catalog, Tenancy, People, or Enrollment data cannot assume a distributed ACID transaction.

The module must use:

- Explicit module contracts.
- Local transactions.
- Outbox and Inbox messaging.
- Idempotent handlers.
- Retry and reconciliation mechanisms.
- Concurrency controls where required.

A remote module failure must be represented according to the shared Result and integration error conventions.

### 12.4 Domain Event Dispatch

The shared transaction and domain-event standard governs the exact order.

The intended lifecycle is:

1. Load aggregates.
2. Execute use-case operations.
3. Collect domain events.
4. Dispatch internal domain handlers.
5. Translate relevant facts into integration events.
6. Persist aggregate changes and Outbox messages atomically.
7. Commit.
8. Dispatch integration events asynchronously.

Internal handlers must not perform external side effects.

If an internal handler fails, the local transaction must roll back.

---

## 13. Authorization and Pipeline Behaviors

Authorization is enforced through the shared Application pipeline and scoped authorization model.

Representative permissions include:

```text
offerings.availability.request
offerings.availability.approve
offerings.availability.suspend
offerings.availability.restore

offerings.offering.create
offerings.offering.view
offerings.offering.update
offerings.offering.schedule
offerings.offering.publish
offerings.offering.activate
offerings.offering.complete
offerings.offering.cancel

offerings.cohort.create
offerings.cohort.view
offerings.cohort.update
offerings.cohort.schedule
offerings.cohort.publish
offerings.cohort.activate
offerings.cohort.complete
offerings.cohort.cancel

offerings.instructor.assign
offerings.instructor.remove

offerings.capacity.view
offerings.capacity.manage
```

The pipeline is responsible for:

- Authentication context availability.
- Scoped authorization.
- Validation behavior.
- Correlation and tracing.
- Performance monitoring.
- Transaction coordination.

The Application handler remains responsible for business workflow orchestration.

The domain aggregate remains responsible for domain invariants.

These responsibilities must not be duplicated across layers.

---

## 14. Idempotency and Concurrency

### 14.1 Idempotency

Operations that may be retried after network failures or message redelivery must have explicit idempotency behavior.

Examples:

- Creating an Offering from a retried client request.
- Processing an external lifecycle notification.
- Publishing integration events.
- Handling Enrollment notifications.

Idempotency keys and Inbox message IDs must follow the shared engineering standards.

A duplicate request must not create duplicate business records.

### 14.2 Optimistic Concurrency

Aggregate updates must detect concurrent modifications.

At minimum, concurrency-sensitive aggregates include:

- BranchCourseAvailability.
- CourseOffering.
- Cohort.

Concurrency conflicts should be returned as standardized Conflict Results when they represent an expected business-level race.

### 14.3 Uniqueness

The persistence layer must enforce critical uniqueness constraints, including:

- One availability record per Branch and Course.
- Unique Cohort code within an Offering.
- Unique idempotency keys within their defined scope.

Application validation improves usability but does not replace database constraints.

---

## 15. Background Workflows

The module may require background operations for:

- Processing scheduled lifecycle transitions.
- Publishing pending integration events.
- Retrying failed Outbox deliveries.
- Reconciling external reference changes.
- Detecting scheduling inconsistencies.
- Producing operational notifications through Communication.

Background workers must invoke Application use cases or dedicated Application services.

They must use an explicit System or Service ActorReference.

They must not bypass aggregate invariants or directly manipulate persistence entities.

---

## 16. Integration Event Publication

Candidate integration events:

```text
BranchCourseAvailabilityApprovedIntegrationEvent
BranchCourseAvailabilitySuspendedIntegrationEvent

CourseOfferingCreatedIntegrationEvent
CourseOfferingPublishedIntegrationEvent
CourseOfferingActivatedIntegrationEvent
CourseOfferingCompletedIntegrationEvent
CourseOfferingCancelledIntegrationEvent

CohortCreatedIntegrationEvent
CohortPublishedIntegrationEvent
CohortActivatedIntegrationEvent
CohortCompletedIntegrationEvent
CohortCancelledIntegrationEvent
```

Integration events are explicit cross-module contracts.

They must not simply expose internal domain event classes.

Event payloads should contain:

- Event ID.
- OccurredAtUtc.
- AcademyId.
- Relevant aggregate ID.
- Relevant Course, Branch, or Offering identifiers.
- Event schema/version.
- Minimal information required by consumers.

Consumers must be idempotent and must not assume delivery occurs exactly once.

The Outbox/Inbox standard governs delivery and consumption.

---

## 17. Error Handling

Expected business outcomes are returned using the shared Result contract.

Examples:

| Situation | Result classification |
|---|---|
| Missing Offering | NotFound |
| Course unavailable in Branch | Conflict |
| Course Version not published | Conflict |
| Invalid lifecycle transition | Conflict |
| Missing permission | Forbidden |
| Invalid input | Validation |
| Invalid schedule | Validation |
| Concurrency conflict | Conflict |
| External dependency temporarily unavailable | Failure or a dedicated dependency error classification |

Authentication failures before the Application layer are handled by the authentication infrastructure.

Unexpected exceptions are handled centrally and mapped to safe Problem Details or the standardized API error envelope.

Internal stack traces and sensitive implementation details must not be returned to clients.

---

## 18. Testing Requirements

Every workflow must have tests appropriate to its responsibility.

### 18.1 Domain Unit Tests

Test:

- Lifecycle transitions.
- Invalid transitions.
- Aggregate invariants.
- Immutable Offering identity.
- Course Version binding.
- Capacity constraints.
- Schedule validation.
- Instructor assignment rules.
- Cohort parent ownership.
- Domain event generation.

### 18.2 Application Tests

Test:

- Successful use-case orchestration.
- External contract failures.
- Authorization rejection.
- Missing aggregate behavior.
- Multi-aggregate coordination.
- Result error codes.
- Transaction behavior.
- Idempotent request handling.
- Event publication intent.

### 18.3 Infrastructure Integration Tests

Test:

- EF Core aggregate persistence.
- Strongly typed ID conversions.
- Database uniqueness constraints.
- Optimistic concurrency.
- Outbox atomicity.
- Transaction rollback.
- Inbox deduplication.
- Query projections.
- Pagination.

### 18.4 Cross-Module Contract Tests

Test:

- Catalog Course and Course Version contracts.
- Branch ownership validation.
- Instructor eligibility contracts.
- Enrollment capacity coordination.
- Offering and Cohort lifecycle integration events.

### 18.5 Critical Scenarios

The following scenarios must be explicitly covered:

1. An Offering cannot be created from an unpublished Course Version.
2. An Offering cannot be created for a Branch where the Course is unavailable.
3. An Offering cannot change its Course Version.
4. An Offering cannot change its Branch.
5. An Offering cannot activate without an eligible Cohort in cohort-based delivery.
6. A Cohort cannot activate if its parent Offering is ineligible.
7. A Cohort cannot exceed the Offering capacity ceiling.
8. Concurrent requests cannot create duplicate availability records.
9. Concurrent capacity updates cannot silently violate constraints.
10. Cancellation publishes a durable event without directly changing Enrollment records.
11. Duplicate integration messages do not repeat business effects.
12. Internal domain handler failure prevents the transaction from committing.

---

## 19. Implementation Boundaries

The following rules are mandatory:

- Every Application command and query returns the shared Result contract.
- Commands coordinate domain changes.
- Queries return DTOs.
- Aggregates enforce their own invariants.
- Application workflows coordinate multiple aggregates.
- Infrastructure implements repositories and persistence.
- Presentation owns HTTP contracts and response mapping.
- No cross-module repository access.
- No direct database-table access across modules.
- No direct external side effects inside domain handlers.
- No enrollment ownership inside Offerings.
- No duplicate People or Catalog domain models.
- No HTTP or EF Core dependencies inside Domain.
- No raw domain entities in API responses.

---

## 20. Open Implementation Decisions

The following details must be resolved in the relevant technical architecture documents before implementation:

1. Exact Unit of Work abstraction and transaction lifecycle.
2. Domain event dispatcher implementation.
3. Outbox and Inbox schemas.
4. Message retry and dead-letter policy.
5. Exact idempotency key scope and retention.
6. Offering and Cohort concurrency token strategy.
7. Read model and query projection implementation.
8. Capacity-change coordination protocol with Enrollment.
9. Scheduling conflict integration strategy.
10. Background worker hosting and scheduling.
11. Exact integration event schema and versioning policy.

These are implementation-level decisions and must align with the global BuildingBlocks standards.

---

## 21. Status

**Status:** Initial Application Workflow Specification

This document defines the Application-layer responsibilities and workflow orchestration for Course Offerings & Delivery.

The next documents will establish:

- Offerings Authorization Model.
- Offerings Integration Contracts.
- Offerings Persistence and Consistency.
- Offerings Testing Strategy.

Implementation must preserve the ownership boundaries and transaction guarantees established here.
