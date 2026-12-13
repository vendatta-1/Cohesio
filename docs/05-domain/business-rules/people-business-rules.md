# People — Business Rules Catalogue

**Module:** People
**Status:** Domain baseline established
**Version:** 0.1

## 1. Rule Format

Each rule defines:
- Rule identifier.
- Business requirement.
- Enforcement responsibility.
- Expected behavior.

Error codes are proposed stable identifiers and must be registered in the shared error catalogue.

## 2. Person Identity Rules

### PPL-001 — Academy-scoped Person

Every Person belongs to exactly one Academy.

- Enforcement: Domain, Application, and Academy database isolation.
- Error: `people.person.academy_required`.

### PPL-002 — Person is not an IAM account

A Person is a People-domain profile, not an authentication account.

- Enforcement: Module boundaries.
- People must not store passwords, credential hashes, tokens, or external provider secrets.

### PPL-003 — Person may exist without an account

A Person may exist without an Academy IAM account.

- Enforcement: Domain model.
- The optional association must not be treated as mandatory during Person creation.

### PPL-004 — No automatic cross-Academy identity merge

People records from different Academies must not be automatically merged based on matching names, email addresses, phone numbers, or other personal attributes.

- Enforcement: Identity resolution workflow.
- Error: `people.identity.merge_requires_review`.

### PPL-005 — No automatic same-Academy merge

Potential duplicate Person records must not be merged automatically without an explicit, authorized, auditable workflow.

- Enforcement: Application and audit.

## 3. Account Association Rules

### PPL-006 — Optional one-to-one association

A Person may be associated with at most one AcademyUser in the same Academy.

- Enforcement: Domain/Application + unique database constraint.
- Error: `people.person.account_already_linked`.

### PPL-007 — One account cannot represent multiple Persons in one Academy

An AcademyUser association must not link one account to multiple Person records within the same Academy.

- Enforcement: Application + unique constraint on the association reference.

### PPL-008 — IAM owns account lifecycle

People must not directly change account credentials, authentication state, roles, or permissions.

- Enforcement: Academy IAM contract.

### PPL-009 — Account association requires explicit coordination

Creating, linking, unlinking, or changing a Person-to-AcademyUser association must use an explicit workflow with appropriate authorization and audit.

- Enforcement: Application + IAM integration contract.

## 4. Profile Rules

### PPL-010 — Optional StudentProfile

A Person may have no StudentProfile or one StudentProfile.

- Enforcement: Person aggregate + unique `PersonId` constraint.

### PPL-011 — Optional InstructorProfile

A Person may have no InstructorProfile or one InstructorProfile.

- Enforcement: Person aggregate + unique `PersonId` constraint.

### PPL-012 — Profiles may coexist

A Person may have both StudentProfile and InstructorProfile simultaneously.

- Enforcement: Domain model.
- Do not model Student and Instructor as mutually exclusive Person types.

### PPL-013 — Profile is not a role

Creating a StudentProfile or InstructorProfile does not automatically assign an IAM role.

- Enforcement: Separation of People and Academy IAM.

### PPL-014 — Profile is not an academic relationship

Creating a StudentProfile does not enroll a Person in an Offering or Cohort.

- Enforcement: Enrollment boundary.

### PPL-015 — Instructor profile is not a teaching assignment

Creating an InstructorProfile does not automatically assign the Person to an Offering or Cohort.

- Enforcement: Course Offerings boundary.

## 5. Lifecycle Rules

### PPL-016 — Suspension preserves profile history

Suspending a Person must preserve:
- Person identity.
- StudentProfile.
- InstructorProfile.
- Existing account association history.
- Historical references held by other modules.

- Enforcement: Domain/Application.

### PPL-017 — Profile lifecycle is distinct

Person, StudentProfile, and InstructorProfile lifecycle states are separate.

- Enforcement: Domain model.
- Do not use a single Boolean property to represent all lifecycle dimensions.

### PPL-018 — Reactivation is explicit

Reactivating a Person does not automatically reactivate every associated profile or restore an Academy IAM account.

- Enforcement: Application workflows.

### PPL-019 — Other modules own their historical consequences

People publishes relevant lifecycle events. Enrollment, Course Offerings, Attendance, Assessments, and Learning decide how those events affect their own records.

- Enforcement: Integration contracts.

## 6. Privacy and Data Rules

### PPL-020 — Personal data minimization

Only personal information required for a documented business purpose may be collected.

- Enforcement: Requirements, Application, and security controls.

### PPL-021 — No unnecessary sensitive attributes

Sensitive personal attributes must not be introduced without an approved requirement, privacy classification, and access policy.

- Enforcement: Data governance.

### PPL-022 — Restricted profile access

Personal profile data must not be exposed through unrestricted Academy directory queries.

- Enforcement: Authorization and query design.

### PPL-023 — Audit sensitive changes

Sensitive profile changes must be traceable through appropriate audit records.

- Enforcement: Shared audit infrastructure and People workflows.

## 7. Integration Rules

### PPL-024 — Explicit IAM integration

People and Academy IAM communicate through explicit contracts and integration events.

- Neither module may directly mutate the other's persistence model.

### PPL-025 — Reliable event publication

People integration events must be persisted through Outbox in the same local transaction as the originating change.

### PPL-026 — Idempotent event consumption

Consumers must handle duplicate delivery safely.

- Enforcement: Inbox/idempotency infrastructure.

### PPL-027 — Eventual consistency is explicit

People and IAM association workflows must tolerate eventual consistency and provide reconciliation for unresolved operations.

- No distributed ACID transaction is assumed.

### PPL-028 — Events minimize personal information

Integration events should carry identifiers and only the personal information required by the consumer's approved contract.

- Enforcement: Integration contract review.

## 8. Enforcement Ownership

| Concern | Enforcement owner |
|---|---|
| Person identity and profile invariants | People Domain |
| Profile creation and lifecycle workflows | People Application |
| Authentication and account security | Academy IAM |
| Roles and permissions | Academy IAM |
| Academy isolation | Platform architecture + Academy context |
| Enrollment membership | Enrollment |
| Instructor assignments | Course Offerings |
| Attendance records | Attendance |
| Assessment results | Assessments |
| Learning progress | Learning |
| Reliable event publication | Outbox infrastructure |
| Duplicate event protection | Inbox/idempotency infrastructure |
| Personal data access | Authorization and privacy controls |

## 9. Required Test Coverage

At minimum, tests must cover:

- Person creation with and without an AcademyUser association.
- Preventing duplicate Person-to-AcademyUser associations.
- Creating StudentProfile independently.
- Creating InstructorProfile independently.
- Allowing both profiles on the same Person.
- Preventing duplicate StudentProfile for one Person.
- Preventing duplicate InstructorProfile for one Person.
- Preventing cross-Academy identity resolution.
- Preventing automatic identity merges.
- Suspending a Person while preserving profiles and history.
- Reactivation without automatic restoration of unrelated states.
- IAM integration failure and reconciliation.
- Outbox atomicity and duplicate event consumption.
- Authorization for personal profile fields.

## 10. Decisions Requiring Explicit Confirmation

The following must be finalized before implementation if they are required by the product:

- Exact Person name structure and localization requirements.
- Whether email and phone are stored as Person attributes or managed through another contact model.
- Whether a Person may have multiple contact methods.
- Student number generation and uniqueness policy.
- Instructor qualifications and certification model.
- Profile image storage and retention.
- Personal data retention and erasure rules.
- Exact lifecycle enum members and transitions.
- Whether a Person may be created through self-registration, invitation, or administrator entry in each Academy workflow.

Do not create speculative entities for these decisions before requirements are approved.
