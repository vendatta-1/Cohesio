# Catalog & Curriculum — Course and CourseVersion Lifecycle

**Document ID:** COH-DOM-CATALOG-LIFECYCLE  
**Version:** 0.1  
**Status:** Architecture Baseline  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio

---

## 1. Purpose

This document defines the lifecycle and transition rules for Courses and CourseVersions.

It establishes:

- Course lifecycle.
- CourseVersion lifecycle.
- Draft creation and editing.
- Publication and version replacement.
- Retirement and abandonment.
- Course archival.
- Version immutability.
- Offering compatibility.
- Domain events.
- Authorization and auditing requirements.
- Transactional consistency.
- Testing requirements.

The objective is to preserve curriculum history while allowing Academies to maintain and publish new versions without disrupting existing learning activities.

---

## 2. Core Concepts

### 2.1 Course

A Course represents the stable identity of an educational offering within an Academy.

It owns:

- Stable course identity.
- Academy ownership.
- Course code and stable metadata.
- Classification references.
- Visibility configuration.
- Course lifecycle state.
- Version sequence.
- Current published version reference.

A Course is distinct from a CourseOffering.

A Course describes what is taught. A CourseOffering represents a particular delivery of that course.

### 2.2 CourseVersion

A CourseVersion represents a specific revision of a Course's educational definition.

It owns version-specific information, including:

- Version title and description.
- Learning outcomes.
- Curriculum structure.
- Sections.
- Lessons.
- Content blocks.
- Version-specific educational metadata.

A CourseVersion is associated with exactly one Course.

A published CourseVersion is immutable.

### 2.3 Version Ownership

The Course aggregate owns the stable course identity and coordinates version lifecycle transitions.

CourseVersion is independently modeled as an aggregate root for its versioned curriculum data.

The Course aggregate maintains references and lifecycle coordination without duplicating the complete curriculum structure.

Cross-aggregate operations must be coordinated through the application transaction and explicit domain operations.

---

## 3. Course Lifecycle

### 3.1 Course States

The initial Course lifecycle states are:

| State | Description |
|---|---|
| Active | Course is available for permitted catalog operations |
| Archived | Course is withdrawn from normal catalog operations |

A newly created Course begins in `Active`.

A Course can be archived when the Academy no longer intends to offer it for new delivery.

Archiving does not physically delete the Course or its versions.

### 3.2 Course State Transitions

```text
Active
  │
  ▼
Archived
  │
  ▼
Active
```

The return from Archived to Active is permitted only through an explicitly authorized restoration operation.

### 3.3 Archival Rules

Archiving a Course:

- Prevents creation of new CourseOfferings using that Course.
- Prevents creation of new drafts unless an authorized restoration or administrative workflow permits it.
- Preserves all CourseVersions.
- Preserves historical CourseOfferings.
- Does not modify existing enrollments.
- Does not remove learning materials or historical academic records.
- Does not automatically cancel existing offerings.

The Offering module remains responsible for the lifecycle of existing CourseOfferings.

### 3.4 Restoration Rules

Restoring an archived Course:

- Returns the Course to Active.
- Does not automatically publish a new CourseVersion.
- Does not modify existing versions.
- Does not automatically reactivate archived or cancelled offerings.

Restoration requires appropriate authorization and auditing.

---

## 4. CourseVersion Lifecycle

### 4.1 States

The initial CourseVersion lifecycle states are:

| State | Description |
|---|---|
| Draft | Editable version under preparation |
| Published | Approved version available for new offering references |
| Retired | Previously published version no longer available for new offerings |
| Abandoned | Draft permanently discontinued |

### 4.2 State Diagram

```text
                 Publish
       ┌────────────────────────┐
       │                        ▼
     Draft ─────────────────> Published
       │                         │
       │                         │ New version published
       │                         ▼
       │                       Retired
       │
       └────────────────────> Abandoned
                 Abandon
```

Retired and Abandoned are terminal lifecycle states in the initial release.

### 4.3 Transition Rules

| From | To | Allowed |
|---|---|---|
| Draft | Published | Yes, after validation |
| Draft | Abandoned | Yes |
| Published | Retired | Yes, through replacement or explicit retirement |
| Retired | Published | No |
| Abandoned | Draft | No |
| Published | Draft | No |
| Retired | Draft | No |
| Abandoned | Published | No |

