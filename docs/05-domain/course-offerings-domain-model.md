# Course Offerings & Delivery — Domain Model

**Document ID:** COH-DOM-OFFERINGS  
**Version:** 0.1  
**Status:** Initial Domain Model  
**Bounded Context:** Course Offerings & Delivery  
**Product:** Cohesio  
**Related Requirements:** Course Offerings & Delivery SRS v0.1  
**Architecture:** Modular Monolith, Domain-Driven Design

---

## 1. Purpose

This document defines the domain model of the Course Offerings & Delivery module.

It establishes:

- Aggregate boundaries and ownership.
- Domain entities and value objects.
- Relationships between Offerings, Cohorts, and Branch Course Availability.
- Lifecycle rules and invariants.
- Scheduling and instructor assignment models.
- Capacity configuration boundaries.
- Domain events and integration boundaries.
- Dependencies on other bounded contexts.

The purpose is to ensure that the module represents the actual delivery of published courses without taking ownership of course authoring, learner enrollment, or academic records.

---

## 2. Domain Responsibilities

The Offerings module owns the operational organization and delivery configuration of courses within an Academy.

Its responsibilities include:

1. Managing which Academy courses are available to individual Branches.
2. Creating concrete Course Offerings from published Course Versions.
3. Associating each Offering with exactly one Branch.
4. Organizing Offerings into Cohorts.
5. Configuring delivery modes and schedules.
6. Assigning instructors to Offerings and Cohorts.
7. Defining Offering-level and Cohort-level capacity limits.
8. Managing Offering and Cohort lifecycle transitions.
9. Publishing lifecycle events for other modules.

The module does not own:

- Course definitions or Course Versions.
- Course content, lessons, or learning materials.
- People, accounts, profiles, or credentials.
- Learner enrollment or Cohort membership.
- Seat allocation or enrollment concurrency.
- Attendance records.
- Assignments, submissions, assessments, or grades.
- Communication messages or meeting infrastructure.
- Subscription and billing policies.

These responsibilities belong to their respective bounded contexts.

---

## 3. Domain Concepts

### 3.1 Branch Course Availability

Represents the authorization and operational availability of a Course within a specific Branch.

It answers:

> Is this Academy-owned Course permitted to be offered by this Branch?

It does not represent an actual delivery instance.

A Branch may have an Available Course without having any Course Offering for it.

### 3.2 Course Offering

Represents a concrete delivery instance of a specific published Course Version within one Branch.

It answers:

> When, where, and under what delivery configuration is this Course Version being delivered?

An Offering references an exact published Course Version. It never follows a Course's current published version automatically.

### 3.3 Cohort

Represents a group-based delivery unit inside a Course Offering.

It answers:

> How is this Offering organized into separately scheduled and configured learner groups?

An Offering may contain multiple Cohorts.

Cohort membership is not managed by this module.

---

## 4. Aggregate Boundaries

The module contains three independent Aggregate Roots.

| Aggregate Root | Responsibility |
|---|---|
| BranchCourseAvailability | Course availability within a Branch |
| CourseOffering | Concrete course delivery configuration |
| Cohort | Group-specific delivery configuration |

These are separate aggregates because they have different lifecycles, consistency requirements, and responsibilities.

### 4.1 Aggregate Relationships

```text
Academy
  |
  +-- Catalog
  |     |
  |     +-- Course
  |           |
  |           +-- Published CourseVersion
  |
  +-- Branch
        |
        +-- BranchCourseAvailability
        |       |
        |       +-- CourseId
        |       +-- BranchId
        |
        +-- CourseOffering
                |
                +-- CourseId
                +-- CourseVersionId
                +-- BranchId
                |
                +-- OfferingInstructorAssignment
                |
                +-- Cohort
                        |
                        +-- CohortInstructorAssignment
                        |
                        +-- ScheduledSession
```

The diagram describes logical relationships, not direct object references between aggregate instances.

Aggregates reference other aggregates through their identifiers.

