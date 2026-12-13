# People Module — Software Requirements Specification

**Document ID:** COH-SRS-PEO
**Version:** 0.2
**Status:** Draft
**Last Updated:** 2026-12-11
**Module:** People
**Bounded Context:** People Management

## 1. Purpose

The People module manages the human identities and personal information represented within an Academy.

It provides the foundation for representing students, instructors, administrators, and other people who participate in Academy operations.

The module is responsible for Person records and specialized personal profiles.

It does not own authentication credentials, roles, permissions, enrollment, teaching assignments, attendance, grades, or learning progress.

## 2. Architectural Context

Cohesio uses three independent identity contexts:

1. Platform IAM.
2. Tenant Administration IAM.
3. Academy IAM.

The People module operates within an individual Academy.

Each Academy owns its own People records and personal profiles.

A person registered in one Academy is not automatically represented as the same account or Person in another Academy.

The Academy IAM context owns authentication accounts, credentials, account security, roles, permissions, and role assignments.

The People module references Academy IAM identities through an explicit account association.

## 3. Goals

The People module must:

- Represent people independently of their authentication accounts.
- Support people without accounts.
- Support accounts before completion of personal information.
- Support multiple specialized profiles for one Person.
- Support Student and Instructor profiles simultaneously.
- Preserve personal and academic history when responsibilities change.
- Support account association and invitation workflows.
- Maintain clear ownership boundaries between People, IAM, and academic modules.
- Protect personal information through authorization and data minimization.

## 4. Non-Goals

The People module does not:

- Authenticate users.
- Store passwords, password hashes, MFA secrets, recovery codes, or refresh tokens.
- Define or assign roles and permissions.
- Manage Tenant or Academy organizational structures.
- Enroll students in courses or career paths.
- Assign instructors to courses or offerings.
- Manage attendance, assessments, grades, or learning progress.
- Manage financial balances or subscriptions.
- Provide a global cross-Academy person directory.

These capabilities belong to their respective modules.

## 5. Core Domain Concepts

### 5.1 Person

Person represents an individual within an Academy.

A Person is the central human record to which personal information and specialized profiles are associated.

A Person:

- Belongs to exactly one Academy.
- Can exist without an Academy IAM account.
- Can optionally be associated with one Academy IAM account.
- Can have multiple specialized profiles.
- Must not be duplicated merely because the individual gains another responsibility.
- Must retain its identity when profiles or role assignments change.

A Person is not an authentication account or a role.

### 5.2 Academy Account

An Academy account is an authentication identity owned by Academy IAM.

The People module does not create or manage credentials.

People may reference an Academy account through an explicit association.

An account may exist before a Person record is created or completed, such as when an invitation has been accepted but personal information is incomplete.

### 5.3 Person–Account Association

The People module must support an optional association between a Person and an Academy account.

Rules:

- One Person can be associated with at most one Academy account.
- One Academy account can be associated with at most one Person.
- The association is scoped to one Academy.
- The association must reference an existing identity in the same Academy.
- Association and reassociation operations must be authorized.
- The association must not expose authentication credentials to People.
- Removing an association must not automatically delete either the Person or Academy account.

The association must have an auditable lifecycle.

### 5.4 StudentProfile

StudentProfile represents the student-specific personal information of a Person.

It is optional and belongs to exactly one Person.

It does not represent enrollment or participation in a specific course.

A Person may have a StudentProfile without currently being enrolled in any offering.

### 5.5 InstructorProfile

InstructorProfile represents the instructor-specific personal and professional information of a Person.

It is optional and belongs to exactly one Person.

It may contain professional information such as:

- Biography.
- Areas of expertise.
- Qualifications.
- Professional experience.
- Other Academy-defined instructor information.

It does not represent an active teaching assignment.

An InstructorProfile may exist without an active teaching assignment.

### 5.6 Multiple Profiles

A Person may have:

- No specialized profile.
- A StudentProfile.
- An InstructorProfile.
- Both StudentProfile and InstructorProfile.

StudentProfile and InstructorProfile are independent compositions of Person.

They must not be implemented as mutually exclusive Person subclasses.

Creating one profile must not remove or replace another.

## 6. Functional Requirements

### 6.1 Person Management

**PEO-FR-001:** The system shall allow authorized users to create Person records.

**PEO-FR-002:** The system shall allow authorized users to view Person information according to their permissions and scope.

**PEO-FR-003:** The system shall allow authorized users to update permitted Person information.

