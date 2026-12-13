# People — Relationship Reference

**Module:** People
**Status:** Domain baseline established
**Version:** 0.1

## 1. Relationship Overview

People is an Academy-scoped module.

It owns Person records and their optional Student and Instructor profiles. Academy IAM owns user accounts and security identities.

## 2. Conceptual Relationship Diagram

```mermaid
erDiagram
    PERSON ||--o| STUDENT_PROFILE : may_have
    PERSON ||--o| INSTRUCTOR_PROFILE : may_have
    PERSON o|--o| ACADEMY_USER : may_be_linked_to
```

The AcademyUser relationship is a logical cross-module reference, not a People-owned entity or direct database relationship.

## 3. Person → StudentProfile

**Cardinality:** One Person to zero or one StudentProfile.

Rules:
- A Person may have no StudentProfile.
- A Person may have one StudentProfile.
- A StudentProfile belongs to exactly one Person.
- A StudentProfile cannot be shared by multiple Persons.
- The profile is owned by the Person aggregate in the initial model.

A Person does not need to be an active student to retain historical student profile data.

## 4. Person → InstructorProfile

**Cardinality:** One Person to zero or one InstructorProfile.

Rules:
- A Person may have no InstructorProfile.
- A Person may have one InstructorProfile.
- An InstructorProfile belongs to exactly one Person.
- An InstructorProfile cannot be shared by multiple Persons.
- The profile is owned by the Person aggregate in the initial model.

A Person may simultaneously have StudentProfile and InstructorProfile.

## 5. Person → AcademyUser

**Cardinality:** Optional one-to-one association within an Academy.

Rules:
- Person may exist without an Academy IAM account.
- Academy IAM account may exist without a Person association during supported account lifecycle stages.
- A Person may be associated with at most one AcademyUser.
- An AcademyUser must not be associated with multiple Person records in the same Academy.
- The account itself remains owned by Academy IAM.
- People stores only the external identity reference needed for association.

The relationship must be managed through explicit module contracts.

Do not create a direct foreign key from People to an Academy IAM table.

## 6. Academy Boundary

Every Person and profile belongs to exactly one Academy.

The Academy boundary is enforced through:
- Academy database isolation.
- Server-controlled Academy context.
- Application authorization.
- Module-owned persistence access.

A Person in Academy A must not be resolved as a Person in Academy B merely because their contact details match.

## 7. Cross-Module Relationships

| Module | Relationship | Owner |
|---|---|---|
| Academy IAM | Optional AcademyUser association | IAM owns account; People owns profile |
| Tenancy | Academy context | Tenancy owns Academy |
| Enrollment | Person/StudentProfile reference | Enrollment owns membership |
| Course Offerings | Instructor identity/profile validation | People owns profile; Offerings owns assignment |
| Attendance | Learner/instructor references | Attendance owns attendance records |
| Assessments | Learner/instructor references | Assessments owns assessment records |
| Learning | Learner identity reference | Learning owns progress and activity |

Cross-module references use identifiers and explicit contracts.

No module may directly query People-owned tables to bypass its contracts.

## 8. Instructor Assignment Relationship

People provides instructor profile and eligibility information.

Course Offerings owns:
- OfferingInstructorAssignment.
- CohortInstructorAssignment.
- Assignment lifecycle.
- Assignment effective periods.

An InstructorProfile does not itself create an assignment.

A valid InstructorProfile is necessary only where the relevant Academy policy requires it.

## 9. Student Relationship

People provides StudentProfile.

Enrollment owns:
- Enrollment records.
- Learner membership in Offerings and Cohorts.
- Enrollment lifecycle.
- Seat allocation.

StudentProfile existence does not imply enrollment.

## 10. Aggregate Boundaries

The Person aggregate owns its profile entities.

Academy IAM account aggregates remain outside People.

Any operation requiring coordinated changes across People and Academy IAM must use explicit contracts and reliable integration patterns.

No distributed ACID transaction is assumed.

## 11. Historical Relationship Behavior

- Suspending a Person must not delete their profiles.
- Removing or changing an account association must not erase Person history.
- Deactivating a StudentProfile must not delete historical Enrollment records.
- Deactivating an InstructorProfile must not delete historical teaching assignments.
- Other modules own the consequences of profile lifecycle events within their own records.

## 12. Prohibited Relationships

- StudentProfile must not own Enrollment.
- InstructorProfile must not own teaching assignments.
- Person must not own IAM roles or permissions.
- People must not own authentication credentials.
- A Person must not be globally merged across Academies through an automatic matching process.
- Other modules must not create foreign keys into People tables or bypass People contracts.
