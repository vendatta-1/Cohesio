# Academy IAM Business Rules

## 1. Purpose

This document defines the business rules governing identity and access management within an Academy.

The Academy IAM SRS and accepted authorization ADRs remain authoritative.

## 2. Identity Context Rules

1. Every Academy has its own identity context.
2. Academy identities must not be implicitly shared with other Academies.
3. Platform identities and Tenant identities are not automatically Academy identities.
4. Authentication must occur within the correct identity context.
5. An authenticated account is not automatically authorized to access every Academy resource.

## 3. Account Rules

1. An Academy Account belongs to its Academy identity boundary.
2. Account identifiers must be unique according to the approved identity namespace.
3. Credentials must be protected by approved authentication mechanisms.
4. Disabled or otherwise inactive accounts must not authenticate successfully.
5. Account lifecycle operations must preserve required audit information.

## 4. Membership Rules

1. Access to Academy capabilities requires a valid Academy Membership where membership is required.
2. Membership belongs to one Academy.
3. Membership status must be considered during authorization.
4. A suspended, revoked, or inactive membership must not grant normal access.
5. Account existence does not imply Academy membership.
6. Membership must not be inferred from a Person profile.

## 5. Role and Permission Rules

1. Roles group permissions.
2. Permissions represent defined capabilities.
3. A role grants permissions only through a valid assignment.
4. A role assignment must reference a valid membership and role.
5. Authorization must evaluate the requested action and resource scope.
6. Unknown permissions must not be treated as granted.
7. Revoked assignments must no longer grant access.

## 6. Scope Rules

1. Academy-wide assignments apply only within their Academy.
2. Branch-scoped assignments apply only within their assigned Branch.
3. A Branch must belong to the Academy owning the assignment.
4. A user must not gain access to another Branch merely because they have access to one Branch.
5. Scope resolution must be explicit and validated.

## 7. People Integration Rules

1. Academy IAM owns accounts and memberships.
2. People owns person profiles.
3. Account-to-Person association must follow approved identity-resolution rules.
4. Email or display-name similarity alone must not be considered proof of identity.
5. Academy IAM must not silently take ownership of People data.

## 8. Audit and Security Rules

1. Security-sensitive account and membership changes must be auditable.
2. Role assignment and revocation must be auditable.
3. Authentication secrets must never appear in application logs.
4. Authorization failures must not reveal sensitive information.
5. Administrative access must be limited to authorized scopes.
6. Authorization checks must fail closed when required identity or scope information is missing.

## 9. Data Boundary Rules

1. Academy IAM data is stored within the owning Academy database.
2. Cross-Academy identity queries are prohibited.
3. Cross-module communication must use explicit contracts.
4. Physical deletion must follow approved retention and audit policies.

## 10. Implementation Rule

Do not add new roles, permissions, account types, or membership states without checking the Academy IAM SRS and authorization catalog first.
