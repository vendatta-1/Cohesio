# Course Offerings & Delivery — Software Requirements Specification

**Document ID:** COH-SRS-OFFERINGS
**Version:** 0.1
**Status:** Initial Approved Baseline
**Module:** Course Offerings
**System:** Cohesio
**Bounded Context:** Academy Course Delivery

---

## 1. Purpose

This document defines the functional and non-functional requirements for the Course Offerings module.

The module is responsible for organizing and managing the delivery of published Academy courses across Academy branches.

It establishes the distinction between:

- Academy-owned Courses.
- Published CourseVersions.
- Branch Course Availability.
- CourseOfferings.
- Cohorts.
- Delivery schedules.
- Instructor assignments.

The module transforms published educational content into organized delivery opportunities.

It does not own course authoring, learner enrollment, attendance records, assessments, or learning progress.

---

## 2. Business Context

An Academy may own multiple courses and operate multiple branches.

Not every branch necessarily has the resources or authority to deliver every Academy course.

For example:

An Academy owns ten courses:

- C1 through C10.

Branch A has availability for:

- C1, C2, C3, C9, C10.

Branch B has availability for:

- C2, C3, C5, C9, C10.

This availability does not mean that either branch is currently delivering all those courses.

A branch may have a course available without having an active CourseOffering.

When an Academy decides to deliver a course, it creates a CourseOffering referencing a specific published CourseVersion.

The Offering may contain one or more Cohorts with their own delivery arrangements.

---

## 3. Goals

The module must:

1. Manage course availability across branches.
2. Create and manage concrete CourseOfferings.
3. Preserve the exact published CourseVersion used by each Offering.
4. Organize Offerings into Cohorts.
5. Support independent cohort schedules.
6. Support instructor assignments.
7. Support delivery modes.
8. Enforce offering capacity and delivery constraints.
9. Manage Offering and Cohort lifecycles.
10. Preserve historical delivery records.
11. Provide consistent authorization and auditability.
12. Integrate with other modules through explicit contracts.

---

## 4. Scope

### 4.1 Included

- Branch Course Availability.
- Availability requests and approval workflows.
- CourseOffering creation and management.
- CourseVersion references.
- Cohort creation and management.
- Cohort scheduling.
- Instructor assignment.
- Delivery mode configuration.
- Capacity configuration.
- Offering publication and lifecycle management.
- Cohort lifecycle management.
- Offering cancellation and completion.
- Module authorization.
- Persistence consistency.
- Integration contracts.
- Testing requirements.

### 4.2 Excluded

The following responsibilities belong to other modules or future milestones:

- Course authoring and curriculum management.
- CourseVersion publication.
- Student self-registration.
- Enrollment and admission.
- Learner membership in cohorts.
- Attendance recording.
- Assignment submission.
- Assessment and grading.
- Learning progress tracking.
- Certificate issuance.
- Payment processing and financial settlement.
- Video conferencing implementation.
- Advanced analytics and reporting.

The Course Offerings module may expose contracts needed by these modules without owning their business data.

---

## 5. Domain Concepts

### 5.1 Branch Course Availability

Represents whether a Course is authorized and available for delivery within a specific Branch.

It is independent of actual CourseOffering creation.

### 5.2 CourseOffering

Represents a concrete delivery instance of a published CourseVersion within an Academy Branch.

It owns the overall delivery lifecycle and offering-level configuration.

### 5.3 Cohort

Represents an organized delivery group within a CourseOffering.

A Cohort may have:

- Its own schedule.
- Its own instructors.
- Its own capacity.
- Its own delivery arrangements.
- Its own lifecycle.

Cohort membership and learner enrollment are owned by the Enrollment module.

### 5.4 Published CourseVersion

An immutable published curriculum version owned by Catalog & Curriculum.

CourseOffering references its exact identity.

The Offering must not silently switch to another CourseVersion when a new version is published.

---

## 6. Business Requirements

### BR-001 — Academy Course Ownership

An Academy owns its Courses through the Catalog & Curriculum module.

Course Offerings must not create or own Academy Courses.

### BR-002 — Branch Availability

An Academy Course may be available in one Branch and unavailable in another.

Branch Course Availability must be managed independently for each Branch.

### BR-003 — Availability Authorization

Only appropriately authorized Academy administrators may approve or activate Branch Course Availability.

A Branch Manager may request availability when permitted but cannot approve their own request without the required authorization.

