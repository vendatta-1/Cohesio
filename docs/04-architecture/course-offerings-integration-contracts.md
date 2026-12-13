# Course Offerings & Delivery — Integration Contracts

**Document ID:** COH-ARCH-OFFERINGS-INTEGRATION  
**Version:** 0.1  
**Status:** Initial Integration Contract Specification  
**Bounded Context:** Course Offerings & Delivery  
**Product:** Cohesio  
**Architecture:** Modular Monolith, Clean Architecture, DDD, CQRS

---

## 1. Purpose

This document defines how Course Offerings & Delivery communicates with other Cohesio modules.

It establishes:

- Module ownership boundaries.
- Synchronous application contracts.
- Asynchronous integration events.
- Contract responsibilities and data requirements.
- Cross-module consistency rules.
- Capacity-change coordination with Enrollment.
- Event delivery and consumption guarantees.
- Contract versioning and compatibility.
- Failure handling and reconciliation.

The purpose is to enable independent module evolution without introducing direct dependencies on another module's internal implementation.

---

## 2. Integration Principles

All module integrations must follow these principles:

1. Every module owns its business data and lifecycle.
2. Modules communicate through explicit contracts.
3. A module must not access another module's internal repositories.
4. A module must not query another module's database tables directly.
5. Synchronous contracts are used when an immediate decision is required.
6. Integration events are used to communicate committed business facts.
7. Integration events are persisted through the Outbox.
8. Consumers process events through an Inbox or equivalent idempotency mechanism.
9. Delivery is assumed to be at least once.
10. No distributed ACID transaction is assumed.
11. Cross-module operations must tolerate retries and partial failure.
12. Internal domain events are not public integration contracts.

---

## 3. Module Ownership

| Module | Owns | Offerings integration responsibility |
|---|---|---|
| Catalog | Courses, Course Versions, curriculum | Supplies Course and published-version references |
| Tenancy | Tenants, Academies, Branches, operational lifecycle | Supplies Academy and Branch context |
| People | Persons, profiles, instructor eligibility | Supplies Instructor identity and eligibility |
| Enrollment | Enrollment lifecycle, learner membership, seat allocation | Coordinates capacity commitments and consumes delivery lifecycle events |
| Communication | Notifications and communication preferences | Consumes relevant Offerings events and manages delivery |
| Offerings | Branch availability, Course Offerings, Cohorts, schedules, instructor assignments, capacity configuration | Owns all delivery-instance lifecycle decisions |

An integration contract does not transfer ownership of the source data.

---

## 4. Contract Categories

Two contract categories are distinguished.

### 4.1 Internal Module Contracts

Internal module contracts are used by modules within the same deployed application.

They support synchronous application-level communication.

Examples:

- Course eligibility lookup.
- Branch operational validation.
- Instructor eligibility validation.
- Capacity-change preparation.

Internal contracts:

- Are implemented through Application-level abstractions.
- Are consumed through interfaces.
- Are implemented by adapters or module application services.
- Must not expose internal domain entities.
- Must not expose EF Core entities or repositories.
- Must not create circular module dependencies.

They may evolve with the internal solution architecture, subject to coordinated changes.

### 4.2 Integration Contracts

Integration contracts define communication across module boundaries.

They include:

- Integration event schemas.
- Event metadata.
- Synchronous coordination contracts where durability or independent processing is required.
- Versioning and compatibility rules.

They must not expose internal implementation details.

An integration event represents a committed business fact, not an instruction to manipulate another module's aggregate directly.

---

## 5. Catalog Integration

### 5.1 Ownership

Catalog owns:

- Course.
- Course lifecycle.
- Course Version.
- Course Version lifecycle.
- Curriculum and learning-content structure.
- Publication and retirement of Course Versions.

Offerings stores references to Catalog records.

It does not own or copy the Course's full domain model.

### 5.2 Required Synchronous Contract

Offerings needs to validate:

- Course existence.
- Course Academy ownership.
- Course lifecycle.
- Course Version existence.
- Course Version ownership by the requested Course.
- Course Version publication status.

