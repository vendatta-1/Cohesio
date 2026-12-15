# Tenant IAM Entity and Database Reference

## 1. Purpose

This document describes the logical domain and persistence reference for Tenant Identity and Access Management.

The Tenant IAM SRS, domain model, lifecycle, architecture documentation, and accepted ADRs remain authoritative.

## 2. Ownership Boundary

Tenant IAM owns identity and authorization within the Tenant administration context.

Tenant IAM is distinct from:

- Platform IAM, which manages platform operators.
- Academy IAM, which manages academy-local identities.
- People, which owns person profiles.
- Tenancy, which owns tenant and academy organizational lifecycle.

Tenant IAM operates in the central Control Plane persistence boundary.

## 3. Core Concepts

### 3.1 Tenant Account

Represents an authentication identity within the Tenant IAM context.

It must not be treated as a Platform or Academy account.

### 3.2 Tenant Membership

Represents an account's participation in a Tenant.

Membership is the authorization subject for tenant administration.

### 3.3 Tenant Role

Represents a named group of tenant administration permissions.

### 3.4 Tenant Permission

Represents a capability available within the Tenant IAM authorization model.

### 3.5 Tenant Role Assignment

Associates a Tenant Membership with a Tenant Role and the applicable organizational scope.

The assignment must not exceed the authority granted by the tenant authorization model.

## 4. Logical Data Reference

The following is a conceptual persistence reference, not a finalized migration.

| Concept | Logical record | Responsibility |
|---|---|---|
| Account | TenantAccount | Tenant-context authentication identity. |
| Membership | TenantMembership | Account participation in a Tenant. |
| Role | TenantRole | Tenant authorization role. |
| Permission | TenantPermission | Permission definition. |
| Role permission | TenantRolePermission | Role-to-permission association. |
| Role assignment | TenantRoleAssignment | Membership role assignment and scope. |

Actual table names and authentication provider tables must follow the approved implementation and persistence standards.

## 5. Relationships

- A Tenant Membership references a Tenant Account.
- A Tenant Membership belongs to one Tenant.
- A Tenant Role groups Tenant Permissions.
- A Tenant Role Assignment associates a Membership with a Role.
- An assignment must preserve the scope permitted by the Tenant IAM model.
- An Academy-related administrative scope must be validated against Tenancy ownership data.

## 6. Data Integrity

The persistence model must enforce:

1. Tenant memberships cannot cross tenant boundaries.
2. Role assignments must reference valid memberships and roles.
3. Role-permission associations must reference existing records.
4. Scope references must belong to the relevant Tenant.
5. Inactive memberships must not grant authorization.
6. Required audit and lifecycle information must be retained.

## 7. Persistence Boundary

Tenant IAM belongs to the Control Plane database boundary.

It must not store Academy-local credentials or become the owner of Academy IAM data.

Cross-module references must use explicit identifiers and contracts.

## 8. Indexing and Constraints

Candidate constraints, subject to the final SRS and implementation:

- Unique account identifier within its identity namespace.
- Unique membership association according to the approved cardinality.
- Unique role-permission pair.
- Index memberships by tenant and lifecycle status.
- Index role assignments by membership and scope.
- Foreign keys for owned relationships.

## 9. Security

- Authentication secrets must be protected.
- Tenant authorization must always evaluate the Tenant context.
- Tenant users must not access another Tenant's administrative data.
- Academy scope must be validated before granting academy-related administration.
- Administrative operations must be auditable.

## 10. Open Implementation Details

Exact account-provider mappings, invitation entities, role cardinalities, and final scope representation must follow the Tenant IAM SRS and accepted architecture decisions.

Do not introduce additional entities without an identified business requirement.
