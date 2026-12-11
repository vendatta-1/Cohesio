# Authorization Model

**Status:** Draft
**Version:** 0.2
**Last Updated:** 2026-12-11

## 1. Purpose

This document defines the authorization architecture used throughout Cohesio.

The authorization system must support independent identity contexts, hierarchical organizational scopes, delegated administration, contextual role assignments, and resource-level business authorization.

Authorization must be explicit, auditable, and fail closed.

## 2. Authorization Contexts

Cohesio has three independent identity and authorization contexts.

### 2.1 Platform Context

The Platform context governs Cohesio employees and platform operators.

Examples:
- Platform Administrator
- Platform Support Operator
- Platform Operations Operator

Platform authorization governs Control Plane operations.

A Platform role does not automatically grant access to customer academic data.

### 2.2 Tenant Administration Context

The Tenant Administration context governs customer-side administrators operating at Tenant level.

Examples:
- Tenant Administrator
- Tenant Finance Administrator
- Tenant Operations Administrator

A Tenant Administrator may manage multiple Academies belonging to the authorized Tenant, subject to assigned permissions.

Tenant administrators are not Cohesio employees and are not Academy users merely because they administer Academies.

### 2.3 Academy Context

Each Academy has an independent identity and authorization environment.

Examples:
- Academy Administrator
- Branch Administrator
- Instructor
- Student

Academy roles and permissions belong to the Academy IAM context and are stored in that Academy's database.

An identity in one Academy does not automatically have an identity or authorization in another Academy.

## 3. Core Authorization Concepts

### 3.1 Identity

An authenticated principal belonging to one identity context.

An identity is not a role, Person, StudentProfile, or InstructorProfile.

### 3.2 Permission

A permission represents an explicitly named operation.

Examples:

- tenancy.tenant.read
- tenancy.academy.create
- tenancy.academy.update
- academy.branch.create
- academy.branch.manage
- people.person.read
- people.person.invite
- teaching.assignment.manage
- learning.progress.read

Permissions should describe capabilities rather than UI pages or individual buttons.

### 3.3 Role

A role is a named collection of permissions.

Examples:

- TenantAdministrator
- AcademyAdministrator
- BranchAdministrator
- Instructor
- Student

Roles are defined within their authorization context.

The same role name in different contexts does not imply identical permissions or behavior.

### 3.4 Role Assignment

A RoleAssignment grants a role to an identity within a specific context and scope.

An assignment must identify:

- Identity context
- Subject identity
- Role
- Scope
- Assigning authority
- Assignment timestamp
- Optional effective period
- Current status

One identity may have multiple simultaneous role assignments.

Assignments must not overwrite one another.

### 3.5 Scope

A scope defines the organizational or resource boundary within which an assignment applies.

Supported conceptual scope levels:

- Platform
- Tenant
- Academy
- Branch
- Resource

Not every context supports every scope.

Platform assignments use Platform scope.

Tenant Administration assignments use Tenant scope.

Academy assignments use Academy or Branch scope, with resource-level authorization handled by the owning business module where necessary.

### 3.6 Resource Authorization

Permissions alone are insufficient for certain operations.

Business modules must enforce resource-specific rules.

Examples:

- An Instructor can access only authorized teaching assignments.
- A Student can access only their permitted learning records.
- A Branch Administrator cannot manage another branch without an applicable assignment or explicit policy.
- A user cannot access another Academy's records through an Academy identifier supplied by a client.

Resource authorization belongs to the module that owns the resource.

## 4. Scope Evaluation

Authorization must evaluate the complete context:

1. Authenticated identity.
2. Identity context.
3. Requested permission.
4. Applicable role assignment.
5. Assignment status and effective period.
6. Scope relationship.
7. Resource-level business policy, when applicable.

A permission granted at one scope must not automatically be treated as a permission at every descendant scope.

Any scope inheritance or propagation must be explicitly defined by the relevant authorization policy.

A Tenant Administrator may operate across Academies belonging to their assigned Tenant only when the assigned role and permission authorize the requested operation.