Representative contract:

```csharp
public interface ICourseCatalogReader
{
    Task<Result<CourseReferenceDto>> GetCourseAsync(
        CourseId courseId,
        CancellationToken cancellationToken);

    Task<Result<CourseVersionReferenceDto>> GetCourseVersionAsync(
        CourseId courseId,
        CourseVersionId courseVersionId,
        CancellationToken cancellationToken);
}
```

Representative DTOs:

```csharp
public sealed record CourseReferenceDto(
    CourseId CourseId,
    AcademyId AcademyId,
    CourseStatus Status);

public sealed record CourseVersionReferenceDto(
    CourseVersionId CourseVersionId,
    CourseId CourseId,
    CourseVersionStatus Status);
```

These types are conceptual examples. Their exact definitions must follow the shared strongly typed ID and Result standards.

### 5.3 Creation Validation

Before creating an Offering, Offerings must establish:

1. Course exists.
2. Course belongs to the target Academy.
3. Course is not archived.
4. Course Version exists.
5. Course Version belongs to the Course.
6. Course Version is Published.

The Offering stores:

- AcademyId.
- CourseId.
- CourseVersionId.

### 5.4 Version Immutability

An Offering references the exact published Course Version selected at creation.

If Catalog publishes a newer version:

- Existing Offerings retain their original CourseVersionId.
- Existing Offering content is not silently replaced.
- New Offerings may reference the newer published version.
- Any migration or replacement of a Course Version requires an explicit business workflow.

### 5.5 Catalog Events

Candidate Catalog events relevant to Offerings:

```text
CourseArchivedIntegrationEvent
CourseVersionRetiredIntegrationEvent
CourseVersionPublishedIntegrationEvent
```

Offerings may consume these events to update local projections or identify records requiring operational attention.

Receiving a Course archival or version-retirement event must not silently rewrite historical Offering references.

An existing Offering retains its exact Course Version reference.

Any operational restriction resulting from a Course lifecycle change must follow an explicit Offerings policy.

### 5.6 Failure Handling

If Catalog cannot provide the required validation:

- Do not create an Offering using unverified information.
- Return a standardized dependency failure.
- Permit a safe retry where appropriate.

A temporary Catalog failure must not be interpreted as proof that a Course or version does not exist.

---

## 6. Tenancy Integration

### 6.1 Ownership

Tenancy owns:

- Tenant.
- Academy.
- Branch.
- Academy and Branch lifecycle.
- Academy-to-Branch ownership relationships.
- Operational suspension and reactivation.

Offerings does not create or manage these entities.

### 6.2 Required Synchronous Contract

Representative contract:

```csharp
public interface IBranchContextReader
{
    Task<Result<BranchReferenceDto>> GetBranchAsync(
        AcademyId academyId,
        BranchId branchId,
        CancellationToken cancellationToken);
}
```

Representative DTO:

```csharp
public sealed record BranchReferenceDto(
    AcademyId AcademyId,
    BranchId BranchId,
    BranchStatus Status);
```

The actual contract must include sufficient information to establish Academy ownership and operational eligibility.

### 6.3 Validation Rules

Before creating or changing an Offering:

1. Academy exists.
2. Academy is operational.
3. Branch exists.
4. Branch belongs to the Academy.
5. Branch is operational.
6. Actor's authorization scope permits the requested Branch.

An Offering cannot be moved to another Branch by modifying its BranchId.

### 6.4 Tenancy Events

Candidate events:

```text
AcademySuspendedIntegrationEvent
AcademyReactivatedIntegrationEvent
BranchSuspendedIntegrationEvent
BranchReactivatedIntegrationEvent
BranchArchivedIntegrationEvent
```

Offerings may consume these events to maintain operational projections and identify affected delivery instances.

### 6.5 Suspension Semantics

A Tenancy suspension does not automatically mean that historical Offering records should be deleted or rewritten.

Offerings must apply explicit operational policies.

The system must distinguish:

- Preventing new Offerings.
- Preventing publication or activation.
- Restricting ongoing operations.
- Preserving historical records.

The exact behavior must respect the Academy and Branch lifecycle rules defined by Tenancy.

---

## 7. People Integration

### 7.1 Ownership

People owns:

- Person.
- Instructor Profile.
- Profile lifecycle.
- Person-to-account relationship.
- Instructor identity and Academy affiliation.

Offerings owns:

- Offering instructor assignments.
- Cohort instructor assignments.
- Assignment roles within delivery.
- Effective periods.
- Assignment lifecycle.
- Effective instructor team calculation.

### 7.2 Required Synchronous Contract

Representative contract:

```csharp
public interface IInstructorEligibilityReader
{
    Task<Result<InstructorReferenceDto>> GetEligibleInstructorAsync(
        AcademyId academyId,
        InstructorId instructorId,
        CancellationToken cancellationToken);
}
```

Representative DTO:

```csharp
public sealed record InstructorReferenceDto(
    AcademyId AcademyId,
    InstructorId InstructorId,
    InstructorProfileStatus Status);
```

The actual contract may include additional eligibility information required by Academy policy.

It must not return credentials, tokens, or unrelated Person information.

### 7.3 Assignment Validation

Before assigning an Instructor:

1. Instructor exists.
2. Instructor belongs to the same Academy.
3. Instructor Profile is eligible.
4. Assignment dates are valid.
5. Applicable assignment and scheduling rules are satisfied.
6. Caller is authorized.

People validates identity and profile eligibility.

Offerings validates the assignment's delivery-specific rules.

### 7.4 People Events

Candidate events:

```text
InstructorProfileActivatedIntegrationEvent
InstructorProfileSuspendedIntegrationEvent
InstructorProfileDeactivatedIntegrationEvent
```

Offerings may consume these events to identify assignments that require review.

An Instructor Profile status change does not directly delete historical Offering or Cohort assignments.

Offerings applies its own policy and preserves assignment history.

### 7.5 Failure Handling

If People cannot validate eligibility, a new assignment must not be created using unverified eligibility information.

Existing assignments remain historical records.

---

## 8. Enrollment Integration

### 8.1 Ownership

Enrollment exclusively owns:

- Learner enrollment.
- Enrollment lifecycle.
- Enrollment eligibility.
- Learner membership in an Offering or Cohort.
- Seat allocation.
- Enrollment cancellation consequences.
- Enrollment counts and commitments.

Offerings owns:

- Offering capacity configuration.
- Cohort capacity configuration.
- Offering and Cohort lifecycle.
- Delivery structure.

A configured capacity is not an allocated seat.

### 8.2 Enrollment Read Contract

Offerings may require Enrollment information when:

- Reducing an Offering capacity.
- Reducing a Cohort capacity.
- Evaluating a capacity change.
- Reviewing the impact of an Offering or Cohort cancellation.

A read contract may provide a capacity summary:

```csharp
public interface IEnrollmentCapacityReader
{
    Task<Result<EnrollmentCapacitySummaryDto>>
        GetCapacitySummaryAsync(
            OfferingId offeringId,
            CancellationToken cancellationToken);

    Task<Result<EnrollmentCapacitySummaryDto>>
        GetCohortCapacitySummaryAsync(
            CohortId cohortId,
            CancellationToken cancellationToken);
}
```

Representative DTO:

```csharp
public sealed record EnrollmentCapacitySummaryDto(
    int ConfirmedSeats,
    int PendingSeatCommitments,
    int RelevantReservations);
```

The final definition of capacity metrics belongs to Enrollment.

A count query is informational. It is not sufficient to guarantee a safe capacity reduction under concurrent enrollment operations.

### 8.3 Capacity-Change Coordination

Capacity changes require a dedicated coordination protocol.

The protocol prevents a capacity reduction from being accepted while concurrent enrollment operations can still exceed the proposed limit.

#### 8.3.1 Contract

Representative contract:

```csharp
public interface IEnrollmentCapacityCoordinator
{
    Task<Result<CapacityChangeReservationDto>>
        PrepareCapacityChangeAsync(
            PrepareCapacityChangeRequest request,
            CancellationToken cancellationToken);

    Task<Result> AbortCapacityChangeAsync(
        AbortCapacityChangeRequest request,
        CancellationToken cancellationToken);
}
```

Representative request:

```csharp
public sealed record PrepareCapacityChangeRequest(
    Guid CapacityChangeId,
    AcademyId AcademyId,
    OfferingId OfferingId,
    CohortId? CohortId,
    int? ProposedCapacity,
    long ExpectedCapacityRevision);
```

The reservation response identifies:

- CapacityChangeId.
- Reservation status.
- Accepted capacity configuration.
- Enrollment-side revision.
- Relevant reservation metadata.

The exact contract must use the shared Result and strongly typed ID conventions.

#### 8.3.2 Preparation

When Offerings requests a capacity change:

1. Generate a stable CapacityChangeId.
2. Read the current Offering or Cohort capacity revision.
3. Submit the proposed change to Enrollment.
4. Enrollment validates existing confirmed seats and pending commitments.
5. Enrollment validates the relevant Offering and Cohort constraints.
6. Enrollment creates a durable pending capacity-change reservation.
7. Enrollment prevents new seat allocations that would violate the proposed configuration.
8. Enrollment returns the reservation result.

If validation fails, the capacity change is rejected.

#### 8.3.3 Local Offerings Commit

After successful preparation:

1. Offerings verifies its expected capacity revision.
2. Offerings begins its local Unit of Work.
3. Offerings applies the new capacity configuration.
4. Offerings increments the relevant capacity revision.
5. Offerings writes a CapacityChanged integration event to its Outbox.
6. Offerings commits the local transaction.

The Offering or Cohort configuration and its Outbox event must be committed atomically.

#### 8.3.4 Finalization

Enrollment consumes the CapacityChanged integration event.

It then:

1. Identifies the pending reservation by CapacityChangeId.
2. Verifies the expected revision and proposed configuration.
3. Finalizes the capacity change.
4. Releases the pending reservation state.
5. Applies the new configuration to subsequent enrollment decisions.

Enrollment must process finalization idempotently.

#### 8.3.5 Abort

If Offerings cannot commit its local change:

1. Offerings requests reservation abortion.
2. Enrollment releases the pending reservation.
3. Enrollment resumes normal allocation under the previous committed capacity.
4. The failure is recorded for reconciliation if abortion cannot be confirmed.

#### 8.3.6 Failure Recovery

The protocol must handle:

- Duplicate preparation requests.
- Duplicate abort requests.
- Offerings process failure after reservation preparation.
- Offerings transaction rollback.
- Outbox delivery delay.
- Duplicate CapacityChanged events.
- Enrollment process failure during finalization.
- Revision conflicts.
- Reconciliation of unresolved reservations.

A pending reservation must not be silently discarded because of an arbitrary timeout.

Reservation cleanup requires explicit state inspection and reconciliation.

#### 8.3.7 Consistency Guarantee

This is a cross-module coordination protocol, not a distributed ACID transaction.

Enrollment maintains a durable pending constraint while Offerings commits its local capacity configuration.

If the local Offerings transaction succeeds but event delivery is delayed, Enrollment continues enforcing the pending reservation until finalization.

If the local transaction fails, the reservation must be aborted.

This avoids a period in which new enrollments can violate the proposed capacity.

### 8.4 Capacity Changes Affecting Multiple Cohorts

A change to an Offering capacity may affect several Cohorts.

The coordination request must identify the full capacity scope and the expected configuration revision.

Enrollment must validate the combined commitments, not just one Cohort in isolation.

A capacity change must be rejected when the proposed Offering ceiling is lower than existing commitments or incompatible with the Cohort allocation configuration.

### 8.5 Cancellation Events

Offerings publishes:

```text
CourseOfferingCancelledIntegrationEvent
CohortCancelledIntegrationEvent
```