### 4.2 Cross-Aggregate Consistency

The following are separate aggregate boundaries:

- BranchCourseAvailability and CourseOffering.
- CourseOffering and Cohort.
- CourseOffering and its referenced Catalog Course Version.

Application workflows coordinate operations that span multiple aggregates.

The module must not introduce direct aggregate object navigation or unrestricted mutation across aggregate boundaries.

---

## 5. Strongly Typed Identifiers

All domain identifiers are Guid-backed strongly typed IDs.

Examples:

```csharp
public readonly record struct BranchCourseAvailabilityId(Guid Value);

public readonly record struct CourseOfferingId(Guid Value);

public readonly record struct CohortId(Guid Value);

public readonly record struct ScheduledSessionId(Guid Value);

public readonly record struct OfferingInstructorAssignmentId(Guid Value);

public readonly record struct CohortInstructorAssignmentId(Guid Value);
```

External identifiers are also strongly typed:

```csharp
public readonly record struct AcademyId(Guid Value);

public readonly record struct BranchId(Guid Value);

public readonly record struct CourseId(Guid Value);

public readonly record struct CourseVersionId(Guid Value);

public readonly record struct PersonId(Guid Value);

public readonly record struct InstructorId(Guid Value);
```

These examples illustrate the domain types. Their concrete implementation must follow the shared Entity, Aggregate Root, and Strongly Typed ID standard.

Identifiers must not be interchangeable merely because they share the same underlying Guid representation.

---

## 6. Branch Course Availability Aggregate

### 6.1 Purpose

`BranchCourseAvailability` represents the availability of an Academy-owned Course within a particular Branch.

It separates Academy-wide Catalog ownership from Branch-level delivery authorization.

### 6.2 Identity

```text
BranchCourseAvailabilityId
AcademyId
BranchId
CourseId
```

The aggregate references the Course and Branch by identifier.

It does not own either resource.

### 6.3 Lifecycle

Initial lifecycle states:

```text
PendingApproval
Available
Suspended
Unavailable
```

#### PendingApproval

The Branch Course relationship has been requested but has not yet been approved.

This state is used when the Academy's availability policy requires approval.

#### Available

The Course is authorized for use in the Branch.

A Course Offering may be created subject to the remaining Offering rules.

#### Suspended

The Course remains associated with the Branch but cannot be used to create new Offerings while suspended.

Existing Offerings are not automatically cancelled.

#### Unavailable

The Course is no longer available for new delivery in the Branch.

Historical Offerings remain preserved.

### 6.4 Approval Policy

Approval requirements are determined by Academy policy.

Two supported policy modes:

- Automatic approval.
- Mandatory approval by an authorized Academy administrator.

The domain model must not assume that every Academy requires manual approval.

A Branch Manager may request Course availability but cannot approve a request unless explicitly authorized by the applicable policy.

### 6.5 Invariants

1. A Branch Course Availability belongs to exactly one Academy and one Branch.
2. Its Course must belong to the same Academy.
3. Only one availability record may exist for a given `(BranchId, CourseId)` pair.
4. Only an authorized actor may approve, suspend, restore, or withdraw availability.
5. An Offering cannot be created unless the Course is currently Available for its Branch.
6. Suspending availability does not automatically cancel existing Offerings.
7. Unavailability does not delete historical availability or delivery records.
8. Availability does not imply that an Offering exists.
9. Availability does not imply that a Course Version is published.

### 6.6 Aggregate Operations

Representative domain operations:

```text
RequestAvailability
ApproveAvailability
MakeAutomaticallyAvailable
SuspendAvailability
RestoreAvailability
WithdrawAvailability
```

The Application layer determines whether an actor may invoke an operation.

The aggregate enforces its own lifecycle invariants.

### 6.7 Domain Events

Candidate events:

```text
BranchCourseAvailabilityRequested
BranchCourseAvailabilityApproved
BranchCourseAvailabilitySuspended
BranchCourseAvailabilityRestored
BranchCourseAvailabilityWithdrawn
```

