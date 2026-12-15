# Academy IAM Domain Relationships

## 1. Purpose

This document defines the relationships between Academy IAM concepts and their organizational boundaries.

## 2. Identity Boundary

Academy IAM operates inside one Academy.

The Academy is the owner of its identity context and identity data.

An identity from Platform IAM or Tenant IAM must not automatically be treated as an Academy identity.

## 3. Core Relationships

### Academy Account and Academy Membership

An Academy Membership associates an Academy Account with participation in the Academy.

The membership lifecycle is independent from the existence of the person's profile in the People domain.

### Academy Membership and Role Assignment

A membership may receive role assignments according to the approved Academy IAM authorization model.

Each assignment must identify the role and the scope at which it applies.

### Role and Permission

A role groups one or more permissions.

A role assignment grants the membership the role's permissions only within the assignment's valid scope.

### Academy and Branch

The Academy owns its Branches.

A branch-scoped authorization assignment must reference a branch belonging to the same Academy.

## 4. Relationship Overview

```text
Academy
  |
  +-- AcademyAccount
  |       |
  |       +-- AcademyMembership
  |                 |
  |                 +-- AcademyRoleAssignment
  |                           |
  |                           +-- AcademyRole
  |                                  |
  |                                  +-- AcademyRolePermission
  |                                             |
  |                                             +-- AcademyPermission
  |
  +-- Branch
```

The diagram is conceptual. It does not imply that Academy itself is stored as a normal row in the Academy database.

## 5. People Integration

People and Academy IAM have separate responsibilities.

- Academy IAM owns authentication identity, membership, and authorization.
- People owns person profiles and person-related lifecycle.
- Association between an account and a Person must follow the approved identity-resolution rules.
- A profile must not be created or linked using an unsafe assumption that matching names or email addresses prove identity.

## 6. Relationship Invariants

1. An Academy Membership cannot belong to another Academy.
2. A Role Assignment cannot reference a membership from another Academy.
3. A branch-scoped assignment cannot reference a Branch from another Academy.
4. A role must belong to the applicable Academy authorization context.
5. Permission evaluation must include membership status and assignment scope.
6. Account existence alone does not establish membership.
7. Membership existence alone does not establish a particular permission.

## 7. Cross-Module Relationships

Cross-module references must not create direct ownership of another module's data.

Use explicit contracts and integration events when information must be communicated across module boundaries.

No cross-Academy SQL relationships or distributed foreign keys are permitted.