Enrollment consumes these events and applies its own cancellation policy.

Enrollment determines:

- Which enrollments are affected.
- Whether enrollments are cancelled, suspended, or otherwise transitioned.
- Whether learners need alternative delivery arrangements.
- Whether refunds or financial workflows are required.
- What learner notifications are needed.

Offerings must not directly update Enrollment records.

### 8.6 Completion Events

Offerings may publish:

```text
CourseOfferingCompletedIntegrationEvent
CohortCompletedIntegrationEvent
```

Enrollment and other interested modules may consume these events to initiate their own completion workflows.

An Offering completion event does not automatically mean every learner has completed the Course.

Learner completion remains owned by Learning and the relevant academic modules.

---

## 9. Communication Integration

### 9.1 Ownership

Communication owns:

- Notification templates.
- Recipient resolution.
- Communication preferences.
- Delivery channels.
- Delivery attempts.
- Notification history.
- Email, SMS, push, and other communication providers.

Offerings owns business events and delivery lifecycle.

### 9.2 Integration Events

Offerings may publish events relevant to Communication:

```text
CourseOfferingPublishedIntegrationEvent
CourseOfferingActivatedIntegrationEvent
CourseOfferingCancelledIntegrationEvent

CohortPublishedIntegrationEvent
CohortActivatedIntegrationEvent
CohortCancelledIntegrationEvent

InstructorAssignedIntegrationEvent
InstructorAssignmentEndedIntegrationEvent

ScheduledSessionCreatedIntegrationEvent
ScheduledSessionUpdatedIntegrationEvent
ScheduledSessionCancelledIntegrationEvent
```

Communication decides whether an event requires a notification.

### 9.3 Recipient Resolution

Offerings must not embed recipient-selection or notification-delivery logic.

Where recipients depend on Enrollment or People data, Communication obtains the required information through the appropriate module contracts.

### 9.4 Failure Isolation

A Communication failure must not roll back a committed Offering or Cohort lifecycle transition.

The integration event remains durable in the Outbox and may be retried.

---

## 10. Integration Event Contracts

### 10.1 Common Metadata

Every integration event must include common metadata:

```csharp
public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAtUtc { get; }
    string EventType { get; }
    int SchemaVersion { get; }
    Guid AcademyId { get; }
    string CorrelationId { get; }
}
```

This is a conceptual contract. The concrete implementation must follow the shared messaging standards.

### 10.2 Event Payload Rules

Event payloads must:

- Include only information required by consumers.
- Use stable identifiers.
- Identify the source aggregate.
- Include schema version information.
- Avoid exposing internal domain entities.
- Avoid credentials, tokens, or secrets.
- Avoid unnecessary personal information.
- Be immutable after publication.

### 10.3 Candidate Event Payloads

Representative payload fields:

| Event | Required business identifiers |
|---|---|
| BranchCourseAvailabilityApproved | AvailabilityId, AcademyId, BranchId, CourseId |
| BranchCourseAvailabilitySuspended | AvailabilityId, AcademyId, BranchId, CourseId |
| CourseOfferingCreated | OfferingId, AcademyId, BranchId, CourseId, CourseVersionId |
| CourseOfferingPublished | OfferingId, AcademyId, BranchId, CourseId, CourseVersionId |
| CourseOfferingActivated | OfferingId, AcademyId, BranchId |
| CourseOfferingCompleted | OfferingId, AcademyId, BranchId |
| CourseOfferingCancelled | OfferingId, AcademyId, BranchId, CancellationReason |
| CohortCreated | CohortId, OfferingId, AcademyId, BranchId |
| CohortPublished | CohortId, OfferingId, AcademyId, BranchId |
| CohortActivated | CohortId, OfferingId, AcademyId, BranchId |
| CohortCompleted | CohortId, OfferingId, AcademyId, BranchId |
| CohortCancelled | CohortId, OfferingId, AcademyId, BranchId, CancellationReason |
| CapacityChanged | CapacityChangeId, OfferingId, optional CohortId, CapacityRevision |