Events should be emitted only when the corresponding domain transition succeeds.

---

## 7. Course Offering Aggregate

### 7.1 Purpose

`CourseOffering` represents a concrete instance of delivering a published Course Version within a Branch.

It owns the primary delivery configuration and lifecycle.

### 7.2 Identity and References

```text
CourseOfferingId
AcademyId
BranchId
CourseId
CourseVersionId
```

The aggregate references:

- One Academy.
- Exactly one Branch.
- One Catalog Course.
- Exactly one published Course Version.

These references are identifiers, not direct references to foreign aggregate objects.

### 7.3 Offering Properties

The aggregate may contain:

| Property | Description |
|---|---|
| Name | Operational name of the Offering |
| Description | Optional delivery description |
| DeliveryMode | Online, InPerson, or Hybrid |
| StartDate | Planned delivery start |
| EndDate | Planned delivery end |
| CapacityLimit | Optional Offering-wide maximum |
| LifecycleStatus | Current Offering lifecycle |
| CourseId | Referenced Catalog Course |
| CourseVersionId | Exact published version |
| BranchId | Owning Branch |

Additional operational properties may be introduced when required by approved requirements.

### 7.4 Course Version Binding

An Offering must reference one exact published Course Version.

The reference is immutable after creation.

If the Catalog publishes a newer Course Version:

- Existing Offerings retain their original version.
- Existing Cohorts continue using their Offering's version.
- New Offerings may reference the newer published version.
- No Offering is silently upgraded.

If the intended delivery content must change, a new Offering is created.

This preserves the historical meaning of the delivery instance.

### 7.5 Branch Ownership

An Offering belongs to exactly one Branch.

It cannot be transferred to another Branch after creation.

A different Branch requires a separate Offering, even if it delivers the same Course Version.

This prevents ambiguity in:

- Branch authorization.
- Scheduling.
- Instructor responsibility.
- Reporting.
- Enrollment eligibility.
- Historical ownership.

### 7.6 Offering Lifecycle

Initial lifecycle:

```text
Draft
  |
  v
Scheduled
  |
  v
Published
  |
  v
Active
  |
  v
Completed
```

Cancellation may occur from eligible non-terminal states.

```text
Draft ---------> Cancelled
Scheduled -----> Cancelled
Published -----> Cancelled
Active --------> Cancelled
```

#### Draft

The Offering is being configured.

It is not available for normal learner enrollment.

#### Scheduled

The Offering has sufficient operational configuration and a planned delivery period.

It is not necessarily visible to learners.

#### Published

The Offering has been made available for its intended audience.

Enrollment eligibility is still determined by the Enrollment module.

#### Active

The Offering has entered actual delivery.

For cohort-based delivery, at least one eligible Cohort must be ready before activation.

#### Completed

Delivery has been formally completed.

Historical records remain available.

#### Cancelled

The Offering has been cancelled.

It cannot return to an operational state through an ordinary lifecycle transition.

A replacement requires a new Offering.

### 7.7 Lifecycle Invariants

1. An Offering must reference an existing Academy, Branch, Course, and published Course Version.
2. The Branch and Course must belong to the same Academy.
3. The Course Version must belong to the referenced Course.
4. The Course must be available in the selected Branch when the Offering is created.
5. The Course must not be archived when a new Offering is created.
6. The referenced Course Version must be Published when the Offering is created.
7. The Course Version reference cannot be changed after creation.
8. The Branch reference cannot be changed after creation.
9. The Offering cannot be Published without the required delivery configuration.
10. The Offering cannot become Active in cohort-based delivery without at least one eligible Cohort.
11. A Cancelled or Completed Offering cannot be reactivated through ordinary lifecycle operations.
12. Archiving or suspending the underlying Course or Branch does not erase the Offering's historical identity.
13. Existing Offerings retain their Course Version even when Catalog publishes a newer version.

