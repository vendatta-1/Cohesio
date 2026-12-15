# ADR-0007: Scoped Role Assignments and Delegated Authorization

**Status:** Proposed
**Date:** 2026-12-11
**Decision Owners:** Cohesio Architecture

## Context

Cohesio has three independent identity contexts:

1. Platform IAM.
2. Tenant Administration IAM.
3. Academy IAM.

The product requires hierarchical administration.

Platform administrators manage Tenants. Tenant administrators manage Academies within their Tenants. Academy administrators manage Academy operations and authorized branch administration. Branch administrators manage permitted activities within their branches.

A simple global role property cannot safely represent these relationships.

A user may also have multiple responsibilities simultaneously, including Student and Instructor, without replacing one assignment with another.

Authorization must therefore account for identity context, permission, scope, assignment lifecycle, and resource-level policies.

## Decision

Cohesio will use scoped Role-Based Access Control with explicit delegated role assignment and module-owned resource authorization.

A RoleAssignment associates:

- An identity in a specific authorization context.
- A role defined in that context.
- An authorized scope.
- The authority responsible for the assignment.
- A lifecycle and effective period.

Multiple assignments may coexist for one identity.

Roles and assignments are not global across identity contexts.

Delegation policies determine which roles and scopes an administrator may assign.

Business modules remain responsible for resource-specific authorization.

## Consequences

### Positive

- Supports Tenant administrators managing multiple Academies.
- Supports Academy and Branch administration.
- Allows multiple simultaneous responsibilities.
- Prevents role assignments from becoming global privileges.
- Makes delegation explicit and auditable.
- Separates IAM authorization from People profiles.
- Supports future custom roles and more advanced policy evaluation.

### Trade-offs

- Authorization evaluation requires scope-aware logic.
- Role assignment requires explicit lifecycle management.
- Delegation policies introduce additional domain concepts.
- Resource-level authorization must be coordinated with business modules.

## Security Requirements

- Authorization fails closed.
- Cross-Academy access is denied by default.
- Scope inheritance must be explicit.
- Role assignment must enforce delegation boundaries.
- Revocation must take effect according to the authoritative server-side authorization state.
- Historical assignments must remain auditable.

## Alternatives Considered

### Global User Role

Rejected because one user may have different responsibilities in different Tenants, Academies, and Branches.

### Roles Stored Only in JWT Claims

Rejected as the sole authorization source because assignments can change or be revoked while tokens remain valid.

### One Independent Role System per Business Module

Rejected because it would fragment identity authorization and make delegation and administration inconsistent.

## Related Decisions

- ADR-0003: Separated Platform and Academy IAM.
- ADR-0004: Authorization Foundation.
- ADR-0006: Three Identity Contexts.
