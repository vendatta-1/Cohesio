# People Domain Model

**Status:** Draft
**Version:** 0.2
**Last Updated:** 2026-12-11
**Bounded Context:** People
**Module:** People

## 1. Purpose

This document defines the conceptual domain model of the People module.

It establishes the domain entities, relationships, ownership boundaries, invariants, and lifecycle rules that will guide the future implementation.

It is based on People SRS v0.2.

This document defines the business model, not the physical database schema.

## 2. Domain Boundaries

People operates inside one Academy.

It owns:

- Person.
- StudentProfile.
- InstructorProfile.
- Person–Account association.
- Personal information and profile lifecycle.

It does not own:

- Academy authentication accounts.
- Credentials or account security.
- Roles, permissions, and role assignments.
- Academy, Tenant, or Branch organizational structures.
- Course enrollment.
- Teaching assignments.
- Attendance.
- Learning progress.
- Assessments or grades.
- Financial records.

These responsibilities belong to their respective modules.

## 3. Core Domain Model

### 3.1 Person

Person is the central aggregate root of the People module.

It represents one individual within one Academy.

Conceptual attributes:

- PersonId
- AcademyId
- Personal information
- Contact information
- Lifecycle status
- CreatedAt
- UpdatedAt

PersonId uniquely identifies a Person within the Academy.

AcademyId establishes the ownership boundary.

A Person cannot belong to multiple Academies.

A Person may exist without an Academy IAM account.

A Person may have multiple specialized profiles.

### 3.2 Person–Account Association

PersonAccountLink represents the association between a Person and an Academy IAM account.

It is owned by the People module.

Conceptual attributes:

- PersonId
- AcademyUserId
- AssociatedAt
- AssociationStatus
- AssociatedBy
- Optional verification reference

The association references an Academy IAM identity. It does not contain credentials or account security information.

Cardinality:

- One Person may have zero or one Academy account association.
- One Academy account may be associated with zero or one Person.

The association is constrained to the same Academy.

The account association is not the same as authentication or authorization.

A Person can exist before account association.

An Academy account can exist before a Person record.

The latter is an IAM-owned identity that has not yet completed its People association.

### 3.3 StudentProfile

StudentProfile contains student-specific personal information.

It belongs to exactly one Person.

Conceptual attributes:

- StudentProfileId
- PersonId
- Student-specific information
- CreatedAt
- UpdatedAt
- ProfileStatus

A Person may have at most one StudentProfile.

StudentProfile does not represent course enrollment, academic progress, or student role assignment.

### 3.4 InstructorProfile

InstructorProfile contains instructor-specific personal and professional information.

It belongs to exactly one Person.

Conceptual attributes:

- InstructorProfileId
- PersonId
- Biography
- Qualifications
- AreasOfExpertise
- ProfessionalExperience
- CreatedAt
- UpdatedAt
- ProfileStatus

A Person may have at most one InstructorProfile.

InstructorProfile does not represent a teaching assignment or Instructor role assignment.

## 4. Conceptual Relationships

```mermaid
erDiagram
    PERSON ||--o| PERSON_ACCOUNT_LINK : has
    PERSON ||--o| STUDENT_PROFILE : has
    PERSON ||--o| INSTRUCTOR_PROFILE : has

    PERSON {
        uuid PersonId
        uuid AcademyId
        string Status
    }

    PERSON_ACCOUNT_LINK {
        uuid PersonId
        uuid AcademyUserId
        datetime AssociatedAt
        string Status
    }

    STUDENT_PROFILE {
        uuid StudentProfileId
        uuid PersonId
        string Status
    }

    INSTRUCTOR_PROFILE {
        uuid InstructorProfileId
        uuid PersonId
        string Status
    }
```

The diagram describes conceptual relationships, not a mandatory table design.

## 5. Aggregate Design

### 5.1 Person Aggregate

Person is the aggregate root.

The aggregate is responsible for maintaining the consistency of:

- Person information.
- Person lifecycle.
- Specialized profile creation and modification.
- Person–Account association.

The aggregate must enforce its own invariants.

Other modules must not directly modify Person-owned records.

### 5.2 Account Ownership

Academy IAM owns the Academy account.

People stores only the external identity reference required for association.

People must not:

- Create credentials.
- Change passwords.
- Lock or unlock accounts.
- Assign roles.
- Revoke roles.
- Determine whether an account is authenticated.

Account lifecycle changes originate from Academy IAM.

### 5.3 Cross-Module Coordination

Person creation and Academy account creation are separate operations.

A workflow involving both modules must support partial completion.

Examples:

- Account created, Person not yet created.
- Person created, account not yet associated.
- Invitation accepted, profile completion pending.
- Association requested but awaiting verification.

The system must support retry and reconciliation without creating duplicate records.

## 6. Domain Invariants

### 6.1 Person Invariants

1. A Person belongs to exactly one Academy.
2. A Person cannot be moved between Academies through an ordinary update.
3. A Person must have a valid identity within the People module.
4. A Person can exist without an Academy IAM account.
5. A Person may have zero or more specialized profiles.
6. A Person cannot have duplicate profiles of the same type.

### 6.2 Account Association Invariants

