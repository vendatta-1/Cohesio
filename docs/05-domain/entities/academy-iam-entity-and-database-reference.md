# Academy IAM Entity and Database Reference

## 1. Purpose

This document describes the logical domain and persistence reference for Academy Identity and Access Management.

The Academy IAM SRS, Academy IAM domain model, lifecycle, architecture documentation, and accepted ADRs remain authoritative.

## 2. Ownership Boundary

Academy IAM owns identity and authorization within one Academy.

Each Academy has an independent database and identity context.

Academy IAM must not become the owner of:

- Platform operator identities.
- Tenant administration identities.
- People profile lifecycle.
- Course and curriculum data.
- Subscription and billing data.

References to external concepts must use explicit identifiers and integration contracts.

## 3. Core Concepts

### 3.1 Academy Account

Represents an authentication identity belonging to an Academy.

Responsibilities:

- Maintain academy-local account identity.
- Support account lifecycle.
- Provide the identity reference used by academy membership.
- Maintain authentication-related state owned by Academy IAM.

An Academy Account must not be treated as a global platform account.

### 3.2 Academy Membership

Represents an account's participation in an Academy.

Responsibilities:

- Associate an Academy Account with its Academy membership.
- Represent membership lifecycle.
- Provide the subject for academy authorization.
- Support scoped role assignments.

Membership must be evaluated within the owning Academy.

### 3.3 Role

Represents a named authorization role available within the Academy context.

A role groups permissions. It does not independently prove that an account is authorized; an applicable assignment is required.

### 3.4 Permission

Represents a specific capability that can be evaluated by Academy IAM.

Permission definitions must be stable and must not be confused with role assignments.

### 3.5 Role Assignment

Represents the assignment of a role to an Academy Membership.

The assignment must preserve its authorization scope.

Where the approved model supports branch-scoped assignments, the referenced Branch must belong to the same Academy.

## 4. Logical Data Reference

The following is a conceptual persistence reference, not a finalized EF Core migration.

| Concept | Logical record | Responsibility |
|---|---|---|
| Account | AcademyAccount | Academy-local authentication identity. |
| Membership | AcademyMembership | Account participation in an Academy. |
| Role | AcademyRole | Academy authorization role. |
| Permission | AcademyPermission | Permission definition. |
| Role permission | AcademyRolePermission | Role-to-permission association. |
| Role assignment | AcademyRoleAssignment | Membership role assignment and scope. |

Actual table names, column names, credential storage, and provider-specific identity tables must follow the approved implementation and persistence standards.

## 5. Relationships

- An Academy Account may have one or more membership records only if the approved identity model permits it.
- An Academy Membership belongs to one Academy.
- An Academy Membership references an Academy Account.
- A Role may contain multiple Permissions.
- A Permission may belong to multiple Roles.
- A Membership may receive multiple Role Assignments.
- A Role Assignment references one Membership and one Role.
- A scoped assignment must reference a valid scope in the same Academy.

## 6. Data Integrity

The persistence model must enforce:

1. Account identifiers are unique within the Academy identity boundary.
2. Membership references cannot cross Academy boundaries.
3. Role-permission associations must reference existing records.
4. Role assignments must reference valid memberships and roles.
5. Branch-scoped assignments must not reference a branch belonging to another Academy.
6. Revoked or inactive memberships must not grant authorization.
7. Identity records must not be physically deleted where retention or audit rules require preservation.

## 7. Indexing and Constraints

Candidate constraints, subject to the final SRS and EF Core model:

- Unique account identifier within its defined identity namespace.
- Unique membership association according to the approved account-membership cardinality.
- Unique role-permission pair.
- Index membership status and lifecycle queries.
- Index role assignments by membership and scope.
- Foreign keys for all owned relationships.

## 8. Security and Privacy

- Credentials and authentication secrets must be protected using approved authentication mechanisms.
- Passwords must never be stored as plaintext.
- Authorization decisions must use the Academy identity context.
- Academy identity data must remain within the Academy database boundary.
- Audit data must not expose credentials or authentication secrets.

## 9. Open Implementation Details

The exact account provider schema, invitation representation, external identity linking, and final cardinality constraints must be taken from the approved Academy IAM SRS and implementation decisions.

Do not introduce additional entities solely because they are common in other IAM systems.
