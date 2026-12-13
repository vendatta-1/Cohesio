# People — Entity and Database Reference

**Module:** People
**Database:** Academy Database
**Status:** Domain baseline established; implementation-level property details remain subject to the People SRS.
**Version:** 0.1

## 1. Module Responsibility

People owns Academy-scoped human profiles and their professional/learning-related identity information.

It is responsible for:
- Person records.
- Student profiles.
- Instructor profiles.
- The optional association between a Person and an Academy IAM account.
- Person/profile lifecycle.
- People-specific identity resolution and profile information.

People does not own:
- Authentication credentials.
- Passwords, external login credentials, or authentication tokens.
- Roles, permissions, role assignments, or authorization policies.
- Enrollment or cohort membership.
- Teaching assignments.
- Attendance.
- Assessments, submissions, or grades.
- Learning progress.
- Financial accounts or payroll.

Those responsibilities belong to their respective modules.

## 2. Ownership and Context

People is Academy-scoped.

Every Person and associated profile belongs to exactly one Academy.

People data is stored in the relevant Academy database. It must not become a shared global profile database across Academies.

A person may have separate Person records in different Academies. Cohesio must not assume that two records represent the same human merely because their names, email addresses, or other attributes match.

## 3. Aggregate Roots and Entities

### 3.1 Person

**Type:** Aggregate Root  
**Identity:** `PersonId`  
**ID representation:** Guid-backed strongly typed ID

Represents a human being as known to one Academy.

Responsibilities:
- Own Academy-scoped personal profile information.
- Provide the identity anchor for Student and Instructor profiles.
- Maintain the optional association with an Academy IAM account.
- Maintain the People lifecycle.
- Preserve profile history and identity information.

Core identity:

| Property | Description |
|---|---|
| `PersonId` | Strongly typed identifier |
| `AcademyId` | Academy ownership context |
| `AcademyUserId` | Optional external Academy IAM account reference |
| `Status` | Person lifecycle state |
| `CreatedAtUtc` | Creation timestamp |
| `CreatedBy` | Creating actor |
| `ModifiedAtUtc` | Last modification timestamp |
| `ModifiedBy` | Last modifying actor |
| `ConcurrencyVersion` | Application-managed concurrency token |

Profile attributes may include:
- Display name.
- Given name.
- Middle name, where applicable.
- Family name.
- Contact information.
- Date of birth, if required by Academy policy.
- Profile image reference.
- Address or other personal information where justified.

The exact personal-information schema, mandatory fields, privacy classifications, and retention rules must follow the approved People SRS and data-protection policy.

Do not collect personal information without a defined business purpose.

### 3.2 StudentProfile

**Type:** Entity owned by Person  
**Identity:** `StudentProfileId`

Represents a Person's student-specific profile in an Academy.

Responsibilities:
- Store student-specific information.
- Provide a student profile for academic modules.
- Preserve student profile lifecycle independently from IAM roles.

It does not represent enrollment in a CourseOffering or Cohort.

Potential properties, subject to the approved People requirements:

| Property | Description |
|---|---|
| `StudentProfileId` | Strongly typed identifier |
| `PersonId` | Owning Person |
| `StudentNumber` | Academy-defined student identifier, if required |
| `Status` | Student profile lifecycle |
| `CreatedAtUtc` | Creation timestamp |
| `CreatedBy` | Creating actor |
| `ModifiedAtUtc` | Modification timestamp |
| `ModifiedBy` | Modifying actor |
| `ConcurrencyVersion` | Concurrency token |

A StudentProfile does not imply that the person is currently enrolled in any Offering.

### 3.3 InstructorProfile

**Type:** Entity owned by Person  
**Identity:** `InstructorProfileId`

Represents a Person's instructor-specific profile in an Academy.

Responsibilities:
- Store instructor-specific professional information.
- Provide an instructor profile for academic delivery modules.
- Preserve instructor profile lifecycle independently from IAM roles.

Potential properties, subject to approved requirements:

| Property | Description |
|---|---|
| `InstructorProfileId` | Strongly typed identifier |
| `PersonId` | Owning Person |
| `ProfessionalTitle` | Optional professional title |
| `Biography` | Optional professional biography |
| `Status` | Instructor profile lifecycle |
| `CreatedAtUtc` | Creation timestamp |
| `CreatedBy` | Creating actor |
| `ModifiedAtUtc` | Modification timestamp |
| `ModifiedBy` | Modifying actor |
| `ConcurrencyVersion` | Concurrency token |

Qualifications, certifications, skills, employment history, and supporting documents require explicit requirements before they are added as entities or collections.

An InstructorProfile does not imply that the person has an instructor IAM role or an active teaching assignment.

### 3.4 AcademyUser Association

An Academy IAM account is not a People entity.

The People module stores an optional reference to an Academy IAM identity using `AcademyUserId`.

The Academy IAM module owns:
- Account identity.
- Authentication credentials.
- External login associations.
- Account security state.
- Roles and permissions.
- Account lifecycle.

People owns its Person and profile information.

The association is optional and one-to-one within an Academy.

If the implementation later requires a richer association lifecycle, it may introduce a dedicated association entity after that model is approved. Do not introduce one merely to duplicate IAM account data.

## 4. Aggregate Boundaries

### Person Aggregate

Person is the Aggregate Root.

StudentProfile and InstructorProfile are owned by Person in the initial domain model.

The aggregate protects:
- Profile ownership.
- Profile creation/removal rules.
- Person lifecycle constraints.
- Consistency of profile state.

