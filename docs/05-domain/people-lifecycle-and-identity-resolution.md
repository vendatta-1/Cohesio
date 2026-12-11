# People Lifecycle and Identity Resolution

**Status:** Draft
**Version:** 0.1
**Last Updated:** 2026-12-11
**Module:** People

## 1. Purpose

This document defines the lifecycle of Person records, specialized profiles, and Person–Account associations.

It also establishes identity matching and duplicate prevention rules within an Academy.

It supplements the People Domain Model and People SRS.

## 2. Identity Boundaries

Identity resolution is performed within one Academy.

A Person in Academy A must never be automatically matched, merged, or associated with a Person in Academy B.

The following concepts remain distinct:

- Human identity: Person.
- Authentication identity: Academy IAM account.
- Authorization: IAM role assignments and permissions.
- Personal specialization: StudentProfile and InstructorProfile.
- Academic participation: enrollment, teaching assignments, and other business records.

No single identifier or profile replaces these concepts.

## 3. Person Creation

A Person may be created through:

- Student registration.
- Instructor invitation acceptance.
- Authorized administrator creation.
- Other explicitly authorized Academy workflows.

Person creation must be idempotent within the originating workflow.

A repeated request carrying the same workflow identity must not create another Person.

A Person must belong to exactly one Academy.

The system must not assume that an existing Person with a similar name or contact detail is the same individual.

## 4. Identity Matching

### 4.1 Matching Principles

The system must distinguish between:

- Identity verification.
- Candidate matching.
- Person association.
- Duplicate resolution.

These are separate operations.

A matching candidate is not proof that two records represent the same individual.

### 4.2 Strong Association Evidence

An authenticated Academy account that has completed the required verification is the preferred basis for associating an existing Person with that account.

Examples:

- An authenticated existing student accepts an instructor invitation.
- An existing account completes a profile workflow.
- An authorized administrator performs an account association through a controlled verification process.

The association must be validated against the Academy identity context.

### 4.3 Matching Signals

Potential matching signals include:

- Verified contact information.
- Existing Academy account association.
- Person identifiers from an authorized internal workflow.
- Other Academy-approved identity verification evidence.

Names, dates of birth, and contact information may help identify possible duplicates, but none should independently authorize account association or record merging.

### 4.4 Email and Phone

Contact email and phone number are personal contact information.

They are not guaranteed to be unique.

They are not necessarily the same as the Academy IAM login identifier.

The same contact information may legitimately appear on multiple Person records.

The system must not impose global uniqueness on Person contact information.

### 4.5 Duplicate Candidates

The system may identify possible duplicate Person records.

Duplicate detection must:

- Operate only within the same Academy.
- Return candidates only to authorized users.
- Avoid exposing unnecessary personal information.
- Explain that results are possible matches, not confirmed identities.
- Require an authorized resolution process.

Duplicate detection must not automatically merge records.

## 5. Account Association Lifecycle

Person–Account association has an independent lifecycle.

Conceptual states:

- Active
- Detached

An association may be established only after validating the Academy account and the authorized association workflow.

### 5.1 Establishing an Association

The operation must verify:

1. The Person belongs to the current Academy.
2. The Academy account belongs to the same Academy.
3. The caller is authorized.
4. The Person has no conflicting active association.
5. The Academy account has no conflicting active Person association.
6. The required identity verification has completed.

### 5.2 Detaching an Association

Detaching an association is a controlled operation.

It must:

- Require appropriate authorization.
- Record the reason and responsible actor.
- Preserve historical association information.
- Avoid deleting the Person.
- Avoid deleting the Academy account.
- Avoid automatically removing IAM role assignments.
- Avoid changing academic records.

A detached association must not be silently reused as though it were still active.

### 5.3 Reassociation

Reassociation requires a new explicit authorization and verification process.

The system must verify that the Person and target Academy account are eligible.

A reassociation must not silently transfer a Person between Academy accounts or Academies.

Historical association records must remain auditable.

## 6. Academy Account Lifecycle Effects

Academy IAM is authoritative for account state.

People responds only to lifecycle information necessary for its responsibilities.

### 6.1 Account Created

An Academy account may exist without a Person record.

No Person must be created solely because an account exists unless a defined workflow requires it.

### 6.2 Account Suspended

When an account is suspended:

- The account remains owned by IAM.
- The Person remains intact.
- Person profiles remain intact.
- The Person–Account association remains intact.
- Access is denied according to IAM account-state policy.

