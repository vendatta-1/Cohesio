# ADR-0009: Conservative Person Identity Resolution

**Status:** Proposed
**Date:** 2026-12-11
**Decision Owners:** Cohesio Architecture

## Context

People records may be created through different workflows.

A student may later become an instructor. An invited instructor may already have an Academy account and Person record.

Cohesio must reuse existing identities when appropriate without accidentally associating two different individuals.

Names, emails, and phone numbers are not guaranteed to be unique or reliable proof of identity.

Academy isolation also prohibits automatic identity matching across Academies.

## Decision

Cohesio will use conservative, Academy-scoped identity resolution.

The following rules apply:

1. Identity resolution is restricted to one Academy.
2. A verified authenticated Academy account is the preferred basis for self-service Person association.
3. Contact information is a matching signal, not proof of identity.
4. Duplicate candidates may be identified for authorized review.
5. Automatic Person merging is prohibited.
6. Manual association requires authorization and appropriate verification.
7. Association changes are auditable.
8. Person merge functionality is deferred until a separate decision establishes its governance and safety requirements.

## Consequences

### Positive

- Prevents accidental identity merging.
- Supports existing students becoming instructors.
- Preserves Academy isolation.
- Avoids treating email as a globally unique identity.
- Makes account association explicit and auditable.

### Trade-offs

- Some duplicate cases require administrative review.
- Identity resolution may require additional verification steps.
- Automated deduplication is intentionally limited.

## Alternatives Considered

### Automatic Matching by Email

Rejected because contact emails may be shared, changed, duplicated, or unrelated to login identifiers.

### Automatic Matching by Name and Date of Birth

Rejected because matching attributes are not sufficient proof of identity and may introduce privacy risks.

### Global Person Identity

Rejected because Academies maintain independent identity and personal information boundaries.

### Automatic Person Merge

Rejected because merging may affect academic history, account associations, and personal information in ways that cannot safely be reversed without explicit governance.

## Security Requirements

- Cross-Academy matching is prohibited.
- Association requires verified identity or authorized administrative verification.
- Duplicate candidates must not be exposed to unauthorized users.
- Merge operations are prohibited until separately approved.

## Related Decisions

- ADR-0005: Person Profile Composition.
- ADR-0006: Three Identity Contexts.
- ADR-0008: Person–Account Association and Lifecycle Ownership.
