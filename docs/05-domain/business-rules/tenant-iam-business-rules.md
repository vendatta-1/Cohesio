# Tenant IAM Business Rules

## 1. Purpose

This document defines the business rules for identity and authorization within the Tenant administration context.

The Tenant IAM SRS and accepted architecture decisions remain authoritative.

## 2. Identity Context Rules

1. Tenant IAM is separate from Platform IAM and Academy IAM.
2. Tenant identities must be evaluated within their Tenant context.
3. A Tenant account is not automatically an Academy account.
4. A Tenant account is not a Platform operator account.
5. Authentication does not automatically grant authorization.

## 3. Account Rules

1. Tenant accounts belong to the Tenant IAM context.
2. Account identifiers must be unique according to the approved identity namespace.
3. Credentials must be protected using approved authentication mechanisms.
4. Inactive or disabled accounts must not authenticate successfully.
5. Security-sensitive account changes must be auditable.

## 4. Membership Rules

1. Tenant administration requires a valid Tenant Membership.
2. A membership belongs to one Tenant.
3. Membership status must be checked during authorization.
4. Suspended or revoked memberships must not grant normal access.
5. Account existence does not imply membership.
6. Person profiles must not be treated as memberships.

## 5. Role and Permission Rules

1. Roles group permissions.
2. Permissions represent defined capabilities.
3. Permissions are effective only through a valid role assignment.
4. Role assignments must reference valid memberships and roles.
5. Authorization must evaluate the requested operation and its scope.
6. Unknown permissions must be denied.
7. Revoked assignments must no longer grant access.

## 6. Organizational Scope Rules

1. Tenant-level access is restricted to the owning Tenant.
2. Academy-related administration must be restricted to Academies owned by that Tenant.
3. Scope must be validated against Tenancy-owned organizational information.
4. A Tenant administrator must not gain Platform IAM privileges.
5. Tenant IAM must not grant Academy-local permissions that belong to Academy IAM.
6. Missing or invalid scope information must result in denied access.

## 7. People Integration Rules

1. Tenant IAM owns accounts and memberships.
2. People owns person profiles.
3. Account-to-Person association follows approved identity-resolution rules.
4. Similar names or email addresses alone do not prove identity.
5. Tenant IAM must not silently modify People-owned information.

## 8. Tenancy Integration Rules

1. Tenancy owns Tenant and Academy lifecycle.
2. Tenant IAM may validate organizational ownership.
3. Tenant IAM must not become the owner of Academy lifecycle operations.
4. Cross-module changes must use explicit contracts or integration events.
5. Organizational lifecycle changes must be reflected in authorization according to approved lifecycle rules.

## 9. Audit and Security Rules

1. Account and membership changes must be auditable.
2. Role assignment and revocation must be auditable.
3. Credentials and secrets must never be logged.
4. Authorization must fail closed when identity or scope cannot be validated.
5. Administrative privileges must follow least-privilege principles.

## 10. Data Boundary Rules

1. Tenant IAM data belongs to the Control Plane database boundary.
2. Tenant IAM must not store Academy-local credentials.
3. Tenant IAM must not query another Tenant's data without an authorized platform-level operation.
4. Physical deletion must follow approved retention and audit policies.

## 11. Implementation Rule

Do not introduce additional account types, membership states, roles, or permission codes without checking the Tenant IAM SRS and authorization catalog.
