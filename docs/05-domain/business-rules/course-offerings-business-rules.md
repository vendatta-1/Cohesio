# Course Offerings — Business Rules Catalogue

**Status:** Accepted milestone decisions

## 1. Availability Rules

### OFF-001 — Availability is not an Offering
Making a Course available to a Branch does not create a CourseOffering.

### OFF-002 — Academy approval authority
Academy policy determines whether Branch availability requests require approval or can be activated automatically.

### OFF-003 — Branch Manager limitation
A Branch Manager may request availability but cannot approve it without explicit delegated authority.

### OFF-004 — One logical availability record
The initial model maintains one logical availability record per Academy, Branch, and Course.

## 2. Offering Rules

### OFF-005 — Exact published version
An Offering must reference an exact CourseVersion that Catalog confirms is Published and valid for use.

### OFF-006 — Single Branch
An Offering belongs to exactly one Branch.

### OFF-007 — Existing Course availability
Normal Offering creation requires the Course to be available for the target Branch.

### OFF-008 — Offering without Cohorts
An Offering may exist without Cohorts in eligible pre-activation states.

### OFF-009 — Activation eligibility
A cohort-based Offering cannot become Active until at least one eligible Cohort is ready.

Activating the Offering must not implicitly activate a Cohort.

### OFF-010 — Course version stability
An Offering retains its exact CourseVersion even if Catalog publishes a newer version.

## 3. Cohort Rules

### OFF-011 — Cohort ownership
A Cohort belongs to exactly one Offering.

### OFF-012 — Multiple Cohorts
An Offering may contain multiple Cohorts.

### OFF-013 — No cross-Offering transfer
Cohort transfer between Offerings is not supported in the initial release.

### OFF-014 — Independent lifecycle
Cohort lifecycle transitions are explicit and are not implicitly performed by Offering transitions unless a separately approved workflow defines them.

## 4. Instructor Rules

### OFF-015 — Offering defaults
Offering-level instructor assignments provide defaults for its Cohorts.

### OFF-016 — Cohort-specific assignments
Cohort assignments may supplement or override Offering defaults.

### OFF-017 — Explicit override
An override must explicitly reference the assignment being replaced.

### OFF-018 — Instructor eligibility
Instructor identity and eligibility must be validated through People contracts.

### OFF-019 — Assignment is not authorization
Instructor assignment does not grant broad administrative permissions.

## 5. Scheduling Rules

### OFF-020 — Explicit timezone
Scheduled sessions preserve UTC instants and the intended timezone.

### OFF-021 — End after start
A scheduled session must have a valid start and end interval.

### OFF-022 — Conflict validation
Resource/instructor scheduling conflicts must be validated through the appropriate scheduling/resource rules. A simple uniqueness constraint is not sufficient for all conflict scenarios.

## 6. Capacity Rules

### OFF-023 — Offering ceiling
An Offering may define an optional maximum capacity.

### OFF-024 — Cohort ceiling
A Cohort may define an optional capacity.

### OFF-025 — Aggregate configured capacity
Where both Offering and Cohort ceilings exist, the sum of Cohort ceilings cannot exceed the Offering ceiling.

### OFF-026 — Enrollment owns seat allocation
Offerings does not own learner membership or actual seat allocation.

### OFF-027 — Safe capacity reduction
Capacity reductions must use the agreed Enrollment reservation protocol. An informational seat count is not sufficient to safely reduce capacity.

## 7. Cancellation Rules

### OFF-028 — Cancellation publishes events
Offering cancellation publishes the required lifecycle event through Outbox.

### OFF-029 — Enrollment owns learner consequences
Enrollment determines how cancellation affects enrollment records and learner status.

### OFF-030 — No direct notification side effects
Offerings publishes events; Communication handles notifications.

## 8. Error and Enforcement Boundaries

- Domain: local Offering/Cohort invariants.
- Application: authorization, Catalog/Tenancy/People validation, orchestration.
- Enrollment: membership and actual seat allocation.
- Database: local FKs, uniqueness, concurrency.
- Outbox/Inbox: reliable integration.
- Tests: lifecycle, capacity races, assignment overrides, exact version references, cancellation.