The Application layer coordinates validation of external references and the state of other aggregates.

### 7.8 Offerings Without Cohorts

An Offering may exist without Cohorts.

This supports initial configuration and delivery models that do not immediately require group organization.

However, cohort-based delivery cannot become Active until at least one eligible Cohort is ready.

The delivery model must explicitly determine whether Cohorts are required for a particular Offering.

The initial implementation should use the Cohort-based model described in this document. A non-cohort delivery model requires an explicit future domain extension rather than silently bypassing Cohort requirements.

---

## 8. Offering Instructor Assignments

### 8.1 Purpose

An Offering may have instructors assigned at the Offering level.

These assignments establish the default instructional team for the Offering.

### 8.2 Entity

`OfferingInstructorAssignment` is a child entity owned by `CourseOffering`.

It is not an independent Aggregate Root.

Representative properties:

```text
OfferingInstructorAssignmentId
InstructorId
AssignmentRole
EffectiveFromUtc
EffectiveToUtc
AssignmentStatus
AssignedBy
CreatedAtUtc
ModifiedAtUtc
```

The instructor reference resolves to a People-owned instructor identity or profile according to the Academy's People contract.

The Offering does not own the Instructor Profile.

### 8.3 Assignment Rules

1. Only an authorized actor may assign or remove instructors.
2. The referenced instructor must be eligible for the Academy and Offering.
3. An assignment has an effective period.
4. The same instructor must not have duplicate overlapping assignments for the same role and scope.
5. Historical assignments must be retained.
6. Removing an assignment must not delete historical teaching or academic records.
7. Instructor account status and profile lifecycle remain People/IAM responsibilities.

### 8.4 Default Assignment Semantics

Offering-level assignments are defaults for its Cohorts.

A Cohort may:

- Inherit the Offering's default instructor assignments.
- Add Cohort-specific instructors.
- Explicitly replace a default assignment for that Cohort.

An override must be explicit and traceable to the Offering assignment it replaces.

The system must not infer replacement merely because a Cohort has its own instructor assignment.

The effective instructor team is calculated from:

1. Applicable Offering-level defaults.
2. Cohort-specific additional assignments.
3. Explicit Cohort-level overrides.

The Application layer resolves the effective team for queries and authorization decisions.

---

## 9. Cohort Aggregate

### 9.1 Purpose

`Cohort` represents a separately organized learner group within one Course Offering.

A Cohort provides its own scheduling, capacity, and instructor configuration.

It does not manage its members.

### 9.2 Identity and References

```text
CohortId
AcademyId
CourseOfferingId
```

The Cohort references its parent Offering by identifier.

It does not own or duplicate the Offering's Course Version.

The Course Version is resolved through the parent Offering.

### 9.3 Cohort Properties

Representative properties:

| Property | Description |
|---|---|
| Name | Cohort display name |
| Code | Unique operational code within the Offering |
| Description | Optional description |
| CapacityLimit | Optional Cohort-level capacity |
| LifecycleStatus | Current Cohort lifecycle |
| Schedule | Cohort scheduling configuration |
| InstructorAssignments | Cohort-specific assignments |

### 9.4 Cohort Lifecycle

Initial lifecycle:

```text
Draft
  |
  v
Scheduled
  |
  v
Published
  |
  v
Active
  |
  v
Completed
```

Cancellation is supported from eligible non-terminal states.

#### Draft

The Cohort is being configured.

#### Scheduled

Its schedule and required delivery configuration have been established.

#### Published

The Cohort is available for its intended operational audience.

#### Active

The Cohort has entered delivery.

#### Completed

The Cohort has finished delivery.

#### Cancelled

The Cohort has been cancelled and cannot be reactivated through ordinary transitions.

### 9.5 Cohort Invariants