1. A Person has at most one associated Academy account.
2. An Academy account has at most one associated Person.
3. An account association must reference an existing account in the same Academy.
4. An association cannot establish authentication or authorization.
5. Association changes require authorization.
6. Association changes must be auditable.
7. Removing an association must not automatically delete the Person or account.

### 6.3 Profile Invariants

1. Every specialized profile belongs to exactly one Person.
2. StudentProfile and InstructorProfile are independent.
3. Both profiles may coexist.
4. Profile existence does not imply an IAM role.
5. Profile existence does not imply academic participation.
6. Deactivating one profile does not automatically deactivate another.

## 7. Role and Profile Separation

IAM owns role assignments.

People owns specialized profiles.

The relationship is conceptual rather than an ownership relationship.

Examples:

| Person profile | IAM assignment | Meaning |
|---|---|---|
| StudentProfile | Student | Student capabilities may be authorized |
| InstructorProfile | Instructor | Instructor capabilities may be authorized |
| Both profiles | Both roles | Both experiences may be authorized |
| StudentProfile only | No Student role | Profile exists, but Student capabilities are not automatically granted |
| No InstructorProfile | Instructor role | Account may have Instructor authorization while profile completion is pending |

Authorization must evaluate IAM assignments and applicable business policies.

The presence of a profile must never be treated as authorization.

## 8. Person Lifecycle

Conceptual lifecycle:

```text
Active <-> Inactive
Active  -> Archived
Inactive -> Archived
```

Archival is a business lifecycle operation, not necessarily physical deletion.

The exact transitions, retention rules, and restoration policies remain open.

Archiving a Person must not silently delete records owned by other modules.

## 9. Specialized Profile Lifecycle

Each specialized profile has its own lifecycle.

A profile may be active, inactive, or archived according to its business rules.

Changing a profile lifecycle does not automatically change IAM role assignments.

If a role is removed, the profile may remain as historical personal information.

If a profile is deactivated, the role assignment must be handled through an explicit IAM operation when necessary.

## 10. Identity and Registration Workflows

### 10.1 Student Registration

1. Academy IAM creates the account according to registration policy.
2. IAM verifies the required registration conditions.
3. IAM assigns the Student role.
4. People creates or completes Person.
5. People creates or completes StudentProfile.
6. People associates the Academy account with Person.

Repeated processing must not create duplicate Person records or associations.

### 10.2 Instructor Invitation

1. Academy IAM validates the inviter's delegation authority.
2. IAM creates and manages the invitation.
3. The recipient verifies control of an existing account or creates a new account.
4. IAM assigns the Instructor role.
5. People creates or completes Person.
6. People creates or completes InstructorProfile.
7. People establishes or reuses the account association.

### 10.3 Student Becomes Instructor

1. IAM reuses the existing Academy account.
2. IAM adds an Instructor role assignment.
3. The Student role assignment remains independent.
4. People reuses the existing Person.
5. People creates or completes InstructorProfile.
6. Existing StudentProfile remains intact.

No duplicate Person or account is created.

## 11. Historical Data Ownership

People does not own academic history.

When a Person gains or loses a role:

- Existing enrollments remain owned by Enrollment.
- Existing teaching assignments remain owned by Teaching.
- Attendance remains owned by Teaching.
- Submissions and progress remain owned by Learning.
- Grades remain owned by Assessments.
- Financial history remains owned by Finance when introduced.

These modules reference stable Person and business identifiers.

Role changes must not rewrite historical records.

## 12. Domain Events

The following are candidate domain events.

Their final names, payloads, and publication contracts will be established during application architecture design.

People-owned events:

- PersonCreated
- PersonUpdated
- PersonArchived
- PersonAccountAssociated
- PersonAccountAssociationRemoved
- StudentProfileCreated
- StudentProfileUpdated
- StudentProfileDeactivated
- InstructorProfileCreated
- InstructorProfileUpdated
- InstructorProfileDeactivated

Events originating outside People may include:

- AcademyAccountCreated
- AcademyAccountSuspended
- AcademyAccountDeactivated
- AcademyRoleAssigned
- AcademyRoleRevoked
- AcademyInvitationAccepted

People must consume only events needed for its responsibilities.

IAM remains authoritative for account and role state.

## 13. Data and Privacy Considerations

Person information may include personally identifiable information.

The implementation must:

- Minimize stored personal information.
- Restrict access based on permissions and scope.
- Separate contact information from login identifiers.
- Audit sensitive updates and association changes.
- Avoid exposing personal data through unrestricted APIs or logs.
- Define retention and erasure policies before production release.

Sensitive authentication data must never enter People-owned storage.

## 14. Open Domain Decisions

The following require future decisions:

- Exact Person attributes.
- Contact information model.
- Person duplicate detection.
- Person merge and identity reconciliation.
- Account reassociation rules.
- Profile-specific validation.
- Profile archival and restoration.
- Person retention and erasure.
- Event contracts and integration failure recovery.
- Whether additional specialized profiles are required.

## 15. Related Documents

- People SRS v0.2.
- IAM Authorization Domain Model.
- IAM Module Boundaries.
- Authorization Model.
- ADR-0005: Person Profile Composition.
- ADR-0007: Scoped Role Assignments.