An Academy role must never grant access to a different Academy.

## 5. Delegated Administration

Role assignment is itself a protected operation.

An administrator must not be able to assign arbitrary roles simply because they possess an administrative role.

Delegation policies must determine:

- Which roles an administrator may assign.
- Which scopes they may assign those roles within.
- Whether they may revoke or modify assignments.
- Whether they may invite identities.
- Whether additional approval is required.

An administrator cannot grant permissions beyond their authorized delegation boundaries.

The system must prevent privilege escalation through role assignment.

## 6. Role Assignment Lifecycle

Role assignments must support:

- Pending
- Active
- Suspended
- Revoked
- Expired

The exact lifecycle transitions and validation rules will be defined in the IAM domain model and implementation requirements.

Every assignment and lifecycle transition must be auditable.

Historical assignments must remain available for reporting and accountability.

Revoking one assignment must not revoke unrelated assignments.

## 7. Invitations and Registration

Invitations and public registration must follow context-specific policies.

Examples:

- A Cohesio operator provisions a Tenant Administrator.
- An authorized Tenant Administrator provisions or invites an Academy Administrator.
- An Academy Administrator manages Academy-level administration.
- An authorized Academy administrator invites instructors.
- Public student registration follows the Academy's registration policy.

The identity context that receives an invitation determines where the resulting identity is created.

An invitation does not automatically create an identity in another context.

## 8. Authentication and Authorization Separation

Authentication proves the identity of the caller.

Authorization determines whether that identity may perform an operation.

ASP.NET Core Identity is the initial identity-management technology.

Authorization must not rely exclusively on role names embedded in client-controlled data.

The server must resolve the trusted identity context and applicable assignments.

Tokens may carry the minimum claims necessary to identify the authenticated principal and context.

Current authorization state must remain authoritative on the server. Long-lived tokens must not preserve revoked permissions indefinitely.

## 9. Module Responsibilities

### IAM

IAM owns:

- Identity contexts.
- Role definitions.
- Permission definitions.
- Role assignments.
- Delegation policies.
- Invitation authorization.
- Assignment lifecycle.
- Authorization-related audit history.

### Tenancy

Tenancy owns Tenant, Academy, Branch, domain, and organizational relationships.

IAM uses trusted organizational relationships when evaluating scope.

### People

People owns Person and specialized personal profiles.

People does not own roles, permissions, or role assignments.

### Business Modules

Each business module owns its resources and resource-level business policies.

IAM does not replace business-specific authorization.

## 10. Security Invariants

The following invariants are mandatory:

1. Authorization fails closed.
2. Identity contexts remain independent.
3. Academy identities are isolated between Academies.
4. Tenant authorization never implies Platform authorization.
5. Platform authorization never implies unrestricted access to customer academic data.
6. Roles do not automatically grant access outside their assigned scope.
7. Role assignment is a privileged operation governed by delegation.
8. Client-supplied identifiers never establish authorization.
9. Resource ownership and access rules are enforced by the owning module.
10. Cross-Academy access is denied by default.
11. Authorization changes are auditable.
12. Revoked or expired assignments cannot authorize new operations.

## 11. Initial Implementation Direction

The initial implementation will use:

- ASP.NET Core Identity for identity management.
- ASP.NET Core authorization policies and handlers.
- Explicit permission identifiers.
- Server-side role assignment and scope evaluation.
- Module-owned resource authorization.
- Auditable role assignment lifecycle operations.

The design will remain compatible with future authorization caching and policy evaluation optimization.

No distributed authorization service or external IAM platform is required for the initial modular monolith.

## 12. Open Design Questions

The following details require further domain and implementation decisions:

- Exact role and permission catalog.
- Whether custom Academy roles are supported in the initial release.
- Detailed delegation policy representation.
- Emergency access and support procedures.
- Authorization caching and invalidation strategy.
- Fine-grained resource-sharing policies.

These questions must not weaken the security invariants defined above.