1. A Cohort belongs to exactly one Offering.
2. A Cohort cannot exist independently of an Offering.
3. A Cohort cannot change its parent Offering.
4. Cohort codes must be unique within their Offering.
5. A Cohort must satisfy its required scheduling configuration before publication.
6. A Cohort cannot become Active if its parent Offering is not eligible for delivery.
7. A Cohort cannot be reactivated after cancellation through ordinary transitions.
8. A Cohort cannot independently change the Course Version used for delivery.
9. Cohort membership is not owned or stored by this aggregate.
10. Historical instructor assignments and scheduled sessions must be preserved.

### 9.6 Cohort Operations

Representative operations:

```text
CreateCohort
UpdateCohortDetails
ConfigureSchedule
AssignInstructor
RemoveInstructor
SetCapacity
ScheduleCohort
PublishCohort
ActivateCohort
CompleteCohort
CancelCohort
```

The aggregate enforces its own invariants.

The Application layer coordinates parent Offering eligibility and other external requirements.

---

## 10. Scheduling Model

### 10.1 Scheduling Ownership

Cohort scheduling is owned by the Cohort aggregate.

The Offering may define broad delivery dates, but individual scheduled sessions belong to their Cohort.

### 10.2 Cohort Schedule

`CohortSchedule` is a value object representing the scheduling configuration of a Cohort.

It may contain:

```text
TimeZoneId
SchedulingPattern
EffectiveFrom
EffectiveUntil
```

The scheduling pattern may describe recurring days and local times.

The schedule's time zone is explicit.

A time zone must not be inferred from the server or database host.

### 10.3 Scheduled Session

`ScheduledSession` is a child entity owned by the Cohort aggregate.

Representative properties:

```text
ScheduledSessionId
Title
StartAtUtc
EndAtUtc
TimeZoneId
DeliveryLocation
SessionStatus
```

The domain stores actual session instants in UTC.

The time zone is retained to preserve the intended local scheduling context.

The system must distinguish between:

- The local schedule entered by an administrator.
- The resolved UTC start and end instants.
- The time zone used to interpret the local schedule.

### 10.4 Session Invariants

1. End time must be later than start time.
2. A session must belong to one Cohort.
3. Sessions must comply with the Cohort's effective scheduling configuration.
4. Session changes must be authorized and audited.
5. Completed or historical sessions must not be silently rewritten.
6. Cancellation must preserve the session record and its history.
7. A session must comply with the Offering's delivery mode.
8. Online, in-person, and hybrid session details must be represented according to their delivery requirements.

### 10.5 Resource Conflict Validation

Scheduling conflicts may involve:

- Instructor availability.
- Physical room availability.
- Other scheduled sessions.
- External meeting resources.

These conflicts cannot be reliably handled by a simple uniqueness constraint.

The initial implementation must provide application-level conflict validation using the available scheduling data.

A dedicated resource booking and availability capability may be introduced later.

The Offerings module must not claim exclusive ownership of physical rooms or external meeting infrastructure.

### 10.6 Time Zone Rules

1. Store resolved instants in UTC.
2. Preserve the applicable IANA time zone identifier.
3. Interpret recurring schedules in their configured local time zone.
4. Handle daylight-saving transitions explicitly.
5. Never use the server's local time zone as the source of business scheduling decisions.

---

## 11. Capacity Model

### 11.1 Capacity Ownership

The Offerings module defines capacity limits.

The Enrollment module owns actual seat allocation and enrollment concurrency.

The two responsibilities must remain separate.

### 11.2 Offering Capacity

`CourseOffering.CapacityLimit` is an optional maximum across the entire Offering.

If not configured, no Offering-wide maximum is imposed by this property.

### 11.3 Cohort Capacity

`Cohort.CapacityLimit` is an optional maximum for that Cohort.

If configured, Enrollment must enforce it when allocating seats.

### 11.4 Capacity Invariants