Payloads must be versioned and documented before external publication.

---

## 11. Outbox and Inbox Reliability

### 11.1 Outbox

Every integration event resulting from a committed Offering or Cohort operation must be stored in the same local transaction as the originating aggregate changes.

The Outbox dispatcher:

1. Retrieves pending messages.
2. Publishes them through the configured transport.
3. Records successful delivery.
4. Retries transient failures.
5. Moves permanently failing messages into the configured dead-letter or failed state.
6. Supports operational inspection and reconciliation.

### 11.2 Inbox

Consumers must use Inbox or equivalent idempotency protection.

A consumer must not apply the same business effect twice when it receives a duplicate message.

The consumer records message processing state and commits it atomically with its local business changes where applicable.

### 11.3 Delivery Guarantee

The platform assumes at-least-once delivery.

Exactly-once delivery is not assumed.

Business operations must be idempotent.

### 11.4 Ordering

Events from the same aggregate may require ordered processing.

Where ordering matters, messages must include aggregate identity and an appropriate sequence or revision.

Consumers must reject, defer, or reconcile stale events according to their contract.

---

## 12. Failure and Retry Policies

### 12.1 Synchronous Contract Failures

Synchronous integration failures must distinguish:

- Resource not found.
- Business state not eligible.
- Authorization failure.
- Validation failure.
- Concurrency conflict.
- Temporary dependency failure.
- Permanent dependency failure.

A temporary failure must not be interpreted as a negative business decision.

### 12.2 Asynchronous Event Failures

Event consumers must:

- Retry transient failures.
- Apply idempotency.
- Preserve failed message information.
- Avoid infinite immediate retry loops.
- Support dead-letter or failed-message inspection.
- Provide operational replay or reconciliation.

### 12.3 Compensation

Where a workflow spans multiple modules, compensation must be an explicit business operation.

A failed downstream operation must not silently rewrite the originating aggregate's history.

The CapacityChangeId protocol is an example of explicit cross-module coordination and compensation.

---

## 13. Contract Versioning

### 13.1 Versioning Rules

Integration event schemas must have explicit versions.

A new version is required when a change is not backward compatible.

Backward-compatible changes may include:

- Adding optional fields.
- Adding non-breaking metadata.
- Clarifying documentation without changing behavior.

Breaking changes include:

- Removing fields.
- Changing field meaning.
- Changing identifier semantics.
- Changing required-field constraints.
- Changing event business meaning.

### 13.2 Consumer Compatibility

Producers must not assume all consumers upgrade simultaneously.

Where multiple deployed versions may coexist:

- Consumers must support the documented compatibility window.
- Producers must publish compatible schemas.
- Breaking changes require a migration plan.
- Deprecated versions must have an explicit retirement policy.

### 13.3 Internal Contracts

Internal synchronous interfaces may evolve through coordinated solution changes.

However, they must still avoid leaking internal entities or persistence types.

---

## 14. Observability

Every integration workflow must support correlation across modules.

Relevant metadata includes:

- EventId.
- CorrelationId.
- CausationId where applicable.
- AggregateId.
- AcademyId.
- OccurredAtUtc.
- SchemaVersion.
- Processing attempt.
- Consumer identity.

Logs and traces must not contain secrets or unnecessary personal data.

Operational monitoring must identify:

- Delayed Outbox messages.
- Repeated delivery failures.
- Inbox processing failures.
- Pending capacity-change reservations.
- Capacity-change reconciliation failures.
- Stale projections.
- Unresolved external reference inconsistencies.

---

## 15. Security Requirements

Integration contracts must follow the platform security model.

Requirements:

1. Every operation executes within a trusted module context.
2. Academy boundaries are preserved.
3. Cross-Academy data is not exposed through event payloads.
4. Consumers validate message identity and schema.
5. Event transports are secured.
6. Internal contract callers cannot impersonate arbitrary actors.
7. System operations use explicit System or Service ActorReference.
8. Sensitive personal data is minimized.
9. Integration events are not treated as authorization grants.
10. Resource identifiers do not replace authorization checks.

