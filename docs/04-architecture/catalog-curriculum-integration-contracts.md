# Catalog & Curriculum — Module Integration Contracts

**Document ID:** COH-ARCH-CATALOG-INTEGRATION  
**Version:** 0.1  
**Status:** Architecture Baseline  
**Bounded Context:** Catalog & Curriculum  
**System:** Cohesio

---

## 1. Purpose

This document defines the integration boundaries and contracts between Catalog & Curriculum and other Cohesio modules.

It establishes:

- Module ownership boundaries.
- Course and CourseVersion references.
- Branch-Course availability ownership.
- Integration events.
- Cross-module communication rules.
- Published curriculum consumption.
- Data consistency expectations.
- Failure handling and testing requirements.

The objective is to preserve module independence while allowing the platform to coordinate learning operations.

---

## 2. Module Ownership

### 2.1 Catalog & Curriculum

Catalog owns:

- Course.
- CourseVersion.
- CourseCategory.
- Subject.
- LearningOutcome.
- Curriculum.
- Section.
- Lesson.
- ContentBlock.
- Course publication and retirement lifecycle.
- Academy-wide Course metadata and classification.

Catalog is the authoritative source for Course identity and published curriculum content.

### 2.2 Tenancy

Tenancy owns:

- Tenant.
- Academy.
- Branch.
- Academy and Branch lifecycle.
- Academy and Branch identity.
- Organizational hierarchy.

Catalog references Academy identity but does not own Academy or Branch records.

### 2.3 Offerings

Offerings owns:

- CourseOffering.
- Branch-Course availability and eligibility.
- Branch-specific availability requests.
- Offering lifecycle.
- Cohort and delivery arrangements, where assigned to this module.
- CourseOffering references to published CourseVersions.

Offerings determines which Academy Courses may be offered at individual Branches.

It does not own the underlying Course or curriculum.

### 2.4 People

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- Person lifecycle and profile information.

Catalog does not assign instructors or manage learner identities.

### 2.5 Files

Files owns:

- File metadata.
- Binary storage.
- File lifecycle.
- File access and processing.

Catalog stores references to files through explicit contracts, not file binaries.

### 2.6 Learning

Learning owns:

- Learner progress.
- Learning activities.
- Learning records.
- Learning delivery state.
- Learner interaction with curriculum.

Learning consumes published curriculum information without taking ownership of Catalog aggregates.

---

## 3. Academy Catalog and Branch Availability

### 3.1 Academy-Wide Catalog

An Academy owns its Catalog.

For example, an Academy may maintain ten Courses:

```text
Academy Catalog
  C1
  C2
  C3
  C4
  C5
  C6
  C7
  C8
  C9
  C10
```

These Courses belong to the Academy, not to individual Branches.

A Course remains an Academy resource regardless of which Branches can deliver it.

### 3.2 Branch-Course Availability

Not every Branch necessarily has the resources, facilities, instructors, or operational capacity to deliver every Academy Course.

Therefore, each Branch may have a different set of available Courses.

Example:

```text
Academy
│
├── Branch A
│   ├── C1
│   ├── C2
│   ├── C3
│   ├── C9
│   └── C10
│
└── Branch B
    ├── C2
    ├── C3
    ├── C5
    ├── C9
    └── C10
```

Branch-Course availability is a separate relationship from Course ownership.

### 3.3 Availability Ownership

The Offerings module owns Branch-Course availability.

The relationship must reference:

- AcademyId.
- BranchId.
- CourseId.

The relationship represents whether a Course is authorized and available for delivery at a particular Branch.

It does not represent an actual running CourseOffering.

The precise aggregate structure and lifecycle will be defined in the Offerings domain model.

### 3.4 Availability Governance

The Academy controls which Courses may be made available at its Branches.

Initial governance rules:

1. An authorized Academy administrator may enable a Course for a Branch.
2. A Branch Manager may request that a Course become available.
3. A Branch Manager cannot independently approve or activate the request unless explicitly granted the appropriate Academy authority.
4. Availability changes must be authorized and audited.
5. A Branch may have a different availability set from every other Branch.
6. A Course may be unavailable at a Branch without being archived or deleted from the Academy Catalog.

### 3.5 Availability and Actual Delivery

The following concepts must remain separate:

| Concept | Meaning | Owner |
|---|---|---|
| Course | Academy-owned educational product | Catalog |
| Branch-Course availability | Permission and readiness to offer a Course at a Branch | Offerings |
| CourseOffering | Actual delivery instance | Offerings |

An available Course does not imply that an active Offering exists.

An Offering must satisfy the applicable Branch availability and Course publication requirements.

---

## 4. Course References

### 4.1 Course Identity

Other modules reference a Course using its stable CourseId.

A CourseId identifies the Academy-owned Course, not a particular curriculum version.

Cross-module references must use explicit identifiers and contracts.

Other modules must not reference Catalog's internal entity classes.

### 4.2 CourseVersion Identity