1. Capacity values must be positive when specified.
2. An Offering-level ceiling must not be exceeded by the combined capacity allocated to its Cohorts.
3. When an Offering-level ceiling is configured, Cohort capacity configuration must be sufficient to establish a valid allocation against that ceiling.
4. A Cohort capacity cannot exceed the Offering ceiling.
5. Capacity reduction must not silently invalidate existing enrollments.
6. Existing enrollment counts must be considered before reducing a capacity limit.
7. Offerings does not maintain authoritative enrollment seat counters.

### 11.5 Concurrent Enrollment

Enrollment owns the authoritative seat-allocation operation.

It must enforce both:

- Offering-wide capacity, when configured.
- Cohort-specific capacity, when configured.

The enforcement must be atomic under concurrent enrollment requests.

Offerings provides configuration and lifecycle information; it does not attempt to replace Enrollment's transactional responsibility.

---

## 12. Offering and Cohort Changes

### 12.1 Operational Changes

Certain Offering and Cohort properties may be updated after publication when the change does not alter the identity of the delivery instance.

Examples include:

- Operational description.
- Contact or delivery instructions.
- Eligible scheduling changes.
- Instructor assignments.
- Capacity adjustments subject to enrollment constraints.

Such changes require authorization and audit history.

### 12.2 Identity-Sensitive Changes

The following are identity-defining properties:

- Academy.
- Branch.
- Course.
- Course Version.

These cannot be changed after Offering creation.

A different Course Version or Branch requires a new Offering.

### 12.3 Historical Integrity

The module must preserve the configuration and identity necessary to explain past delivery.

It must not silently rewrite historical Course Version references, completed sessions, or instructor assignment history.

---

## 13. Cancellation and Cross-Module Effects

### 13.1 Offering Cancellation

When an Offering is cancelled:

1. The Offering transitions to Cancelled.
2. The transition is audited.
3. The Offering emits its cancellation domain event.
4. The relevant integration event is persisted through the Outbox.
5. Enrollment receives the cancellation notification.
6. Enrollment determines the appropriate handling of affected enrollments.

Offerings does not directly delete or modify Enrollment records.

### 13.2 Cohort Cancellation

When a Cohort is cancelled:

1. The Cohort transitions to Cancelled.
2. Its operational history is preserved.
3. The Cohort emits its cancellation domain event.
4. The relevant integration event is persisted through the Outbox.
5. Enrollment handles affected Cohort enrollments.

### 13.3 No Automatic Transfer

A learner is not automatically transferred to another Cohort or Offering.

Cohort transfers and Offering transfers are Enrollment responsibilities and are outside this initial milestone.

---

## 14. Domain Events

Domain events represent facts that have occurred within the Offerings domain.

Candidate events include:

### Branch Course Availability

```text
BranchCourseAvailabilityRequested
BranchCourseAvailabilityApproved
BranchCourseAvailabilitySuspended
BranchCourseAvailabilityRestored
BranchCourseAvailabilityWithdrawn
```

### Course Offering

```text
CourseOfferingCreated
CourseOfferingScheduled
CourseOfferingPublished
CourseOfferingActivated
CourseOfferingCompleted
CourseOfferingCancelled
CourseOfferingInstructorAssigned
CourseOfferingInstructorRemoved
CourseOfferingCapacityChanged
```

### Cohort

```text
CohortCreated
CohortScheduled
CohortPublished
CohortActivated
CohortCompleted
CohortCancelled
CohortInstructorAssigned
CohortInstructorRemoved
CohortCapacityChanged
ScheduledSessionCreated
ScheduledSessionUpdated
ScheduledSessionCancelled
```

These are candidate names. The implementation should emit events only for meaningful business transitions.

Events must carry sufficient identifiers and relevant facts without exposing internal aggregate implementation details.

---

## 15. Integration Boundaries

### 15.1 Catalog

Catalog owns:

- Course.
- Course Version.
- Course lifecycle.
- Course publication.
- Course content.

Offerings consumes Catalog contracts to validate Course and Course Version references.

Offerings must not modify Catalog aggregates.

Catalog publication of a newer version does not modify existing Offerings.

### 15.2 Tenancy