Academy IAM remains a separate aggregate and module boundary.

Operations involving both Person and Academy IAM must be coordinated through explicit application contracts.

## 5. Strongly Typed IDs

Use Guid-backed strongly typed IDs:

- `PersonId`
- `StudentProfileId`
- `InstructorProfileId`

`AcademyId` and `AcademyUserId` are references to identities owned outside People.

Use EF Core value conversions to map these types to PostgreSQL UUID columns.

## 6. Lifecycle Concepts

The exact enum members and transition rules must follow the approved People lifecycle specification.

Conceptual lifecycle dimensions include:

### Person
Represents whether the Academy-scoped Person profile is operational, suspended, or otherwise inactive.

### StudentProfile
Represents whether the student-specific profile is active or inactive.

### InstructorProfile
Represents whether the instructor-specific profile is active or inactive.

These are separate lifecycle dimensions.

Do not use a single `IsActive` flag to represent all three.

## 7. Database Tables

All People-owned tables belong to the Academy database and the People module's schema.

Expected tables:

| Table | Responsibility |
|---|---|
| `People` | Person identity and profile information |
| `StudentProfiles` | Student-specific profile |
| `InstructorProfiles` | Instructor-specific profile |
| `OutboxMessages` | Reliable publication of People integration events |
| `InboxMessages` | Deduplication of consumed integration events, where needed |

The exact schema name must follow the approved module database naming convention.

### 7.1 People

Expected columns:
- `PersonId`
- `AcademyUserId` (nullable)
- `Status`
- Approved personal profile fields.
- Shared audit fields.
- `ConcurrencyVersion`

`AcademyId` may be implicit in the isolated Academy database context. If the physical model stores it explicitly, its value must be server-controlled and validated.

### 7.2 StudentProfiles

Expected columns:
- `StudentProfileId`
- `PersonId`
- `StudentNumber` (nullable unless required)
- `Status`
- Shared audit fields.
- `ConcurrencyVersion`

### 7.3 InstructorProfiles

Expected columns:
- `InstructorProfileId`
- `PersonId`
- Approved instructor-specific attributes.
- `Status`
- Shared audit fields.
- `ConcurrencyVersion`

## 8. Constraints and Indexes

Required structural constraints:

- Primary key on every entity.
- Unique nullable `AcademyUserId` within the People module's Academy context.
- Unique `PersonId` in StudentProfiles.
- Unique `PersonId` in InstructorProfiles.
- Foreign key StudentProfiles → People.
- Foreign key InstructorProfiles → People.
- No direct foreign key to Academy IAM tables.
- No cross-Academy references.
- Appropriate indexes for profile lookup and lifecycle filtering.

If `StudentNumber` is required and unique by Academy policy, enforce uniqueness within the Academy context. Do not assume it is globally unique.

Use explicit application-managed `ConcurrencyVersion`.

## 9. Database Views

No mandatory database views are approved.

Potential read projections:
- Academy People directory.
- Student profile directory.
- Instructor directory.
- People-to-account association lookup.

These should normally be implemented as module-owned query projections rather than database views.

A view may be introduced only when a demonstrated reporting or query requirement justifies it.

## 10. Functions and Stored Procedures

No required stored procedures are approved.

Identity resolution, profile creation, profile updates, and lifecycle transitions belong to explicit application/domain workflows.

## 11. Triggers

No business triggers are approved.

Do not use triggers to:
- Automatically create IAM accounts.
- Automatically assign roles.
- Automatically create student/instructor profiles based on IAM role assignments.
- Merge duplicate Person records.
- Change profile lifecycle based on unrelated module tables.

## 12. Background Jobs

No mandatory recurring People job is currently approved.

Potential future processes require explicit requirements:
- Identity association reconciliation.
- Profile data consistency checks.
- Data retention processing.
- Directory projection rebuilding.

People must not silently reconcile or merge identities without an explicit, auditable workflow.

## 13. Integration and Outbox

People may publish integration events such as:
- PersonCreated.
- PersonUpdated.
- PersonSuspended.
- PersonReactivated.
- StudentProfileCreated.
- InstructorProfileCreated.
- InstructorProfileStatusChanged.

Exact event names and payload contracts must be aligned with the integration contract.

Events must:
- Have stable message identifiers.
- Include Academy context.
- Include schema/version information.
- Avoid unnecessary personal data.
- Be persisted through Outbox in the same local transaction as the originating change.

## 14. Audit and Privacy

All persisted entities follow the shared BaseEntity audit standard.

Sensitive profile changes may require dedicated immutable audit records.

The module must:
- Minimize personal data.
- Protect sensitive attributes.
- Avoid credentials and security secrets.
- Apply access controls to personal profile fields.
- Support approved retention and erasure workflows.
- Avoid exposing private profile attributes through general directory queries.

## 15. Explicitly Excluded Data

Do not add the following to People:

| Data | Owner |
|---|---|
| Password hashes | Academy IAM |
| External provider credentials | Academy IAM |
| Roles and permissions | Academy IAM |
| Enrollment status | Enrollment |
| Cohort membership | Enrollment |
| Teaching assignment | Course Offerings / teaching capability |
| Attendance records | Attendance |
| Assessment results | Assessments |
| Learning progress | Learning |
| Payroll | Future Finance/Payroll capability |

## 16. Implementation Boundary

This document defines the People domain baseline.

Exact property types, required fields, privacy classifications, enum values, and database migration details must be reconciled with the approved People SRS and lifecycle document before implementation.