Suspension must not delete personal or academic history.

### 6.3 Account Reactivated

When IAM reactivates an account:

- The existing association remains valid unless explicitly changed.
- Person information is not recreated.
- Specialized profiles are not duplicated.
- Access is determined by current IAM authorization.

### 6.4 Account Deactivated

Account deactivation does not automatically deactivate the Person.

The association remains unless an explicit lifecycle policy requires detachment.

Historical academic records remain available according to their owning modules and retention policies.

### 6.5 Permanent Account Removal

Permanent account removal is a separate, restricted lifecycle operation.

Before production implementation, Cohesio must define:

- Legal retention requirements.
- Security and audit retention.
- Personal data erasure requirements.
- Historical identifier preservation.
- Handling of records that reference the account.

People must not independently delete an Academy IAM account.

If an account is permanently removed, the association must be handled through an explicit IAM–People lifecycle workflow.

Historical references must not accidentally point to a newly created account. Account identifiers must never be reused.

## 7. Person Lifecycle

Conceptual Person states:

- Active
- Inactive
- Archived

### Active

The Person record is available for authorized operational use.

### Inactive

The Person record remains available for authorized historical and administrative purposes but is not treated as an active operational person where applicable.

### Archived

The Person is no longer available for ordinary operational use.

Archival does not mean physical deletion.

The Person may still be referenced by historical academic records.

### Lifecycle Independence

Person lifecycle is independent of:

- Academy account state.
- IAM role assignments.
- StudentProfile lifecycle.
- InstructorProfile lifecycle.
- Enrollment lifecycle.
- Teaching assignment lifecycle.

Changing one lifecycle must not silently modify another.

## 8. Specialized Profile Lifecycle

StudentProfile and InstructorProfile have independent lifecycles.

A profile can be created, updated, deactivated, or archived according to its own business rules.

Examples:

- A StudentProfile remains available after a Student role is revoked.
- An InstructorProfile remains available after an Instructor role is revoked.
- Both profiles may remain after the account is suspended.

A profile lifecycle change does not automatically assign or revoke an IAM role.

## 9. Person Merge Policy

Automatic Person merging is prohibited.

The initial release will not provide unrestricted Person merging.

If a duplicate is confirmed, an authorized administrative resolution process may be introduced later.

Any future merge must define:

- Survivor Person.
- Duplicate Person.
- Verification evidence.
- Authorized approving actor.
- Academic record reference handling.
- Account association conflict resolution.
- Specialized profile conflict resolution.
- Audit history.
- Reversal or correction strategy.

A merge must never silently discard academic or financial history.

Until a formal merge capability exists, suspected duplicates must be handled through a controlled administrative process without destructive merging.

## 10. Cross-Module Historical References

Academic modules reference stable identifiers.

They own their historical records.

Person archival, account suspension, or profile deactivation must not automatically delete:

- Enrollments.
- Teaching assignments.
- Attendance records.
- Learning progress.
- Submissions.
- Assessment results.
- Grades.
- Financial transactions.

Any privacy-related erasure or anonymization must follow a separately approved retention policy.

## 11. Audit Requirements

The following operations must be auditable:

- Person creation.
- Person archival and restoration.
- Person contact information changes.
- Person–Account association.
- Association detachment.
- Reassociation.
- Profile creation and lifecycle changes.
- Duplicate resolution.
- Any future Person merge.

Audit records should capture the actor, action, target, timestamp, reason where applicable, and relevant correlation identifier.

Audit logs must avoid unnecessarily duplicating sensitive personal information.

## 12. Security Invariants

1. Identity matching is Academy-scoped.
2. Contact information is not proof of identity.
3. An authenticated and verified account is required for self-service association.
4. Administrators must have explicit authority for manual association.
5. Duplicate detection never automatically merges records.
6. Account suspension does not delete Person information.
7. Role revocation does not automatically delete profiles.
8. Person archival does not delete academic history.
9. Reassociation is explicit and auditable.
10. Account identifiers are never reused.
11. IAM remains authoritative for account lifecycle.
12. People remains authoritative for Person and profile lifecycle.

## 13. Open Questions

- Exact identity verification methods.
- Duplicate detection algorithms.
- Administrator approval requirements for manual association.
- Person merge capability and governance.
- Permanent account removal and privacy erasure.
- Detailed archival and restoration policies.
- Account reassociation restrictions.
- Data retention periods.

These decisions must be settled before implementing destructive lifecycle operations.
