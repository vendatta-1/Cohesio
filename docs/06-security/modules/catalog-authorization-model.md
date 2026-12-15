# Catalog and Curriculum Authorization Model

## 1. Purpose

This document defines the authorization boundaries for Catalog and Curriculum capabilities.

The Catalog and Curriculum SRS, domain model, business rules, and accepted architecture decisions remain authoritative.

## 2. Ownership

Catalog and Curriculum owns:

- Course catalog management.
- Learning path management.
- Curriculum structures.
- Catalog and curriculum lifecycle operations.

It does not own:

- Authentication identities.
- Academy membership.
- Role definitions belonging to Academy IAM.
- Course Offering availability.
- Tenant or Platform administration.

## 3. Authorization Context

Catalog and Curriculum operations are performed within an Academy context.

The authorization decision must use:

- The authenticated identity.
- The Academy identity context.
- The relevant Academy Membership.
- The requested permission.
- The target resource.
- The applicable organizational scope.

Authentication alone is insufficient.

## 4. Authorization Responsibilities

Academy IAM is responsible for:

- Academy accounts.
- Academy memberships.
- Roles and permissions.
- Role assignments.
- Authorization identity context.

Catalog and Curriculum is responsible for:

- Declaring the capabilities required by its use cases.
- Enforcing authorization at its application boundary.
- Validating resource ownership and applicable scope.
- Preventing unauthorized state changes.

## 5. Protected Capabilities

The authorization model must distinguish at least the following categories of operation:

| Capability category | Protected operations |
|---|---|
| Course catalog | Create, view, update, archive, and manage courses. |
| Learning paths | Create, view, update, and manage learning paths. |
| Curriculum | Create, view, update, and manage curriculum structures. |
| Catalog administration | Manage catalog-level configuration and administrative operations. |

These are capability categories, not finalized permission identifiers.

Exact permission codes must be defined in the authoritative Academy authorization catalog and implemented consistently.

## 6. Authorization Rules

1. Every protected command must be authorized before its state changes are committed.
2. Queries exposing restricted information must also enforce authorization.
3. Resource access must validate Academy ownership.
4. Branch-specific restrictions must be enforced where the use case requires branch scope.
5. A user must not access another Academy's catalog resources.
6. Missing identity context must result in denied access.
7. Unknown permissions must be denied.
8. Authorization must not rely solely on UI visibility.
9. Resource ownership must not be inferred from client-supplied identifiers without validation.

## 7. Cross-Module Boundaries

Catalog and Curriculum must not directly manage Academy IAM role assignments.

It must not own Course Offering availability rules.

When Course Offerings needs catalog information, communication must follow the approved integration contracts.

## 8. Audit

Sensitive catalog and curriculum changes should record the responsible actor and relevant timestamps according to the shared auditing standard.

Audit records must not contain authentication secrets.

## 9. Implementation Guidance

- Use the Academy IAM authorization contract.
- Declare required permissions at the application/use-case boundary.
- Validate Academy and resource scope.
- Keep authorization decisions independent of presentation-layer controls.
- Avoid introducing a second permission system inside Catalog and Curriculum.

## 10. Open Decisions

The exact permission identifiers, default role assignments, and branch-specific capability matrix must be finalized against the Academy IAM authorization catalog and Catalog and Curriculum SRS before implementation.
