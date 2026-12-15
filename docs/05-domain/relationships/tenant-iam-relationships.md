# Tenant IAM Domain Relationships

## 1. Purpose

This document describes the relationships between Tenant IAM concepts and the organizational model.

## 2. Identity Boundary

Tenant IAM manages identity and authorization for Tenant-level administration.

It is not the identity provider for platform operators or academy-local users.

## 3. Core Relationships

### Tenant Account and Tenant Membership

A Tenant Membership associates an account with participation in a Tenant.

Membership is the subject used for tenant authorization.

### Tenant Membership and Role Assignment

A membership may receive role assignments according to the Tenant IAM authorization model.

Each assignment must identify its role and applicable scope.

### Tenant Role and Permission

A Tenant Role groups one or more permissions.

The role's permissions are effective only through a valid assignment.

### Tenant and Academy

Tenancy owns the organizational relationship between a Tenant and its Academies.

Tenant IAM may use that relationship to validate administrative scope but does not own the Academy lifecycle.

## 4. Relationship Overview

```text
Tenant
  |
  +-- TenantAccount
  |       |
  |       +-- TenantMembership
  |                 |
  |                 +-- TenantRoleAssignment
  |                           |
  |                           +-- TenantRole
  |                                  |
  |                                  +-- TenantRolePermission
  |                                             |
  |                                             +-- TenantPermission
  |
  +-- Academies (owned by Tenancy)
```

The diagram is conceptual and does not imply that Tenant IAM owns the Tenant or Academy records.

## 5. People Integration

- Tenant IAM owns tenant-context accounts and memberships.
- People owns person profiles.
- Account-to-Person association must follow the approved identity-resolution rules.
- A matching email address or name is not sufficient proof of identity.

## 6. Tenancy Integration

Tenant IAM depends on Tenancy-owned organizational information to validate scope.

It must not directly modify Tenancy-owned records.

Changes must be communicated through explicit application contracts or integration events.

## 7. Relationship Invariants

1. A Tenant Membership belongs to one Tenant.
2. A role assignment cannot cross Tenant boundaries.
3. A role must belong to the appropriate Tenant authorization context.
4. A scope must be valid for the owning Tenant.
5. Membership status must be considered during authorization.
6. Account existence alone does not establish Tenant membership.
7. Membership existence alone does not grant every Tenant permission.

## 8. Cross-Module Relationships

Tenant IAM must not directly depend on Academy IAM data.

Academy-local authorization remains the responsibility of Academy IAM.

Cross-module communication must preserve ownership boundaries and use explicit contracts.