A new CourseVersion must be created when further curriculum changes are required after publication.

---

## 5. Versioning Model

### 5.1 Version Number

Each CourseVersion receives a sequential version number within its Course.

Examples:

```text
Course: ASP.NET Core Fundamentals

Version 1
Version 2
Version 3
```

Version numbers are unique within their owning Course.

A version number is never reused, including when a draft is abandoned.

### 5.2 Active Draft Constraint

A Course may have at most one active Draft CourseVersion at a time.

This prevents conflicting curriculum editing workflows.

A Course may simultaneously have:

- One current Published CourseVersion.
- One active Draft CourseVersion.
- Multiple Retired CourseVersions.
- Multiple Abandoned CourseVersions.

### 5.3 Initial Version Creation

Creating a Course establishes its stable identity.

The initial Draft CourseVersion is created as part of the course-creation workflow.

The initial version number is 1.

### 5.4 Subsequent Version Creation

A new Draft CourseVersion may be created when:

- The Course is Active.
- No other active Draft exists.
- The requesting actor has the required permission.

The new version receives the next available sequential version number.

The previously published version remains available while the draft is being prepared.

### 5.5 Abandoned Version Numbers

Abandoning a Draft does not release its version number.

A subsequent draft receives a new version number.

This preserves an unambiguous historical sequence.

---

## 6. Draft Management

### 6.1 Draft Editing

Only Draft CourseVersions are editable.

Authorized Academy users may:

- Update version-specific metadata.
- Add, modify, reorder, and remove learning outcomes.
- Add, modify, reorder, and remove sections.
- Add, modify, reorder, and remove lessons.
- Add, modify, reorder, and remove content blocks.
- Update permitted educational configuration.

All changes must respect the CourseVersion aggregate's invariants.

### 6.2 Draft Validation

A Draft cannot be published until it satisfies publication requirements.

Validation includes:

- Required version metadata.
- Valid language and difficulty configuration.
- Valid curriculum structure.
- Valid section and lesson relationships.
- Valid learning outcomes.
- Valid content-block configuration.
- Valid references to required files or external resources.
- No invalid or incomplete curriculum structures.
- All required publication metadata.

Validation errors must use the shared Result contract.

### 6.3 Draft Abandonment

A Draft may be abandoned when the Academy decides not to publish it.

Abandonment:

- Changes the Draft state to Abandoned.
- Prevents further editing.
- Preserves the version and its history.
- Does not modify the current Published version.
- Allows creation of a subsequent Draft.

Abandoned versions are retained for historical and auditing purposes.

---

## 7. Publication Workflow

### 7.1 Publication Preconditions

A CourseVersion may be published only when:

1. The owning Course is Active.
2. The CourseVersion is Draft.
3. The actor is authorized to publish the Course.
4. The version passes all publication validation.
5. The CourseVersion belongs to the intended Course.
6. The publication operation passes concurrency checks.

### 7.2 Publication Transaction

Publishing a new version is one coordinated application operation.

When a Course already has a current Published version:

1. Validate the new Draft.
2. Identify the current Published version.
3. Transition the previous Published version to Retired.
4. Transition the new Draft to Published.
5. Update the Course's current Published version reference.
6. Record publication metadata.
7. Persist the state changes atomically.
8. Record the relevant Outbox messages.

The transaction must not leave the Course with two current Published versions.

If any part of the operation fails, all state changes must roll back.

### 7.3 Initial Publication

When the Course has no previous Published version:

1. Validate the initial Draft.
2. Transition the Draft to Published.
3. Set the Course's current Published version reference.
4. Record publication metadata.
5. Persist the changes atomically.

### 7.4 Publication Metadata

Publication records should capture:

- Publication timestamp.
- Publishing Actor Reference.
- Published version identifier.
- Version number.
- Relevant publication metadata.

The exact persistence representation is an implementation concern.

### 7.5 Publication Immutability

After publication, a CourseVersion becomes immutable.

The following are prohibited:

- Changing the title or description.
- Changing learning outcomes.
- Adding or removing sections.
- Modifying lessons.
- Modifying content blocks.
- Reordering curriculum elements.
- Changing version-specific educational metadata.

Any required change must be made in a new Draft CourseVersion.

---

## 8. Version Replacement and Retirement

### 8.1 Automatic Retirement