A CourseVersionId identifies one specific version of a Course.

CourseOfferings must reference the exact Published CourseVersion they deliver.

The reference must not be replaced implicitly when a newer version is published.

### 4.3 Version Stability

Publishing a newer CourseVersion must not silently change existing Offerings.

For example:

```text
Course C1
  ├── Version 1 — Retired
  └── Version 2 — Published

Offering A
  └── References Version 1

Offering B
  └── References Version 2
```

Both Offerings retain their original version references.

Any future Offering migration to another CourseVersion must be an explicit business operation owned by the relevant module.

---

## 5. Catalog Contracts

Catalog exposes explicit contracts for other modules.

Potential contract groups include:

### 5.1 Course Reference Contract

Provides stable Course information required by consuming modules.

Conceptual fields:

```csharp
public sealed record CourseReference(
    Guid CourseId,
    Guid AcademyId,
    string Code,
    string Title
);
```

The contract must not expose mutable aggregate internals.

### 5.2 Published CourseVersion Reference

Provides the identity and publication information of a specific CourseVersion.

Conceptual fields:

```csharp
public sealed record PublishedCourseVersionReference(
    Guid CourseId,
    Guid CourseVersionId,
    Guid AcademyId,
    int VersionNumber,
    DateTimeOffset PublishedAtUtc
);
```

The exact shared strongly typed ID representation will follow the Cohesio BuildingBlocks standards.

### 5.3 Published Curriculum Contract

Provides curriculum information required by consuming modules.

It may include:

- CourseVersion identity.
- Course metadata.
- Learning outcomes.
- Sections.
- Lessons.
- Content block references.
- Ordering information.
- Supported language.
- Educational metadata.

The contract must represent a specific published version.

It must not expose mutable Draft state to ordinary consumers.

### 5.4 Contract Evolution

Integration contracts must be explicitly versioned or evolved through backward-compatible changes.

A breaking contract change requires a coordinated migration plan.

Internal Catalog domain model changes must not automatically become public integration contract changes.

---

## 6. Integration Events

Catalog publishes integration events for meaningful business transitions.

Events must be explicit contracts, not leaked internal domain events.

### 6.1 CoursePublishedIntegrationEvent

Published when a CourseVersion becomes Published.

Conceptual payload:

```csharp
public sealed record CoursePublishedIntegrationEvent(
    Guid EventId,
    Guid AcademyId,
    Guid CourseId,
    Guid CourseVersionId,
    int VersionNumber,
    DateTimeOffset PublishedAtUtc
);
```

Consumers may use this event to:

- Update Course availability projections.
- Make the version discoverable to authorized consumers.
- Prepare delivery-related read models.
- Notify relevant downstream workflows.

The event does not automatically create a CourseOffering.

### 6.2 CourseArchivedIntegrationEvent

Published when a Course is archived.

Consumers may use this event to:

- Prevent creation of new Offerings.
- Update discovery projections.
- Apply relevant operational restrictions.

Existing Offerings and learning records are not automatically deleted or cancelled.

### 6.3 CourseRestoredIntegrationEvent

Published when an archived Course is restored.

Consumers may use this event to update relevant projections.

Restoration does not automatically enable the Course at every Branch.

Branch availability remains independently governed by Offerings.

### 6.4 CourseVersionRetiredIntegrationEvent

Published when a CourseVersion is retired.

Consumers may use this event to prevent new Offerings from selecting the retired version.

Existing Offerings retain their original version reference.

### 6.5 Event Payload Rules

Integration event payloads should contain only information required by consumers.

They must not include:

- Credentials.
- Internal database entities.
- Unnecessary personal information.
- Mutable aggregate object graphs.
- Internal infrastructure details.

Events must include stable identifiers and sufficient context for reliable processing.

---

## 7. Consumer Responsibilities

### 7.1 Offerings

Offerings consumes Catalog contracts to:

- Identify Academy Courses.
- Retrieve eligible Published CourseVersions.
- Validate Course and CourseVersion references.
- Create CourseOfferings referencing exact versions.
- Prevent new Offerings from using archived Courses or retired versions.

Offerings independently manages Branch-Course availability.

Before creating an Offering, it must verify:

1. The Branch belongs to the expected Academy.
2. The Course belongs to that Academy.
3. The Course is eligible for offering.
4. The selected CourseVersion is Published and eligible.
5. The Course is available at the Branch.
6. The caller is authorized to create the Offering.

Catalog does not directly manipulate Branch availability.

### 7.2 Learning

Learning consumes published curriculum contracts.

It uses the exact CourseVersion associated with the relevant delivery context.

Learning records must retain sufficient version identity to preserve historical correctness.

### 7.3 Files

Catalog references Files resources through explicit identifiers and access contracts.

A file reference does not automatically grant access to the file.

File access must be independently authorized by Files.

### 7.4 People

Catalog does not need direct ownership or management of People records.

When an Offering or Learning workflow requires an instructor or learner, the responsible module coordinates with People and Academy IAM.

