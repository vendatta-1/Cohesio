# ADR-0008: Person–Account Association and Lifecycle Ownership

**Status:** Proposed
**Date:** 2026-12-11
**Decision Owners:** Cohesio Architecture

## Context

Cohesio separates Academy IAM from the People module.

Academy IAM owns authentication accounts, credentials, account security, roles, permissions, and role assignments.

People owns Person records and specialized personal profiles.

The product requires support for:

- People who do not have authentication accounts.
- Accounts that exist before personal profile completion.
- Existing students becoming instructors.
- Multiple specialized profiles belonging to one person.
- Independent account and personal profile lifecycles.
- Reuse of existing accounts without duplicate Person records.

Storing personal information inside IAM would mix authentication concerns with business identity.

Making People responsible for account credentials or role assignments would violate module boundaries.

## Decision

People owns Person records, specialized profiles, and the optional Person–Account association.

Academy IAM remains the sole owner of Academy authentication accounts and authorization assignments.

The association follows these rules:

1. A Person may have zero or one associated Academy account.
2. An Academy account may be associated with zero or one Person.
3. The association is restricted to the same Academy.
4. The association stores only the reference required to identify the Academy account.
5. The association does not contain credentials or authentication secrets.
6. Association and reassociation require authorized workflows.
7. Association changes are auditable.
8. Removing an association does not automatically delete either record.

A Person may exist before an account is associated.

An Academy IAM account may exist before a Person is created or completed.

StudentProfile and InstructorProfile remain optional compositions of Person and are not substitutes for IAM role assignments.

## Consequences

### Positive

- Maintains clear ownership boundaries.
- Supports account reuse.
- Prevents duplicate people when responsibilities change.
- Supports Student and Instructor profiles simultaneously.
- Allows personal information to exist independently of authentication.
- Keeps credentials and authorization outside People.

### Trade-offs

- Account association requires coordination between modules.
- Cross-module workflows must handle partial failures.
- Duplicate detection and reassociation require explicit policies.
- Integration must be idempotent and auditable.

## Alternatives Considered

### Store Person Information Inside Academy IAM

Rejected because authentication and personal profile management have different responsibilities and lifecycles.

### Let People Own Academy Accounts

Rejected because People must not manage authentication, credentials, or authorization.

### Create a New Person for Every Role

Rejected because one individual may have multiple responsibilities and must retain one coherent Person identity within an Academy.

### Use One Global Person Across All Academies

Rejected because Academy identities and personal records are independently isolated.

## Security Requirements

- Cross-Academy associations are prohibited.
- Account association must verify the target Academy identity.
- Association must not grant permissions.
- Account existence must not be disclosed through public registration.
- Sensitive association operations must be authorized and audited.

## Related Decisions

- ADR-0003: Separated Platform and Academy IAM.
- ADR-0005: Person Profile Composition.
- ADR-0006: Three Identity Contexts.
- ADR-0007: Scoped Role Assignments.