Publishing a new CourseVersion automatically retires the previous current Published version.

This happens within the same transaction as the new publication.

Retirement is not a separate asynchronous operation.

### 8.2 Retired Version Rules

A Retired CourseVersion:

- Cannot be edited.
- Cannot be republished.
- Cannot be selected for a new CourseOffering.
- Remains available for historical references.
- Remains available for existing CourseOfferings that reference it.
- Retains its curriculum and publication history.

### 8.3 Explicit Retirement

An authorized Academy actor may explicitly retire the current Published version when the Course should no longer be available for new offerings.

Explicit retirement:

- Changes the version to Retired.
- Clears the Course's current Published version reference.
- Does not delete the Course.
- Does not automatically archive the Course.
- Does not cancel existing offerings.

A new Draft may subsequently be created and published if the Course remains Active.

---

## 9. CourseOffering Compatibility

### 9.1 Exact Version Reference

Every CourseOffering must reference an exact Published CourseVersion.

It must not reference:

- A Course without a published version.
- A Draft CourseVersion.
- An Abandoned CourseVersion.
- A Retired CourseVersion when creating a new offering.

### 9.2 Existing Offerings

When a new version is published, existing offerings retain their original CourseVersion reference.

Publishing a new version must never silently migrate existing offerings.

### 9.3 Historical Learning Records

Historical records must remain associated with the curriculum version originally delivered.

This includes:

- Enrollments.
- Learning progress.
- Attendance.
- Assessments.
- Submissions.
- Grades.
- Completion records.

Catalog version retirement must not invalidate historical academic records.

### 9.4 Module Ownership

Catalog owns Course and CourseVersion lifecycle.

Offerings owns CourseOffering lifecycle and its reference to the selected published CourseVersion.

Learning and assessment modules own their respective learning and academic records.

Cross-module operations use explicit application contracts and integration events.

---

## 10. Concurrency and Consistency

### 10.1 Concurrent Draft Creation

Concurrent requests to create a Draft for the same Course must not result in multiple active drafts.

The system must enforce the single-active-draft invariant through appropriate application and persistence safeguards.

### 10.2 Concurrent Publication

Concurrent publication requests must not produce inconsistent current-version references.

Publication must use concurrency control and transaction boundaries.

### 10.3 Version Number Allocation

Version numbers must be allocated atomically within the owning Course.

Concurrent operations must not produce duplicate version numbers.

### 10.4 Aggregate Boundaries

Course and CourseVersion are separate aggregate roots.

The application layer coordinates operations that affect both aggregates.

The operation must preserve consistency through a shared transactional Unit of Work.

If separate database transactions or deployments are introduced in the future, the lifecycle design must be revisited rather than assuming distributed atomicity.

---

## 11. Authorization

Lifecycle operations require explicit permissions.

Examples include:

| Operation | Permission |
|---|---|
| Create Course | Catalog.Courses.Create |
| Edit Course metadata | Catalog.Courses.Update |
| Create Draft | Catalog.CourseVersions.Create |
| Edit Draft | Catalog.CourseVersions.Update |
| Abandon Draft | Catalog.CourseVersions.Abandon |
| Publish Version | Catalog.CourseVersions.Publish |
| Retire Version | Catalog.CourseVersions.Retire |
| Archive Course | Catalog.Courses.Archive |
| Restore Course | Catalog.Courses.Restore |

These are proposed permission identifiers; final permission registration and scope rules belong to the Academy IAM authorization model.

Authorization must be evaluated server-side.

Client-provided identifiers, visibility settings, or role names must not establish authorization.

---

## 12. Domain Events

The following domain events are expected.

### Course Events

- CourseCreatedDomainEvent
- CourseArchivedDomainEvent
- CourseRestoredDomainEvent

### CourseVersion Events

- CourseVersionCreatedDomainEvent
- CourseVersionUpdatedDomainEvent
- CourseVersionAbandonedDomainEvent
- CourseVersionPublishedDomainEvent
- CourseVersionRetiredDomainEvent

Events represent completed domain transitions.

They must be raised by the owning aggregate as part of the corresponding state transition.

The publication workflow may produce both:

- CourseVersionRetiredDomainEvent for the previous version.
- CourseVersionPublishedDomainEvent for the new version.

The Course aggregate must also reflect its updated current Published version reference.