### BR-004 — Availability Does Not Imply Delivery

An available Course does not automatically create a CourseOffering.

### BR-005 — Offering Version Stability

Each CourseOffering must reference one exact published CourseVersion.

That reference remains stable throughout the Offering's lifetime.

### BR-006 — Offering and Cohort Separation

CourseOffering and Cohort represent separate business concepts and must be modeled independently.

### BR-007 — Multiple Cohorts

A CourseOffering may contain multiple Cohorts.

Each Cohort may have independent delivery arrangements.

### BR-008 — Historical Preservation

Historical Offerings and Cohorts must be preserved.

Ordinary lifecycle operations must not physically delete delivery history.

### BR-009 — Academy Isolation

All delivery data belongs to its Academy context.

An Academy must not access another Academy's delivery records without an explicitly approved cross-boundary integration.

---

## 7. Functional Requirements

### 7.1 Branch Course Availability

**FR-001:** The system shall allow authorized administrators to make an Academy Course available to a Branch.

**FR-002:** The system shall allow authorized administrators to suspend or deactivate Branch Course Availability.

**FR-003:** The system shall maintain availability independently for each Branch.

**FR-004:** The system shall allow authorized users to view available Courses for a Branch.

**FR-005:** The system shall allow authorized Branch Managers to submit availability requests when permitted.

**FR-006:** The system shall allow authorized Academy administrators to approve or reject availability requests.

**FR-007:** The system shall record the actor and timestamp associated with availability decisions.

**FR-008:** The system shall prevent creating new Offerings when the relevant Branch Course Availability is inactive.

**FR-009:** Deactivating availability shall not automatically cancel existing Offerings.

**FR-010:** The system shall distinguish between an availability request and an approved availability record.

### 7.2 Course Offering Management

**FR-011:** The system shall allow authorized users to create a CourseOffering for an available Course.

**FR-012:** Every CourseOffering shall belong to exactly one Academy Branch.

**FR-013:** Every CourseOffering shall reference exactly one Course and one published CourseVersion.

**FR-014:** The referenced CourseVersion shall belong to the referenced Course.

**FR-015:** The system shall reject references to Draft, Retired, or Abandoned CourseVersions.

**FR-016:** The system shall allow authorized users to configure Offering details.

**FR-017:** The system shall support Offering titles or display names when they differ from the original Course title.

**FR-018:** The system shall support delivery descriptions and operational notes.

**FR-019:** The system shall allow authorized users to schedule, publish, activate, complete, cancel, or otherwise transition an Offering according to its lifecycle.

**FR-020:** The system shall prevent new Offerings for archived Courses.

**FR-021:** The system shall preserve existing Offerings when a Course is archived.

### 7.3 Cohort Management

**FR-022:** The system shall allow authorized users to create Cohorts within a CourseOffering.

**FR-023:** A Cohort shall belong to exactly one CourseOffering.

**FR-024:** A CourseOffering may contain multiple Cohorts.

**FR-025:** Each Cohort shall have an identifiable name or code within its Offering.

**FR-026:** The system shall support independent Cohort capacity.

**FR-027:** The system shall support independent Cohort schedules.

**FR-028:** The system shall support independent Cohort instructor assignments.

**FR-029:** The system shall allow authorized users to change Cohort lifecycle state according to defined transition rules.

**FR-030:** The system shall preserve Cohort history when a Cohort is completed or cancelled.

**FR-031:** The system shall prevent creation of new Cohorts under an Offering that does not permit additional delivery groups.

### 7.4 Scheduling

**FR-032:** The system shall support Offering-level delivery date ranges.

**FR-033:** The system shall support Cohort-specific schedules.

**FR-034:** Scheduling shall support explicit time zones.

**FR-035:** Scheduled sessions shall identify their start and end times.

**FR-036:** The system shall validate that a session has a valid start and end time.

**FR-037:** The system shall detect conflicting schedules according to the applicable resource and scheduling rules.

**FR-038:** The system shall support schedule modifications by authorized users.

**FR-039:** Schedule changes shall be auditable.

**FR-040:** The system shall preserve historical schedule information where required for operational accountability.

### 7.5 Instructor Assignment

**FR-041:** The system shall allow authorized users to assign eligible instructors to Offerings or Cohorts.

**FR-042:** An instructor assignment shall reference an existing Academy instructor identity or profile through an approved People contract.

**FR-043:** The system shall validate instructor eligibility and active status.