**PEO-FR-004:** The system shall support a Person without an associated Academy account.

**PEO-FR-005:** The system shall prevent a Person from being associated with more than one Academy account.

**PEO-FR-006:** The system shall prevent one Academy account from being associated with multiple Person records.

**PEO-FR-007:** The system shall prevent associations between records belonging to different Academies.

**PEO-FR-008:** Person creation and account association shall be separately auditable operations.

### 6.2 Specialized Profiles

**PEO-FR-009:** The system shall support an optional StudentProfile for a Person.

**PEO-FR-010:** The system shall support an optional InstructorProfile for a Person.

**PEO-FR-011:** The system shall allow one Person to have both profiles simultaneously.

**PEO-FR-012:** The system shall prevent duplicate specialized profiles of the same type for one Person.

**PEO-FR-013:** The system shall allow authorized users to update specialized profile information.

**PEO-FR-014:** Removing or deactivating one specialized profile shall not automatically remove other profiles.

**PEO-FR-015:** Profile existence shall not imply enrollment, teaching assignment, or any other academic participation.

### 6.3 Account Association

**PEO-FR-016:** The system shall allow authorized workflows to associate an Academy account with a Person.

**PEO-FR-017:** The system shall validate that the Academy account belongs to the same Academy.

**PEO-FR-018:** The system shall prevent duplicate Person–Account associations.

**PEO-FR-019:** The system shall support accounts that exist before a Person record is completed.

**PEO-FR-020:** The system shall maintain an auditable history of account association changes.

### 6.4 Personal Information

**PEO-FR-021:** The system shall distinguish personal contact information from authentication identifiers.

**PEO-FR-022:** Updating a Person's contact email shall not automatically change the Academy IAM login identifier.

**PEO-FR-023:** Changes to contact information shall follow applicable authorization and verification policies.

**PEO-FR-024:** The system shall restrict access to personal information according to permissions and organizational scope.

**PEO-FR-025:** The system shall avoid exposing personal information to users who do not require it for an authorized purpose.

## 7. Identity and Profile Lifecycle

### 7.1 Person Lifecycle

A Person may be created before an Academy account exists.

A Person may also be created during account registration or invitation acceptance.

The initial lifecycle must distinguish between:

- Active.
- Inactive.
- Archived.

Detailed transition rules and permanent deletion policies require further design.

### 7.2 Specialized Profile Lifecycle

Specialized profiles must have lifecycle states appropriate to their business purpose.

Profile activation or deactivation must not automatically modify IAM role assignments.

A profile is personal information, while a role assignment is an authorization decision.

### 7.3 Account Lifecycle

Academy IAM owns the account lifecycle.

People must not independently activate, suspend, lock, or delete Academy accounts.

People may react to account lifecycle events through explicitly defined integration contracts.

## 8. Student Registration Workflow

The Academy may enable public student registration according to its registration policy.

The workflow is:

1. The user starts registration in a specific Academy.
2. Academy IAM validates the registration policy and creates the Academy account.
3. Required account verification is completed.
4. Academy IAM assigns the Student role according to the registration policy.
5. People creates or completes the Person record.
6. People creates or completes the StudentProfile.
7. The Person–Account association is established.
8. The student may access permitted Student experiences according to the account state and authorization policy.

The Student role is assigned by IAM, not People.

The exact transaction and recovery behavior between IAM and People must be designed to handle partial failures and retries.

## 9. Instructor Invitation Workflow

Instructor accounts must be created through an authorized invitation workflow rather than unrestricted public instructor self-registration.

The workflow is:

1. An authorized administrator requests an instructor invitation.
2. Academy IAM validates the administrator's delegation authority.
3. Academy IAM checks whether an account already exists within the same Academy.
4. If an account exists, the invitation is associated with that account through a secure verification process.
5. If no account exists, the invitation allows the recipient to establish an Academy account.
6. The recipient completes the invitation and required verification.
7. Academy IAM assigns the Instructor role.
8. People creates or completes the Person record and InstructorProfile.
9. The Person–Account association is established or reused.

The workflow must not create duplicate accounts when an existing account is verified.

The system must not disclose account existence through unauthenticated public registration responses.

The invitation must be bound to the intended Academy and expire according to the IAM invitation policy.

## 10. Existing Student Becomes Instructor

An existing student may become an instructor in the same Academy.

The workflow is:

1. An authorized administrator initiates an Instructor invitation.
2. Academy IAM identifies the existing account through the protected invitation process.
3. The recipient verifies control of the existing account.
4. Academy IAM adds an Instructor role assignment.
5. The existing Student role assignment remains unchanged unless separately modified through an authorized action.
6. People reuses the existing Person record.
7. People creates or completes the InstructorProfile.
8. Existing StudentProfile remains intact.

The process must not create a duplicate Person or Academy account.

Existing enrollments, attendance, submissions, grades, financial records, and learning history must remain intact.

## 11. Multiple Experiences

A Person may simultaneously have Student and Instructor profiles.

The corresponding Academy account may hold both Student and Instructor role assignments.

The application may provide separate Student and Instructor experiences.

Access to each experience is determined by active IAM assignments and the relevant authorization policies.

Having an Instructor role must not automatically grant access to student records unrelated to the instructor's authorized responsibilities.

Having a Student role must not grant instructor capabilities.

## 12. Data Ownership and Module Boundaries

| Information | Owning module |
|---|---|
| Authentication account and credentials | Academy IAM |
| Roles and permissions | Academy IAM |
| Role assignments | Academy IAM |
| Person | People |
| StudentProfile | People |
| InstructorProfile | People |
| Course enrollment | Enrollment |
| Career Path participation | Enrollment / Programs |
| Teaching assignment | Teaching |
| Attendance | Teaching |
| Learning progress | Learning |
| Submissions | Learning |
| Grades and assessment results | Assessments |
| Financial balances | Finance, when introduced |

Other modules must reference Person or Academy account identifiers through explicit contracts.

They must not directly modify People-owned or IAM-owned records.

## 13. Data Integrity and Security

The system must enforce:

- Academy isolation.
- Person–Account one-to-one association.
- Specialized profile ownership.
- Authorized profile operations.
- Authorized access to personal information.
- Auditability of sensitive association changes.
- Separation of contact information and authentication identifiers.
- No credential storage inside People.
- No implicit authorization based on profile existence.

Client-supplied Academy IDs or Person IDs must never be treated as proof of access.

## 14. Reliability and Integration

IAM and People are separate module boundaries.

Operations involving both modules must account for partial failures.

The implementation must support:

- Idempotent processing of repeated integration messages.
- Retryable integration failures.
- Detection and reconciliation of incomplete workflows.
- Explicit ownership of each operation.
- Auditable state transitions.

The design must not assume a distributed ACID transaction across module boundaries.

The exact integration mechanism will be decided during application architecture design.

## 15. Reporting and History

The People module may provide authorized personal and profile information for reporting.

Academic history remains owned by the corresponding academic modules.

Adding or removing a role must not rewrite historical participation.

The system should support reporting on people who transition between Student and Instructor responsibilities without treating them as separate individuals.

Role assignment history is owned by IAM.

## 16. Acceptance Criteria

The People module requirements are considered satisfied when the implementation can demonstrate:

1. Creating a Person without an Academy account.
2. Creating an Academy account before completing Person information.
3. Associating one Academy account with one Person.
4. Rejecting a second account association for that Person.
5. Rejecting association with an account from another Academy.
6. Creating a StudentProfile independently.
7. Creating an InstructorProfile independently.
8. Supporting both profiles on the same Person.
9. Reusing an existing student account during instructor invitation.
10. Adding Instructor authorization without removing Student authorization.
11. Preserving academic history when roles or profiles change.
12. Preventing People from managing credentials or role assignments.
13. Handling retryable failures in cross-module workflows.
14. Enforcing authorization when personal information is accessed.

## 17. Open Design Questions

The following decisions remain open and must be addressed before implementation:

- Exact Person attributes and validation rules.
- Person duplicate detection and matching strategy.
- Whether a Person may be merged with another Person.
- Detailed Person archival and retention policies.
- Detailed specialized profile lifecycle rules.
- Contact information verification requirements.
- Whether additional specialized profiles are needed.
- Detailed event and integration contracts between IAM and People.
- Handling account reassociation and recovery.
- Privacy and data export requirements.

These questions must not be resolved by introducing implicit cross-module ownership.

## 18. Related Architecture Documents

- Architecture Overview.
- IAM Module Boundaries.
- Authorization Model.
- People Domain Model.
- ADR-0003: Separated Platform and Academy IAM.
- ADR-0005: Person Profile Composition.
- ADR-0006: Three Identity Contexts.
- ADR-0007: Scoped Role Assignments.