Tenancy owns:

- Tenant.
- Academy.
- Branch.
- Academy and Branch lifecycle.

Offerings references Academy and Branch identifiers.

It must validate that the Branch belongs to the expected Academy and is eligible for operations.

### 15.3 People and Academy IAM

People owns:

- Person.
- Instructor Profile.
- Person lifecycle.

Academy IAM owns:

- Accounts.
- Authentication.
- Role assignments.
- Permissions.

Offerings stores instructor references and assignment information.

It does not store credentials or duplicate People profiles.

Authorization is enforced through the shared authorization model.

### 15.4 Enrollment

Enrollment owns:

- Learner enrollment.
- Cohort membership.
- Seat allocation.
- Enrollment lifecycle.
- Transfers and withdrawal.

Offerings exposes delivery configuration and lifecycle information.

Enrollment consumes Offering and Cohort lifecycle events.

### 15.5 Learning

Learning owns:

- Learning progress.
- Lesson completion.
- Learning activity.
- Learner-facing learning execution.

It resolves the applicable Course Version through the Offering.

### 15.6 Scheduling and Communication

Offerings owns its scheduled delivery sessions.

Communication owns:

- Messages.
- Notifications.
- Meeting infrastructure.
- Real-time communication.

Offerings may reference meeting or communication resources through explicit integration contracts.

It must not own their implementation or persistence.

---

## 16. Authorization Boundaries

Authorization is evaluated using the shared scoped authorization model.

Representative capabilities:

### Branch Course Availability

```text
offerings.availability.request
offerings.availability.view
offerings.availability.approve
offerings.availability.suspend
offerings.availability.restore
offerings.availability.withdraw
```

### Course Offering

```text
offerings.offering.create
offerings.offering.view
offerings.offering.update
offerings.offering.schedule
offerings.offering.publish
offerings.offering.activate
offerings.offering.complete
offerings.offering.cancel
```

### Cohort

```text
offerings.cohort.create
offerings.cohort.view
offerings.cohort.update
offerings.cohort.schedule
offerings.cohort.publish
offerings.cohort.activate
offerings.cohort.complete
offerings.cohort.cancel
```

### Instructor Assignments

```text
offerings.instructor.assign
offerings.instructor.remove
```

### Capacity

```text
offerings.capacity.view
offerings.capacity.manage
```

These are capability identifiers, not predefined global roles.

Actual role-to-permission mappings and scope restrictions belong to the authorization model.

The module must not trust client-supplied Academy, Branch, or Instructor identifiers as proof of authorization.

---

## 17. Auditing

All persisted entities follow the shared Entity, Aggregate Root, and Auditing Standard.

Relevant records include:

- BranchCourseAvailability.
- CourseOffering.
- OfferingInstructorAssignment.
- Cohort.
- CohortInstructorAssignment.
- ScheduledSession.

Audit metadata includes:

```text
CreatedAtUtc
CreatedBy
ModifiedAtUtc
ModifiedBy
```

The shared audit infrastructure is responsible for populating standard audit metadata.

Business-sensitive changes must additionally preserve appropriate audit history, including:

- Availability approval and suspension.
- Offering publication and cancellation.
- Course Version binding at creation.
- Instructor assignment changes.
- Capacity changes.
- Cohort lifecycle transitions.
- Schedule modifications.

Audit metadata and business audit history are separate responsibilities.

---

## 18. Persistence and Consistency Expectations

The detailed database schema and persistence strategy are defined in the module's persistence architecture document.

The following domain-level constraints must be preserved:

1. Unique Branch Course Availability per `(BranchId, CourseId)`.
2. Unique Cohort code within an Offering.
3. Every Cohort references one existing Offering.
4. Every Offering references one exact Course Version.
5. The Course Version belongs to the referenced Course.
6. Every Offering belongs to exactly one Branch.
7. Offering capacity constraints are respected.
8. Cohort capacity constraints are respected.
9. Historical records are preserved.
10. Lifecycle transitions are concurrency-safe.

