# IAM Domain Implementation Baseline

- **Status:** Proposed
- **Date:** 2026-12-27
- **Related Decision:** ADR-0023

## 1. Purpose

This document defines the implementation baseline for:

`src/IAM/Cohesio.IAM.Domain`

It translates existing IAM requirements, architecture decisions, domain models, and business rules into practical implementation constraints.

It does not replace the individual Platform, Tenant, or Academy IAM documentation.

## 2. Domain Project Organization

The Domain project organizes code by identity context and business capability.

    Cohesio.IAM.Domain/
    ├── Platform/
    │   ├── Operators/
    │   ├── Roles/
    │   ├── Permissions/
    │   ├── RoleAssignments/
    │   └── Delegations/
    │
    ├── Tenant/
    │   ├── Accounts/
    │   ├── Memberships/
    │   ├── Roles/
    │   ├── Permissions/
    │   ├── RoleAssignments/
    │   ├── Delegations/
    │   ├── Invitations/
    │   ├── AcademyProvisioning/
    │   └── SecurityPolicies/
    │
    └── Academy/
        ├── Accounts/
        ├── Memberships/
        ├── Roles/
        ├── Permissions/
        ├── RoleAssignments/
        ├── Delegations/
        ├── Invitations/
        └── SecurityPolicies/

Create folders when their first implementation is needed. Empty folders are unnecessary.

## 3. Context Ownership

### 3.1 Platform

Platform IAM owns platform operator identity and platform-level authorization.

The initial identity aggregate is `PlatformOperator`.

Do not introduce `PlatformAccount` as a replacement for the documented PlatformOperator concept.

### 3.2 Tenant

Tenant IAM owns tenant administration identities and their participation in tenant administration.

Tenant accounts and tenant memberships are separate concepts.

A tenant account may participate in multiple tenant memberships according to the documented business rules.

Tenant role assignments belong to tenant memberships.

### 3.3 Academy

Academy IAM owns academy-local accounts and access management.

Academy accounts and academy memberships are separate concepts.

Academy account ownership and membership lifecycle must follow the Academy IAM domain model and ADR-0021.

The Academy role-assignment subject conflict has been resolved by **ADR-0025**: `AcademyRoleAssignment` binds to `AcademyMembershipId` and supports `Academy`, `Branch`, and `Resource` scopes.

For the full versioned IAM implementation reference (Domain, Application, Infrastructure, Authentication, Presentation, and change history), see [docs/09-engineering/iam/README.md](iam/README.md).

## 4. Shared BuildingBlocks

Reuse existing BuildingBlocks implementations where applicable:

- Strongly typed identifiers
- Entity and BaseEntity
- AggregateRoot
- ActorReference
- IdentityContext
- Domain event abstractions
- Domain exceptions

Do not duplicate audit fields or create alternative base entity classes inside IAM.

Before depending on BaseEntity auditing, verify that its implementation matches the approved entity and aggregate auditing standard.

## 5. Domain Modeling Rules

1. Implement business rules from the corresponding context documentation.
2. Keep Platform, Tenant, and Academy concepts independent.
3. Do not create generic Account, Membership, Role, or RoleAssignment entities shared across contexts.
4. Do not introduce a global ScopeType enum.
5. Keep authorization scopes context-specific.
6. Use strongly typed identifiers.
7. Protect aggregate invariants through domain behavior.
8. Avoid public setters that allow invalid state changes.
9. Do not put persistence or framework dependencies in Domain.
10. Do not introduce abstractions without a concrete use case.

## 6. Authorization Scope Ownership

The contexts have different authorization scopes.

| Context | Documented scopes |
|---|---|
| Platform | Platform, Tenant, Academy, Resource |
| Tenant | Tenant, Academy, Resource |
| Academy | Academy, Branch, Resource |

These scopes must not be combined into one global domain enum.

## 7. Domain Events

Domain events should represent meaningful business facts.

Examples:

- Platform operator activated
- Tenant membership activated
- Academy membership suspended

These are examples only. An event should be implemented when its business meaning and required consumers are established.

Do not generate events for every CRUD operation.

Use existing BuildingBlocks domain event abstractions.

Do not implement inbox, outbox, or event-bus infrastructure as part of the Domain project.

## 8. Deferred Capabilities

The following capabilities are not part of the initial Domain foundation unless their dependencies require them:

- Platform emergency access
- Platform customer-data access grants
- Advanced tenant provisioning workflows
- Advanced security-policy workflows
- Authentication session persistence
- Inbox and outbox processing
- External identity-provider implementation

Deferring implementation does not remove these capabilities from the documented product scope.

## 9. Implementation Order

The initial implementation should follow this sequence:

1. Verify BuildingBlocks compatibility and auditing behavior.
2. Implement Platform operator identity.
3. Implement Platform roles and permissions.
4. Implement Platform role assignments.
5. Implement Tenant account and membership foundations.
6. Implement Tenant roles, permissions, and assignments.
7. Resolve Academy role-assignment subject before implementing it.
8. Implement Academy account and membership foundations.
9. Implement Academy roles, permissions, and assignments.
10. Implement remaining context-specific capabilities when their dependencies are ready.

The exact order may change when a documented dependency requires it.

## 10. Documentation Requirements

Every implementation change must be checked against the corresponding documentation.

When implementation reveals a missing or incorrect business rule:

1. Stop and identify the inconsistency.
2. Update the relevant domain, architecture, or requirements document.
3. Record architectural decisions through an ADR when necessary.
4. Only then continue implementation.

Do not silently change architectural decisions through code.

## 11. References

- ADR-0023: Single IAM Module with Three Independent Identity Contexts
- Platform IAM domain model
- Tenant IAM domain model
- Academy IAM domain model
- Platform IAM business rules
- Tenant IAM business rules
- Academy IAM business rules
- Entity, Aggregate Root & Auditing standard
- Domain Events and Dispatch standard