**FR-044:** The system shall support multiple instructors where the delivery arrangement permits them.

**FR-045:** The system shall support assignment roles such as Lead Instructor and Assistant Instructor where applicable.

**FR-046:** The system shall allow authorized users to modify or terminate assignments.

**FR-047:** Assignment changes shall be auditable.

**FR-048:** Instructor assignment shall not automatically create an Instructor profile or grant an Academy role.

### 7.6 Delivery Configuration

**FR-049:** The system shall support Online, InPerson, and Hybrid delivery modes.

**FR-050:** Delivery configuration shall support relevant physical location details for in-person delivery.

**FR-051:** Online delivery may reference an external or separately managed meeting resource.

**FR-052:** The module shall not own video conferencing infrastructure.

**FR-053:** Hybrid delivery shall support both physical and online delivery information where required.

### 7.7 Capacity

**FR-054:** An Offering or Cohort may define a maximum capacity.

**FR-055:** Capacity must be a positive value when configured.

**FR-056:** An unspecified capacity shall represent an explicitly configured unlimited-capacity policy, not an accidental missing value.

**FR-057:** Enrollment availability and capacity consumption shall ultimately be enforced by the Enrollment module.

**FR-058:** Course Offerings shall expose capacity configuration and relevant information through explicit integration contracts.

### 7.8 Search and Retrieval

**FR-059:** The system shall support retrieving Offerings by Academy Branch.

**FR-060:** The system shall support filtering Offerings by Course, CourseVersion, lifecycle state, delivery mode, and date range.

**FR-061:** The system shall support retrieving Cohorts by Offering.

**FR-062:** The system shall support paginated retrieval of Offering and Cohort collections.

**FR-063:** Queries shall respect the caller's Academy and Branch authorization scope.

---

## 8. Lifecycle Requirements

### 8.1 Course Availability

The initial availability lifecycle shall support:

- PendingApproval.
- Available.
- Suspended.
- Unavailable.

The exact transitions and request cancellation behavior shall be defined in the Lifecycle Model.

### 8.2 CourseOffering

The initial lifecycle shall support:

- Draft.
- Scheduled.
- Published.
- Active.
- Completed.
- Cancelled.

The final transition rules, including reopening and exceptional cancellation cases, shall be specified in the Lifecycle Model.

### 8.3 Cohort

The initial lifecycle shall support:

- Draft.
- Scheduled.
- Published.
- Active.
- Completed.
- Cancelled.

Cohort transitions must respect the parent Offering lifecycle.

A Cohort must not become Active if its parent Offering is not eligible for delivery.

---

## 9. Authorization Requirements

**AR-001:** All operations must enforce the established Academy IAM authorization model.

**AR-002:** Course availability management requires the appropriate Academy-level or delegated permission.

**AR-003:** Branch-scoped users must not manage availability outside their authorized Branch scope.

**AR-004:** Availability approval requires an explicit permission.

**AR-005:** Offering creation and lifecycle transitions require appropriate permissions.

**AR-006:** Cohort management requires appropriate Offering or Branch scope.

**AR-007:** Instructor assignment requires appropriate permission and instructor eligibility.

**AR-008:** Read access must respect Academy and Branch boundaries.

**AR-009:** Client-provided Academy, Branch, Course, and Offering identifiers must never establish authorization.

**AR-010:** Unauthorized access to another Academy's records must fail closed.

Detailed permission definitions belong in the module Authorization Model.

---

## 10. Integration Requirements

### 10.1 Catalog & Curriculum

The module must obtain:

- Course identity.
- Course lifecycle state.
- Published CourseVersion identity.
- CourseVersion publication state.
- Course and version ownership relationship.

Catalog remains the source of truth for course authoring and publication.

### 10.2 Tenancy

The module must use established Academy and Branch identity and lifecycle information.

Tenancy remains the source of truth for Academy and Branch ownership and status.

### 10.3 People and Academy IAM

The module must use approved contracts to validate instructor identities, profiles, and relevant eligibility.

It must not own credentials, global roles, or Instructor profile lifecycle.

### 10.4 Enrollment

The module must expose Offering and Cohort information required for enrollment.

Enrollment owns learner membership, admission, and enrollment lifecycle.

### 10.5 Learning

The module must provide the exact CourseVersion and delivery context required by Learning.

Learning owns learner progress and learning activity records.

### 10.6 Communication and Meetings

