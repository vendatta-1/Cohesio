# ADR-0004: Contextual Permission-Based Authorization

- Status: Accepted
- Date: 2026-12-11
- Decision owners: Cohesio Architecture

## Context

Cohesio has separate Platform and Academy identity contexts.

Its modules operate on resources with different ownership, organizational scope, assignments, and participation rules.

A single global role hierarchy cannot accurately represent these relationships.

## Decision

Cohesio will use a contextual permission-based authorization foundation.

The model consists of:

- Roles containing permissions.
- Explicit permission identifiers.
- Organizational scope restrictions.
- Resource-level authorization policies owned by business modules.

Platform and Academy authorization data remain independent.

Business modules define their own permissions and enforce resource ownership and business-specific access rules.

The initial implementation direction is ASP.NET Core authorization policies and custom authorization handlers where appropriate.

## Consequences

### Positive

- Consistent authorization concepts across modules.
- Independent Academy permission management.
- Clear separation between IAM and business ownership.
- Support for organizational scope and resource-level policies.
- No dependency on a universal role hierarchy.

### Trade-offs

- More explicit authorization design per module.
- Resource-level policies require business-domain knowledge.
- Scope evaluation and policy caching require careful implementation.

## Rejected Alternatives

### One global role hierarchy

Rejected because different modules and organizational contexts have different access requirements.

### Role-only authorization

Rejected because roles alone cannot adequately represent resource ownership, assignment, participation, and organizational scope.

### Centralized business authorization logic

Rejected because business modules must own their domain-specific resource authorization rules.
