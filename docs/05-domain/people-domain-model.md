# People Domain Model

**Status:** Draft
**Version:** 0.2
**Last Updated:** 2026-12-11

## 1. Domain Purpose

The People module manages Academy-local personal identity and specialized personal profiles.

It does not manage authentication, authorization, enrollment, teaching assignments, or academic history.

## 2. Aggregate Concepts

### 2.1 Person

Person is the central personal identity aggregate.

Responsibilities:

- Maintain core personal information.
- Belong to exactly one Academy.
- Own optional specialized profiles.
- Maintain an optional association with one Academy account.
- Enforce profile and association invariants.

Conceptual attributes:

- PersonId
- AcademyId
- Personal information
- Contact information
- Lifecycle status
- CreatedAt
- UpdatedAt

The exact personal fields will be defined in a later requirements refinement.

### 2.2 StudentProfile

StudentProfile is an optional composition belonging to a Person.

It contains student-specific personal information.

It does not own enrollment, subscriptions, financial obligations, attendance, progress, or grades.

A Person may have at most one StudentProfile within an Academy.

### 2.3 InstructorProfile

InstructorProfile is an optional composition belonging to a Person.

It contains professional and instructor-specific information.

It does not own teaching assignments, course ownership, grading authority, or branch authorization.

A Person may have at most one InstructorProfile within an Academy.

### 2.4 PersonAccountLink

PersonAccountLink represents the association between a Person and an Academy account.

It is maintained by People and references an Academy account identifier owned by IAM.

It contains no:

- Password hashes.
- Authentication tokens.
- Refresh tokens.
- MFA secrets.
- Recovery codes.
- Credential verification secrets.

The association is optional and one-to-one within an Academy.

The Academy boundary is established by trusted server-side context, not by an untrusted client-supplied Academy identifier.

## 3. Relationships

```text
Academy
  |
  +-- Person (0..*)
        |
        +-- StudentProfile (0..1)
        |
        +-- InstructorProfile (0..1)
        |
        +-- PersonAccountLink (0..1)
                    |
                    +-- AcademyUserId