Integration events are created only when another module or external system needs to react to the change.

All integration messages must use the transactional Outbox.

---

## 13. Auditing

All persisted Course and CourseVersion entities follow the shared Cohesio entity auditing standard.

Creation and modification metadata include:

- CreatedAtUtc.
- CreatedBy.
- ModifiedAtUtc.
- ModifiedBy.

Lifecycle transitions additionally require sufficient historical audit information.

Publication and retirement records must identify:

- The affected Course.
- The affected CourseVersion.
- The actor.
- The timestamp.
- The operation performed.

Sensitive administrative operations must produce dedicated audit records where required by the platform audit policy.

---

## 14. Failure Handling

Expected lifecycle failures must be represented by Result contracts.

Examples:

```text
Catalog.CourseNotFound
Catalog.CourseArchived
Catalog.CourseVersionNotFound
Catalog.ActiveDraftAlreadyExists
Catalog.CourseVersionNotDraft
Catalog.CourseVersionAlreadyPublished
Catalog.CourseVersionRetired
Catalog.CourseVersionAbandoned
Catalog.CourseVersionInvalidForPublication
Catalog.CourseVersionConcurrencyConflict
Catalog.CourseHasNoPublishedVersion
```

These are proposed stable error-code identifiers.

Unexpected infrastructure failures remain exceptions and are handled by the shared exception-handling infrastructure.

Failed publication must not partially retire or publish versions.

---

## 15. Testing Requirements

### 15.1 Course Lifecycle Tests

Verify:

- Course creation.
- Course archival.
- Course restoration.
- Archived Course restrictions.
- Existing offering preservation.

### 15.2 CourseVersion Lifecycle Tests

Verify:

- Initial Draft creation.
- Sequential version numbering.
- Single active Draft invariant.
- Draft editing.
- Draft abandonment.
- Publication validation.
- Published version immutability.
- Retirement.
- Prohibition of republishing retired versions.

### 15.3 Publication Transaction Tests

Verify:

- Initial publication.
- Replacement publication.
- Automatic retirement of the previous version.
- Correct current Published version reference.
- Rollback when publication fails.
- No partially committed lifecycle transitions.
- Correct domain-event collection.
- Correct Outbox persistence.

### 15.4 Offering Compatibility Tests

Verify:

- New offerings can reference the current Published version.
- New offerings cannot reference Draft versions.
- New offerings cannot reference Retired versions.
- Existing offerings retain their original version after replacement publication.
- Historical academic records remain valid.

### 15.5 Concurrency Tests

Verify:

- Concurrent Draft creation.
- Concurrent version-number allocation.
- Concurrent publication attempts.
- Consistent current Published version reference.
- Appropriate conflict Results.

---

## 16. Architectural Decisions

The following decisions form the lifecycle baseline:

1. A Course has a stable identity independent of its versions.
2. Course and CourseVersion are distinct aggregate roots.
3. A Course may have at most one active Draft.
4. A Course may have at most one current Published version.
5. Version numbers are sequential and never reused.
6. Published versions are immutable.
7. Publishing a new version automatically retires the previous Published version.
8. Publication and retirement occur in one coordinated transaction.
9. Existing CourseOfferings retain their original version references.
10. Retired versions cannot be selected for new offerings.
11. Course archival is independent of version retirement.
12. Historical academic records remain preserved.
13. Lifecycle failures use the shared Result contract.
14. Lifecycle operations require server-side authorization and auditing.

---

## 17. Open Implementation Specifications

The following details require further implementation-level decisions:

- Exact strongly typed ID definitions and EF Core conversions.
- Exact Course and CourseVersion persistence mapping.
- Course and CourseVersion concurrency token strategy.
- Publication transaction and Unit of Work implementation.
- Exact publication validation rules.
- Integration event contracts and consumer responsibilities.
- Final permission registration and scope policies.
- Historical retention and privacy-erasure requirements.

These details must not weaken the lifecycle invariants defined in this document.

---

## 18. Outcome

The Catalog & Curriculum lifecycle preserves educational history while supporting continuous curriculum improvement.

A new CourseVersion can be prepared without disrupting current delivery.

Publication replaces the current version atomically, while existing offerings and academic records remain bound to the version originally selected.

The lifecycle therefore separates curriculum evolution from learning delivery and preserves clear ownership between Catalog, Offerings, and Learning.