The module may expose scheduling and delivery information needed by meeting and communication capabilities.

It does not own real-time communication or conferencing infrastructure.

---

## 11. Audit Requirements

The module must preserve audit metadata for persisted entities according to the shared Entity, Aggregate, and Auditing Standard.

Business-sensitive operations must additionally produce appropriate immutable audit records.

Examples include:

- Availability approval and suspension.
- Offering publication and cancellation.
- Cohort publication and cancellation.
- Instructor assignment and removal.
- Schedule modifications.
- Capacity changes.

Audit records must identify the actor, context, operation, and relevant timestamp.

---

## 12. Non-Functional Requirements

### NFR-001 — Tenant Isolation

Academy delivery records must remain isolated.

### NFR-002 — Consistency

Offering creation and lifecycle transitions must preserve required domain invariants.

### NFR-003 — Concurrency

Concurrent modifications must not violate lifecycle, capacity configuration, or assignment constraints.

### NFR-004 — Reliability

Important state changes must integrate with the approved Outbox and Inbox architecture where cross-module communication is required.

### NFR-005 — Auditability

Business-sensitive changes must be traceable.

### NFR-006 — Performance

Search and retrieval operations must support pagination and appropriate database indexing.

### NFR-007 — Time Zone Correctness

Schedules must preserve explicit time-zone context and use unambiguous UTC instants for persisted event times.

### NFR-008 — Extensibility

The design must allow future delivery arrangements without coupling the core Offering model to a specific conferencing provider.

### NFR-009 — Consistent Contracts

All Application use cases must follow the shared Result contract.

All public endpoints must follow the standardized API response contract.

---

## 13. Acceptance Criteria

The milestone is acceptable when:

1. A Course can be available in one Branch and unavailable in another.
2. Availability does not automatically create an Offering.
3. An authorized administrator can approve availability requests.
4. A Branch Manager cannot approve requests without permission.
5. An Offering references an exact published CourseVersion.
6. An Offering cannot reference a Draft or Retired CourseVersion.
7. Publishing a newer CourseVersion does not modify existing Offerings.
8. An Offering can contain multiple Cohorts.
9. Cohorts can have independent schedules and instructor assignments.
10. An Offering cannot be created for an unavailable Branch Course.
11. Archiving a Course prevents new Offerings without destroying historical Offerings.
12. Offering and Cohort lifecycle transitions are enforced.
13. Instructor assignments are validated against approved People contracts.
14. Enrollment remains owned by the Enrollment module.
15. Academy and Branch authorization is enforced.
16. All Application use cases return standardized Result contracts.
17. All public endpoints use the shared API response contract.
18. Business-sensitive changes are auditable.
19. Persistence constraints and concurrency behavior are tested.
20. Module integration contracts are explicit and versionable.

---

## 14. Open Design Decisions

The following details must be resolved in the Domain Model, Lifecycle Model, or subsequent architecture documents:

1. Whether availability requests require approval in every Academy or can be automatically approved by Academy policy.
2. Whether an Offering can be delivered directly without explicitly creating Cohorts.
3. Whether instructor assignments can exist at Offering level and be inherited by Cohorts.
4. Whether schedule sessions are independent entities or part of a dedicated scheduling subdomain.
5. Whether capacity is enforced at Offering level, Cohort level, or both.
6. How resource conflicts are detected across instructors, rooms, and other scheduled resources.
7. Whether published Offerings allow controlled edits or require revision records.
8. How cancellation affects dependent Enrollment records.
9. Whether a Cohort can be transferred between Offerings.
10. Whether an Offering can operate across multiple Branches. The initial baseline assumes exactly one Branch per Offering.

These decisions must be resolved before implementation of the affected capabilities.

---

## 15. Out of Scope for This SRS

This SRS does not define:

- Enrollment aggregate design.
- Learner membership in Cohorts.
- Attendance and absence rules.
- Assessment and grading workflows.
- Course content authoring.
- Real-time communication infrastructure.
- Billing and payment processing.
- Certificate generation.
- Advanced reporting.

These responsibilities remain with their respective modules and future milestones.

---

## 16. Outcome

The Course Offerings module provides the operational structure for delivering Academy-owned published courses across branches.

It separates course ownership, branch availability, actual delivery instances, and learner grouping.

This separation allows Cohesio to support different Academy and Branch delivery capabilities without duplicating Catalog ownership or coupling course delivery to enrollment and learning processes.