---

## 8. Cross-Module Communication

### 8.1 Communication Rules

Modules must communicate through:

- Explicit application contracts.
- Published integration events.
- Authorized query interfaces.
- Shared technical abstractions where genuinely appropriate.

Modules must not:

- Access another module's repositories directly.
- Modify another module's aggregates.
- Read or write another module's internal tables.
- Share internal domain entity types.
- Treat integration events as authorization grants.

### 8.2 Synchronous Communication

Synchronous queries may be used when an operation requires authoritative information immediately.

For example, Offering creation may need to verify that a selected CourseVersion is currently eligible.

The consuming module must handle unavailable dependencies explicitly.

### 8.3 Asynchronous Communication

Integration events are used for downstream reactions and projections.

Asynchronous processing must assume at-least-once delivery.

Consumers must be idempotent and tolerate duplicate events.

---

## 9. Consistency and Failure Handling

### 9.1 Catalog Transaction Boundary

Catalog owns its aggregate transactions.

Publishing a CourseVersion must atomically persist:

- New Published CourseVersion state.
- Previous Published CourseVersion retirement, when applicable.
- Course current Published version reference.
- Relevant Outbox messages.

### 9.2 Cross-Module Consistency

Cross-module workflows do not rely on distributed ACID transactions.

The platform uses:

- Transactional Outbox.
- Inbox processing.
- Idempotent consumers.
- Retry policies.
- Dead-letter handling.
- Reconciliation.

### 9.3 Stale Projections

A consumer projection may temporarily lag behind Catalog.

For operations requiring authoritative current state, the consumer must use an appropriate synchronous contract or another explicitly agreed consistency mechanism.

A stale projection must not silently authorize an operation that requires current authoritative validation.

### 9.4 Availability Changes

Changing Branch-Course availability must not mutate Catalog Course lifecycle state.

For example:

- Disabling C1 at Branch A does not archive C1.
- Disabling C1 at Branch A does not disable C1 at Branch B.
- Disabling C1 at Branch A does not delete its historical Offerings.
- Re-enabling C1 does not automatically create an Offering.

The Offerings module owns the operational consequences of availability changes.

---

## 10. Security Boundaries

All cross-module contracts must preserve Academy isolation.

Consumers must validate:

- Academy identity.
- Resource ownership.
- Applicable permissions.
- Resource lifecycle eligibility.

Integration events do not grant permission to access their referenced resources.

A consumer must not trust an event alone as proof that the current actor is authorized to perform an operation.

Branch-Course availability changes require appropriate Academy-scoped or delegated authorization.

Branch Managers may request availability changes but cannot bypass the Academy's approval policy.

---

## 11. Testing Requirements

### 11.1 Contract Tests

Verify:

- Contract fields and semantics.
- Backward compatibility.
- Identifier correctness.
- Academy context propagation.
- Published version identity.

### 11.2 Catalog Integration Tests

Verify:

- Course publication emits the expected event.
- Course archival emits the expected event.
- Course restoration does not enable every Branch automatically.
- Version retirement does not change existing Offering references.
- Outbox messages are committed atomically with Catalog changes.

### 11.3 Offerings Integration Tests

Verify:

- A Branch can offer only eligible Academy Courses.
- Different Branches can have different Course availability sets.
- Branch Managers cannot independently approve their own availability requests without authority.
- Disabling a Course at one Branch does not affect another Branch.
- An available Course does not imply an active Offering.
- New Offerings cannot select retired or unpublished versions.
- Existing Offerings preserve their exact CourseVersion references.

### 11.4 Failure Tests

Verify:

- Duplicate event processing is safe.
- Consumer failures are retried.
- Outbox dispatch failures do not lose committed events.
- Stale projections do not bypass authoritative checks.
- Cross-Academy references are rejected.

---

## 12. Architectural Constraints

1. Catalog owns Academy Courses and curriculum.
2. Offerings owns Branch-Course availability.
3. Offerings owns actual CourseOfferings.
4. Branches do not own Academy Courses.
5. Branch availability does not imply an active Offering.
6. Academy administrators control Branch-Course availability.
7. Branch Managers may request availability but cannot bypass Academy authorization.
8. Every CourseOffering references an exact CourseVersion.
9. Publishing a new version does not silently migrate existing Offerings.
10. Cross-module communication uses explicit contracts.
11. Integration events are delivered through the Outbox.
12. Consumers are idempotent.
13. No distributed ACID transaction is required between modules.
14. Course visibility never replaces authorization.
15. Disabling availability at one Branch does not affect other Branches.

---

## 13. Outcome

Catalog remains the authoritative owner of Academy Courses and published curriculum.

Offerings manages which Courses each Branch may deliver and the actual delivery instances.

This separation allows an Academy to maintain one unified Catalog while supporting different operational capabilities across its Branches.

It preserves Course ownership, Branch autonomy within Academy governance, historical curriculum consistency, and module independence.