---

## 16. Integration Testing Requirements

### 16.1 Catalog

Test:

- Course ownership validation.
- Course Version ownership validation.
- Published-version validation.
- Existing Offering reference preservation after new publication.
- Course archival behavior.

### 16.2 Tenancy

Test:

- Academy and Branch ownership validation.
- Suspended Academy rejection.
- Suspended Branch rejection.
- Branch lifecycle event handling.
- Cross-Academy isolation.

### 16.3 People

Test:

- Instructor existence validation.
- Academy affiliation validation.
- Instructor Profile eligibility.
- Instructor status event handling.
- Historical assignment preservation.

### 16.4 Enrollment

Test:

- Capacity summary contract.
- Capacity-change preparation.
- Existing enrollment constraint validation.
- Pending reservation enforcement.
- Concurrent enrollment during a pending capacity change.
- Offerings transaction rollback and reservation abortion.
- Successful capacity finalization from the Outbox event.
- Duplicate preparation and finalization requests.
- Reconciliation of unresolved reservations.
- Offering and Cohort cancellation consumption.
- Duplicate lifecycle event processing.

### 16.5 Communication

Test:

- Lifecycle event consumption.
- Duplicate event handling.
- Recipient resolution through owning modules.
- Communication failure isolation.
- Notification retry behavior.

### 16.6 Messaging

Test:

- Outbox atomicity.
- Inbox idempotency.
- Retry and dead-letter behavior.
- Event schema compatibility.
- Correlation propagation.
- Relevant ordering guarantees.

---

## 17. Explicitly Prohibited Integration Patterns

The following patterns are prohibited:

- Direct access to another module's repository.
- Direct access to another module's database tables.
- Sharing EF Core entities across modules.
- Returning domain aggregates through integration contracts.
- Publishing internal domain event classes as integration events.
- Synchronous external side effects inside domain handlers.
- Treating an event as proof of current authorization.
- Assuming distributed ACID transactions.
- Assuming exactly-once message delivery.
- Using a simple enrollment-count query as the sole guarantee for capacity reduction.
- Deleting historical Offering references when Catalog changes.
- Directly modifying Enrollment records from Offerings.
- Sending notifications directly from Offerings.

---

## 18. Implementation Boundaries

The following ownership boundaries are mandatory:

| Concern | Owner |
|---|---|
| Course and Course Version lifecycle | Catalog |
| Academy and Branch lifecycle | Tenancy |
| Instructor identity and profile eligibility | People |
| Instructor delivery assignments | Offerings |
| Branch Course Availability | Offerings |
| Course Offering lifecycle | Offerings |
| Cohort lifecycle | Offerings |
| Offering and Cohort schedules | Offerings |
| Capacity configuration | Offerings |
| Enrollment and seat allocation | Enrollment |
| Capacity-change reservation enforcement | Enrollment |
| Notification delivery | Communication |
| Integration event durability | Shared Infrastructure |
| Integration event consumption reliability | Shared Infrastructure + consumer module |

No module may take ownership of another module's business rules through an integration adapter.

---

## 19. Open Implementation Decisions

The following details are deferred to the relevant technical standards:

1. Exact message broker or transport selection.
2. Outbox and Inbox database schemas.
3. Event dispatcher implementation.
4. Retry and dead-letter configuration.
5. Capacity-change reservation state machine.
6. Capacity-change reconciliation worker.
7. Capacity revision storage and concurrency strategy.
8. Exact integration event schemas and compatibility windows.
9. Internal contract registration and dependency injection.
10. Operational dashboards and alert thresholds.

These decisions must align with the shared BuildingBlocks, messaging, and persistence standards.

---

## 20. Status

**Status:** Initial Integration Contract Specification

This document establishes the integration boundaries between Course Offerings & Delivery and the Catalog, Tenancy, People, Enrollment, and Communication modules.

The next document defines persistence, database constraints, transaction consistency, concurrency, and the durable implementation of these contracts.