Cross-aggregate workflows must use the shared Unit of Work and transaction coordination model.

Integration events must be persisted through the Outbox in the same transaction as the originating domain changes.

The Enrollment module must enforce actual seat allocation independently and atomically.

---

## 19. Explicitly Out of Scope

The following are not part of this domain model:

- Learner enrollment and membership.
- Cohort learner lists.
- Seat allocation and waitlists.
- Attendance and absence records.
- Course authoring and version publication.
- Learning content delivery.
- Assignments and submissions.
- Assessments and grading.
- Certificates and completion credentials.
- Advanced resource booking.
- Physical room inventory management.
- Video conferencing implementation.
- Cross-Offering or cross-Cohort transfers.
- Advanced instructor workload planning.
- Advanced scheduling optimization.

These capabilities may be integrated later through explicit module contracts.

---

## 20. Design Decisions

| ID | Decision | Rationale |
|---|---|---|
| OFF-DM-001 | Three independent Aggregate Roots | Separate lifecycles and consistency boundaries |
| OFF-DM-002 | One Branch per Offering | Clear ownership, authorization, and reporting |
| OFF-DM-003 | Exact Course Version reference | Historical delivery integrity |
| OFF-DM-004 | Branch availability is independent of Offering | Availability does not imply delivery |
| OFF-DM-005 | Academy policy controls availability approval | Supports different Academy governance models |
| OFF-DM-006 | Cohort is a separate Aggregate Root | Independent group lifecycle and scheduling |
| OFF-DM-007 | Offering-level instructor defaults | Supports shared instructional teams |
| OFF-DM-008 | Cohort assignments can supplement or explicitly override defaults | Supports Cohort-specific instructional needs |
| OFF-DM-009 | ScheduledSession belongs to Cohort | Session lifecycle is Cohort-specific |
| OFF-DM-010 | Capacity configuration belongs to Offerings | Delivery configuration is separate from enrollment |
| OFF-DM-011 | Enrollment owns seat allocation | Single authority for concurrent enrollment |
| OFF-DM-012 | No automatic Cohort transfer | Prevents unintended enrollment changes |
| OFF-DM-013 | UTC instants with explicit time zones | Consistent scheduling across environments |
| OFF-DM-014 | Operational changes are audited | Preserves delivery history |

---

## 21. Implementation Guidance

The implementation should preserve the following boundaries:

- Domain entities enforce their own invariants.
- Application use cases coordinate aggregate operations.
- Repositories load and persist aggregate roots.
- Infrastructure implements persistence and external integration.
- Presentation exposes HTTP contracts.
- Cross-module communication uses explicit contracts.
- No module accesses another module's internal repositories or database tables directly.
- All Application use cases return the shared `Result` or `Result<T>` contract.
- Public API responses use the shared Presentation response envelope.
- Unexpected technical failures remain exceptions and are handled centrally.
- Domain events remain independent of MediatR, EF Core, and ASP.NET Core.

The exact implementation of Unit of Work, event dispatching, Outbox, Inbox, retries, and idempotency follows the shared engineering infrastructure standards.

---

## 22. Traceability

This document is derived from:

- Course Offerings & Delivery SRS.
- Catalog & Curriculum Domain Model.
- Catalog & Curriculum Lifecycle.
- Shared Entity, Aggregate Root, and Auditing Standard.
- Shared Cross-Cutting Execution Standard.
- Shared Authorization Model.
- Tenancy Domain Model.

Any change to these shared standards that affects this module must be reflected in its implementation and relevant architecture documents.

---

## 23. Status

**Status:** Initial Domain Model

This document establishes the conceptual domain structure.

The following documents will provide the remaining implementation-level specifications:

- Application Workflows.
- Authorization Model.
- Integration Contracts.
- Persistence and Consistency.
- Testing Strategy.

No implementation should weaken the aggregate boundaries or ownership rules defined here.
