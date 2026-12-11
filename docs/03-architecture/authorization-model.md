# Cohesio Authorization Model

## 1. Purpose

This document defines the authorization foundation used across Cohesio.

It establishes common authorization concepts while allowing individual modules to define their own business-specific access rules.

## 2. Authentication and Authorization

Authentication establishes the identity of the requesting principal.

Authorization determines whether that principal may perform a requested operation.

Resource authorization additionally evaluates whether the principal may access a particular resource under the applicable ownership, assignment, participation, and business rules.

Successful authentication does not imply unrestricted authorization.

## 3. Authorization Contexts

Cohesio has two independent authorization contexts:

### 3.1 Platform Context

Used for Cohesio employees and authorized platform operators.

It uses Platform.Identity and the Control Plane authorization data.

### 3.2 Academy Context

Used by users authenticated within a specific Academy.

It uses that Academy's Academy.Identity and authorization data.

Platform and Academy roles, permissions, and assignments are never implicitly interchangeable.

## 4. Roles

A role is a named collection of permissions assigned within an authorization context.

Examples of Academy roles include:

- Academy Administrator
- Branch Administrator
- Instructor
- Student

These are illustrative roles, not a mandatory fixed role catalogue.

Requirements:

- Roles belong to their owning authorization context.
- Academy roles are independently managed per Academy.
- Platform roles are managed independently.
- A role may contain multiple permissions.
- Users may receive multiple roles where policy allows.
- Role assignments must be auditable.
- Role names do not establish access without permission evaluation.
- Role definitions must not be treated as global identities or business ownership records.

## 5. Permissions

A permission represents a specific capability.

Permission identifiers must be stable, explicit, and machine-readable.

Examples:

- courses.view
- courses.create
- courses.update
- courses.publish
- enrollments.view
- enrollments.manage
- assessments.grade
- users.invite
- users.manage

Requirements:

- Permissions must be evaluated within the active authorization context.
- Platform and Academy permissions are separate.
- Modules own their permission definitions.
- Permission identifiers must have documented meaning.
- Permissions should follow a consistent resource.action naming convention.
- Permission changes must be auditable.
- Unknown permissions must not grant access.

## 6. Scope

Scope restricts where an authorization assignment or permission may be exercised.

Potential organizational scopes include:

- Academy
- Branch
- Department
- Program
- Course Offering

The applicable scope depends on the owning module and its domain model.

Requirements:

- Scope must be explicit where organizational restrictions apply.
- A broader role must not automatically override a narrower resource boundary.
- Scope evaluation must be performed server-side.
- Scope identifiers must be validated against the current Academy.
- A scope reference from another Academy must never grant access.
- Scope assignments must be auditable.

## 7. Resource-Level Authorization

Modules own resource-level authorization policies.

Examples:

- An instructor may grade submissions only for an offering to which they are assigned.
- A student may access only their own submissions and authorized learning materials.
- A branch administrator may manage resources within their assigned branch.
- An Academy administrator may manage Academy resources within their granted permissions.

Requirements:

- Resource ownership and relationships must be evaluated by the owning module.
- Resource identifiers must not be trusted as proof of authorization.
- Modules must enforce their business rules even when the caller has a broad permission.
- Authorization must be checked for every protected operation.
- List and search operations must filter inaccessible resources, not merely protect individual record endpoints.

## 8. Authorization Evaluation

The conceptual evaluation sequence is:

1. Resolve the trusted Platform or Academy context.
2. Authenticate the principal within that context.
3. Identify the requested operation and required permission.
4. Evaluate the principal's permission assignments.
5. Evaluate applicable organizational scope.
6. Evaluate resource-level business rules.
7. Allow or deny the operation.
8. Record security-relevant decisions and privileged actions according to auditing policy.

Authorization must deny access when required context or policy information cannot be established safely.

## 9. Module Ownership

IAM owns:

- Identity-context boundaries.
- Role and permission assignment infrastructure.
- Authorization-related abstractions.
- Common authorization evaluation mechanisms.
- Platform and Academy authorization persistence.

Business modules own:

- Their permission definitions.
- Resource ownership rules.
- Assignment and participation relationships.
- Resource-level authorization policies.
- Business-specific authorization requirements.

Business modules must not access IAM internal persistence directly.

## 10. Cross-Module Authorization

Modules must not query another module's internal tables to determine authorization.

Cross-module authorization information must be provided through explicit contracts or supported application-level integration.

The owning module remains responsible for authoritative resource and relationship checks.

Cross-Academy access is denied by default and requires a separately defined, explicitly authorized integration.

## 11. Cross-Organization Programs

Consortium and Joint Program participation does not grant unrestricted access to a participating Academy.

Program-specific permissions and participation must be evaluated in their appropriate context.

Access to provider-owned courses, instructors, assessments, and grades remains under the provider's ownership and authorization policies.

Only explicitly authorized information may be shared across participating organizations.

## 12. Auditing

The system must audit security-sensitive authorization changes and privileged operations, including:

- Role creation and modification.
- Permission assignment changes.
- User role assignment and revocation.
- Scope assignment changes.
- Privileged administrative actions.
- Sensitive access grants and revocations.

Audit records must identify the actor, action, affected resource, context, and timestamp where applicable.

## 13. Initial Implementation Direction

The initial authorization implementation will use ASP.NET Core authorization policies and custom authorization handlers where required.

Permission and role persistence must remain separated between Platform.Identity and each Academy.Identity.

Resource-level authorization will be implemented by the owning business modules.

The architecture must not depend on a single universal role hierarchy or a universal resource authorization handler.

## 14. Open Decisions

- Whether roles are entirely database-managed or include immutable system roles.
- Whether custom Academy roles are supported in the first release.
- Permission inheritance between organizational scopes.
- Whether users can receive direct permissions in addition to roles.
- How temporary role and scope assignments are represented.
- Whether delegation and acting-on-behalf-of are supported.
- How authorization policy changes affect active sessions.
- Exact permission catalogues for each module.
- Authorization caching and invalidation strategy.
- Cross-module policy evaluation contracts.

## 15. Acceptance Principles

1. Platform and Academy authorization remain independent.
2. Roles are permission collections, not unrestricted access grants.
3. Permissions are evaluated within the correct context.
4. Organizational scope is enforced server-side.
5. Business modules own resource-level authorization.
6. Cross-Academy access is denied by default.
7. Authorization fails closed when required information is unavailable.
8. Security-sensitive authorization changes are auditable.
