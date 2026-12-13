# Course Offerings — Relationship Reference

**Status:** Accepted milestone domain direction

## 1. Conceptual Model

```mermaid
erDiagram
    BRANCH_COURSE_AVAILABILITY }o--|| BRANCH : for
    BRANCH_COURSE_AVAILABILITY }o--|| COURSE : makes_available
    COURSE_OFFERING }o--|| BRANCH : delivered_at
    COURSE_OFFERING }o--|| COURSE : identifies
    COURSE_OFFERING }o--|| COURSE_VERSION : uses_exact_version
    COURSE_OFFERING ||--o{ COHORT : contains
    COURSE_OFFERING ||--o{ OFFERING_INSTRUCTOR_ASSIGNMENT : assigns
    COHORT ||--o{ COHORT_INSTRUCTOR_ASSIGNMENT : assigns
    COHORT ||--o{ SCHEDULED_SESSION : schedules
```

## 2. BranchCourseAvailability

- References one Academy, one Branch, and one Course.
- Unique logical record per `(AcademyId, BranchId, CourseId)`.
- Availability is independent of CourseOffering existence.
- Academy administrators control approval according to Academy policy.
- Branch Managers may request availability but cannot approve without delegated authority.

## 3. CourseOffering

- Belongs to exactly one Branch.
- References one Course and one exact CourseVersion.
- Course and CourseVersion are Catalog-owned identities.
- Does not own the referenced Catalog aggregate.
- An Offering may exist without Cohorts while in eligible pre-activation states.
- One Offering may contain multiple Cohorts.

## 4. Cohort

- Belongs to exactly one CourseOffering.
- Cannot be shared by Offerings.
- Has its own lifecycle and capacity configuration.
- Owns its scheduled sessions.
- Learner membership is Enrollment-owned, not Cohort-owned.

## 5. Instructor Assignments

### Offering-level assignments
Provide default instructor assignments for the Offering.

### Cohort-level assignments
May:
- Supplement Offering-level assignments.
- Override an Offering-level assignment.

An override must explicitly identify the assignment it replaces. It must not be inferred from matching instructor names or roles.

Assignment does not grant unrestricted Academy permissions.

## 6. Scheduling

- Cohort owns its scheduled sessions.
- Schedule configuration may be represented by a CohortSchedule value object.
- Persist actual session instants in UTC.
- Preserve the intended timezone for display and recurrence interpretation.
- Resource conflict validation may require external scheduling/resource contracts.

## 7. Capacity

- Offering-level capacity is an optional upper ceiling.
- Cohort-level capacity is an optional local ceiling.
- Enrollment owns actual seat consumption.
- Capacity summary is informational unless protected by the agreed reservation protocol.
- Capacity changes coordinate with Enrollment using a stable CapacityChangeId and revision.

## 8. Cross-Module References

| Module | Reference | Contract |
|---|---|---|
| Catalog | CourseId, CourseVersionId | Validate ownership, active Course, exact Published version |
| Tenancy | AcademyId, BranchId | Validate hierarchy and operational state |
| People | Instructor identity | Validate Academy affiliation and Instructor eligibility |
| Enrollment | OfferingId, CohortId, capacity | Enrollment owns membership and seats |
| Communication | Lifecycle events | Communication resolves recipients and sends notifications |
| Learning | Offering/Cohort references | Learning consumes delivery context |

No direct cross-module repository access or foreign keys.

## 9. Aggregate Boundaries

- BranchCourseAvailability is an aggregate.
- CourseOffering is an aggregate.
- Cohort is an aggregate.
- Offering-to-Cohort operations are coordinated by Application workflows.
- Capacity coordination is cross-module and must not assume distributed ACID.

## 10. Historical Behavior

- Existing Offerings retain their exact CourseVersion.
- Cancelling an Offering does not directly delete Enrollment records.
- Enrollment decides the consequences for enrolled learners.
- Completed/Canceled Cohorts preserve historical schedule and assignment data as required for records.
- No Cohort transfer between Offerings in the initial release.
