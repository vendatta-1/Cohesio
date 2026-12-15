# Course Offerings — Entity and Database Reference

**Status:** Accepted milestone domain direction
**Database:** Academy Database
**Module:** Course Offerings

## 1. Responsibility

Owns:
- Branch-Course availability.
- CourseOffering delivery instances.
- Cohorts within Offerings.
- Offering and Cohort instructor assignments.
- Cohort schedules and scheduled sessions.
- Configured delivery capacity.

Does not own:
- Course or CourseVersion content.
- Enrollment records or learner membership.
- Actual seat allocation.
- Attendance records.
- Assessments or grades.
- Learning progress.

## 2. Aggregate Roots

### 2.1 BranchCourseAvailability

**Identity:** `BranchCourseAvailabilityId`

Represents whether a Course is available for use by a Branch.

Expected properties:
- `BranchCourseAvailabilityId`
- `AcademyId`
- `BranchId`
- `CourseId`
- `Status`
- Approval/request metadata
- Audit metadata
- `ConcurrencyVersion`

Availability lifecycle:
- PendingApproval
- Available
- Suspended
- Unavailable

One logical availability record is reused through lifecycle changes; history is preserved through audit/event records.

### 2.2 CourseOffering

**Identity:** `CourseOfferingId`

Represents a concrete delivery instance of an exact published CourseVersion.

Expected properties:
- `CourseOfferingId`
- `AcademyId`
- `BranchId`
- `CourseId`
- `CourseVersionId`
- `Code` (uniqueness policy pending)
- `Title` (where an offering-specific title is allowed)
- `DeliveryMode`
- `Status`
- `CapacityLimit` (optional)
- `CapacityRevision`
- `ConcurrencyVersion`
- Audit metadata

An Offering belongs to exactly one Branch.

Offering lifecycle:
- Draft
- Scheduled
- Published
- Active
- Completed
- Cancelled

### 2.3 Cohort

**Identity:** `CohortId`

Represents a group of learners within one CourseOffering.

Expected properties:
- `CohortId`
- `CourseOfferingId`
- `Code` (uniqueness policy to be finalized)
- `Name`
- `Status`
- `CapacityLimit` (optional)
- `ConcurrencyVersion`
- Audit metadata

Multiple Cohorts may belong to one Offering.

Cohort lifecycle initially follows:
- Draft
- Scheduled
- Published
- Active
- Completed
- Cancelled

## 3. Child Entities and Value Objects

### OfferingInstructorAssignment
Offering-level instructor assignment with:
- Instructor identity reference.
- Assignment role.
- Effective period.
- Status.
- Audit metadata.

### CohortInstructorAssignment
Cohort-specific assignment that may supplement or override an Offering-level assignment.

An override must explicitly identify the assignment it replaces.

### ScheduledSession
A child entity of Cohort representing a scheduled learning session.

Expected data:
- Session identity.
- Start and end instants in UTC.
- Explicit timezone identifier for local interpretation.
- Session status.
- Location/meeting reference as appropriate.

### CohortSchedule
A value object/configuration describing scheduling rules or recurrence where required.

Exact recurrence model must be specified before implementation.

## 4. Strongly Typed IDs

- `BranchCourseAvailabilityId`
- `CourseOfferingId`
- `CohortId`
- `OfferingInstructorAssignmentId`
- `CohortInstructorAssignmentId`
- `ScheduledSessionId`

All are Guid-backed value types.

External references include `AcademyId`, `BranchId`, `CourseId`, `CourseVersionId`, and People instructor identity.

## 5. Database Tables

Expected module-owned tables:

| Table | Purpose |
|---|---|
| `BranchCourseAvailabilities` | Branch availability records |
| `CourseOfferings` | Delivery instances |
| `OfferingInstructorAssignments` | Offering-level instructor assignments |
| `Cohorts` | Learner groups within Offerings |
| `CohortInstructorAssignments` | Cohort-specific assignments |
| `ScheduledSessions` | Cohort scheduled sessions |
| `OutboxMessages` | Outgoing integration events |
| Inbox table(s) | Incoming event deduplication where this module consumes events |

Enrollment-owned capacity reservations must not be stored as Offerings-owned enrollment records.

## 6. Required Constraints and Indexes

- Unique `(AcademyId, BranchId, CourseId)` for BranchCourseAvailability.
- FK Cohort → CourseOffering.
- Local FKs for assignment/session children to their owning aggregate.
- One Offering references one Branch.
- One Offering references one exact CourseVersion.
- Indexes for Academy, Branch, Course, Offering status, and scheduled session access patterns.
- Use explicit concurrency tokens.
- Avoid cross-module FKs to Catalog, Tenancy, People, or Enrollment-owned tables.
- Partial indexes may enforce lifecycle-specific uniqueness where a confirmed invariant requires it.

## 7. Capacity Persistence

- Offering may have an optional maximum capacity.
- Cohort may have an optional capacity.
- Sum of Cohort capacities must not exceed the Offering ceiling when both are configured.
- Enrollment owns actual seat allocation and concurrent enforcement.
- Capacity changes use the agreed reservation/coordination protocol.
- Store `CapacityRevision` to support coordination and stale-command detection.

## 8. Views

No required business-critical views are approved.

Potential read projections:
- Branch available courses.
- Offering schedule overview.
- Cohort roster summary (Enrollment-owned data must be queried through its contract).
- Instructor assignment overview.
- Capacity summary.

Do not expose Enrollment tables through direct SQL joins.

## 9. Functions and Stored Procedures

No required business stored procedures are approved.

Capacity coordination, scheduling validation, publication, and cancellation remain explicit application workflows.

## 10. Triggers

No business lifecycle triggers are approved.

Use application/domain logic for Offering/Cohort lifecycle and capacity coordination.

## 11. Background Jobs

Potential operational processes:
- Unresolved capacity reservation reconciliation.
- Failed integration event retry.
- Schedule reminders through Communication.
- Stale pending operation reconciliation.

Offerings must not send email/SMS/push directly.

## 12. Audit and Concurrency

- All persisted entities follow shared audit metadata.
- Assignment changes require traceable audit history.
- Capacity changes require revision history and coordination identifiers.
- Lifecycle changes emit appropriate domain/integration events.
- Outbox messages commit atomically with the corresponding local transaction.
