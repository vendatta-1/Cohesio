# Academy IAM — API Contract

**Document ID:** COH-API-ACADEMY-IAM
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the initial HTTP API contract for Academy IAM.

It covers:

- Authentication.
- Student self-registration.
- Account activation.
- Password recovery.
- MFA.
- Account and membership administration.
- Invitations.
- Roles and permissions.
- Role assignments.
- Authorization delegation.
- Sessions.
- Security policies.
- Security audit access.

The API is exposed through the Academy IAM Presentation module.

All endpoints operate against one trusted Academy context.

## 2. API Design Principles

1. Academy IAM owns its API contracts.
2. API endpoints MUST NOT expose Identity framework entities directly.
3. All protected operations MUST require trusted Academy context.
4. Authentication and authorization are separate concerns.
5. Account existence does not imply active membership.
6. Role assignments MUST include explicit scope.
7. Administrative operations MUST enforce delegation.
8. Business modules retain resource-specific authorization.
9. Sensitive responses MUST minimize personal and security information.
10. State-changing operations MUST be auditable.
11. APIs MUST use consistent error contracts.
12. Repeated commands MUST be safe where idempotency is required.

## 3. Base Path and Versioning

Initial base path:

`/api/v1/academy/iam`

The host resolves the Academy context before invoking Academy IAM endpoints.

The API version is independent of internal domain model versions.

Breaking API changes require a new version or an explicitly governed compatibility strategy.

## 4. Academy Context Resolution

Academy context is resolved through trusted host infrastructure.

The client MAY access an Academy through its configured primary domain or verified domain alias.

The host MUST:

- Resolve the domain through trusted Tenancy metadata.
- Validate the Academy lifecycle state.
- Resolve the correct Academy database.
- Establish the Academy execution context.
- Reject unknown or untrusted domains.

The API MUST NOT accept an arbitrary client-supplied Academy ID as proof of database selection or authorization.

A Branch ID or resource ID in a request is a target reference only and MUST be validated against the current Academy.

## 5. Authentication and Authorization

### 5.1 Public Endpoints

The following endpoints may be accessible without an authenticated Academy session, subject to rate limits and Academy policy:

- Login.
- Student registration.
- Email verification.
- Password recovery initiation.
- Password reset.
- Invitation acceptance.
- MFA challenge completion where an authentication challenge is already established.

Public endpoints MUST NOT reveal unnecessary account existence information.

### 5.2 Protected Endpoints

Protected endpoints require:

- Valid Academy authentication.
- Active account state.
- Active Academy membership.
- Applicable permission.
- Compatible role-assignment scope.
- Resource-specific authorization where required.

### 5.3 Administrative Endpoints

Administrative endpoints require additional delegation checks for privileged operations.

A valid AcademyAdmin role alone MUST NOT bypass delegation.

### 5.4 Authentication Token

The implementation MAY use secure cookies or bearer tokens according to the supported client architecture.

Tokens MUST include the claims necessary for secure identity and context validation.

The server MUST NOT treat token role claims as the sole authoritative source of current authorization.

## 6. Standard Request and Response Conventions

### 6.1 Content Type

JSON is the default request and response format.

### 6.2 Identifiers

Identifiers use UUID values in API representations.

### 6.3 Timestamps

Timestamps MUST use ISO 8601 UTC representations.

### 6.4 Pagination

Collection endpoints SHOULD use:

- `page`
- `pageSize`
- `sort`
- `direction`

The API MUST enforce a maximum page size.

### 6.5 Concurrency

State-changing administrative requests SHOULD support optimistic concurrency using entity version or ETag where appropriate.

### 6.6 Idempotency

Operations that may be retried after network failure SHOULD support an idempotency key.

The key MUST be scoped to the authenticated actor, Academy, and operation.

## 7. Standard Error Contract

The API SHOULD use a consistent error representation:

```json
{
  "type": "https://cohesio.example/problems/authorization-denied",
  "title": "Authorization denied",
  "status": 403,
  "detail": "The requested operation is not permitted.",
  "code": "ACADEMY_IAM_FORBIDDEN",
  "traceId": "correlation-id"
}
```

The example domain is illustrative and MUST be replaced by the actual public problem-details domain.

Errors MUST NOT disclose:

- Password validity details beyond the required authentication response.
- Whether an account exists in public registration or recovery flows.
- Credentials or tokens.
- Internal database identifiers or connection details.
- Sensitive authorization policy internals.

Expected status codes:

| Status | Meaning |
|---|---|
| 200 | Successful request |
| 201 | Resource created |
| 202 | Accepted for asynchronous processing |
| 204 | Successful request without response body |
| 400 | Invalid request |
| 401 | Authentication required or invalid |
| 403 | Authenticated but not authorized |
| 404 | Resource not found or not visible |
| 409 | State or concurrency conflict |
| 422 | Valid request structure but invalid business state |
| 429 | Rate limit exceeded |
| 500 | Unexpected server failure |
| 503 | Required service temporarily unavailable |

## 8. Authentication Endpoints

### 8.1 Login

`POST /api/v1/academy/iam/auth/login`

Request:

```json
{
  "identifier": "user@example.com",
  "password": "user-password",
  "rememberMe": false
}
```

Success:

```json
{
  "accountId": "00000000-0000-0000-0000-000000000001",
  "membershipStatus": "Active",
  "authenticationStatus": "Authenticated",
  "requiresMfa": false
}
```

The actual token or cookie delivery mechanism is determined by the configured authentication strategy.

Rules:

- Rate limiting is mandatory.
- Lockout policy is enforced.
- Suspended or deactivated accounts are denied.
- Inactive membership prevents ordinary Academy access.
- Cross-Academy credentials are never accepted as a substitute.
- Authentication failures MUST use safe generic responses.

### 8.2 Logout

`POST /api/v1/academy/iam/auth/logout`

Revokes the current session or refresh-token family according to the authentication strategy.

### 8.3 Current Account

`GET /api/v1/academy/iam/auth/me`

Returns the authenticated account's permitted identity and membership summary.

It MUST NOT return credentials, hashes, or secret security data.

### 8.4 Refresh Session

`POST /api/v1/academy/iam/auth/refresh`

Refreshes an eligible session.

Refresh tokens MUST follow the defined rotation and replay-protection policy.

### 8.5 MFA Challenge

`POST /api/v1/academy/iam/auth/mfa/challenge`

Starts or continues an MFA challenge.

### 8.6 MFA Verification

`POST /api/v1/academy/iam/auth/mfa/verify`

Verifies the challenge response and completes authentication when successful.

### 8.7 MFA Enrollment

`POST /api/v1/academy/iam/auth/mfa/enrollment`

Starts MFA enrollment for the authenticated account.

### 8.8 MFA Enrollment Confirmation

`POST /api/v1/academy/iam/auth/mfa/enrollment/confirm`

Confirms MFA enrollment.

### 8.9 MFA Recovery

`POST /api/v1/academy/iam/auth/mfa/recovery`

Uses an eligible recovery mechanism under the Academy security policy.

Recovery codes MUST be single-use and MUST NOT be returned again after creation.

## 9. Student Registration Endpoints

### 9.1 Registration

`POST /api/v1/academy/iam/registration/students`

Request:

```json
{
  "email": "student@example.com",
  "password": "user-password",
  "displayName": "Student Name"
}
```

The endpoint:

- Checks whether public student registration is enabled.
- Applies Academy registration policy.
- Creates the Academy-local account.
- Applies server-side Student role policy.
- Initiates required email verification.
- Coordinates Person creation and association through People.

The client MUST NOT select an arbitrary role.

The response MUST NOT disclose whether an email address already belongs to an Academy account.

### 9.2 Registration Status

`GET /api/v1/academy/iam/registration/status`

Returns the public registration availability and supported registration requirements.

It MUST NOT expose internal account data.

### 9.3 Email Verification

`POST /api/v1/academy/iam/auth/email/verify`

Request:

```json
{
  "token": "verification-token"
}
```

The token is validated against the current Academy and its verification lifecycle.

### 9.4 Resend Verification

`POST /api/v1/academy/iam/auth/email/resend-verification`

A resend request MUST be rate-limited and MUST NOT reveal account existence.

## 10. Password Recovery Endpoints

### 10.1 Request Recovery

`POST /api/v1/academy/iam/auth/password/recovery`

Request:

```json
{
  "email": "user@example.com"
}
```

The response MUST be generic regardless of account existence.

### 10.2 Reset Password

`POST /api/v1/academy/iam/auth/password/reset`

Request:

```json
{
  "token": "recovery-token",
  "newPassword": "new-password"
}
```

The token MUST be single-use and expire.

### 10.3 Change Password

`POST /api/v1/academy/iam/auth/password/change`

Requires an authenticated account and verification of the current credential or an approved step-up process.

The operation MUST apply the configured session invalidation policy.

## 11. Invitation Endpoints

### 11.1 Create Invitation

`POST /api/v1/academy/iam/invitations`

Permission:

`iam.invitations.create`

Request:

```json
{
  "email": "instructor@example.com",
  "invitationType": "Instructor",
  "requestedRoleId": "00000000-0000-0000-0000-000000000010",
  "scope": {
    "type": "Branch",
    "branchId": "00000000-0000-0000-0000-000000000020"
  },
  "expiresAt": "2027-01-01T00:00:00Z"
}
```

The server MUST validate:

- Inviter permission.
- Delegation.
- Role eligibility.
- Scope compatibility.
- Branch ownership.
- Invitation policy.
- Existing-account handling.

### 11.2 List Invitations

`GET /api/v1/academy/iam/invitations`

Permission:

`iam.invitations.read`

Supports filtering by status, invitation type, and creation period.

### 11.3 Invitation Details

`GET /api/v1/academy/iam/invitations/{invitationId}`

Returns only permitted invitation metadata.

It MUST NOT return the raw invitation token.

### 11.4 Resend Invitation

`POST /api/v1/academy/iam/invitations/{invitationId}/resend`

Permission:

`iam.invitations.resend`

Resending MUST preserve invitation identity and apply current validity rules.

### 11.5 Revoke Invitation

`POST /api/v1/academy/iam/invitations/{invitationId}/revoke`

Permission:

`iam.invitations.revoke`

### 11.6 Accept Invitation

`POST /api/v1/academy/iam/invitations/accept`

Request:

```json
{
  "token": "invitation-token",
  "newPassword": "new-password"
}
```

This request shape applies only when the invitee must establish new credentials.

For an existing authenticated account, acceptance MUST use the authenticated session and MUST NOT overwrite existing credentials.

The implementation MUST distinguish new-account activation from existing-account verification and acceptance.

The invitation MUST be validated against its Academy, status, expiration, requested role, and current authorization rules.

## 12. Account Administration Endpoints

### 12.1 List Accounts

`GET /api/v1/academy/iam/accounts`

Permission:

`iam.accounts.read`

Supports authorized filtering and pagination.

Returned fields MUST be minimized.

### 12.2 Account Details

`GET /api/v1/academy/iam/accounts/{accountId}`

Permission:

`iam.accounts.read`

### 12.3 Update Administrative Metadata

`PATCH /api/v1/academy/iam/accounts/{accountId}`

Permission:

`iam.accounts.update`

Only permitted administrative fields may be modified.

### 12.4 Suspend Account

`POST /api/v1/academy/iam/accounts/{accountId}/suspend`

Permission:

`iam.accounts.suspend`

Request:

```json
{
  "reasonCode": "POLICY_VIOLATION",
  "reason": "Administrative reason"
}
```

### 12.5 Reactivate Account

`POST /api/v1/academy/iam/accounts/{accountId}/reactivate`

Permission:

`iam.accounts.reactivate`

### 12.6 Deactivate Account

`POST /api/v1/academy/iam/accounts/{accountId}/deactivate`

Permission:

`iam.accounts.deactivate`

The operation MUST preserve historical business records and follow the defined account lifecycle.

## 13. Membership Endpoints

### 13.1 List Memberships

`GET /api/v1/academy/iam/memberships`

Permission:

`iam.memberships.read`

### 13.2 Membership Details

`GET /api/v1/academy/iam/memberships/{membershipId}`

Permission:

`iam.memberships.read`

### 13.3 Suspend Membership

`POST /api/v1/academy/iam/memberships/{membershipId}/suspend`

Permission:

`iam.memberships.suspend`

### 13.4 Reactivate Membership

`POST /api/v1/academy/iam/memberships/{membershipId}/reactivate`

Permission:

`iam.memberships.reactivate`

### 13.5 Revoke Membership

`POST /api/v1/academy/iam/memberships/{membershipId}/revoke`

Permission:

`iam.memberships.revoke`

Revocation MUST NOT delete the Academy account or People-owned Person record.

## 14. Role and Permission Endpoints

### 14.1 List Roles

`GET /api/v1/academy/iam/roles`

Permission:

`iam.roles.read`

### 14.2 Role Details

`GET /api/v1/academy/iam/roles/{roleId}`

Permission:

`iam.roles.read`

### 14.3 Create Custom Role

`POST /api/v1/academy/iam/roles`

Permission:

`iam.roles.create`

Request:

```json
{
  "name": "Course Coordinator",
  "description": "Manages assigned course operations",
  "permissionIds": [
    "catalog.courses.read",
    "catalog.courses.update",
    "offerings.read"
  ]
}
```

Only registered permissions may be assigned.

### 14.4 Update Custom Role

`PATCH /api/v1/academy/iam/roles/{roleId}`

Permission:

`iam.roles.update`

Protected system roles MUST NOT be modified through this endpoint.

### 14.5 Deactivate Custom Role

`POST /api/v1/academy/iam/roles/{roleId}/deactivate`

Permission:

`iam.roles.deactivate`

The operation MUST handle existing assignments explicitly.

### 14.6 List Permissions

`GET /api/v1/academy/iam/permissions`

Permission:

`iam.permissions.read`

Supports filtering by owner module, category, and supported scope.

### 14.7 Role Permission Details

`GET /api/v1/academy/iam/roles/{roleId}/permissions`

Permission:

`iam.roles.permissions.read`

### 14.8 Update Role Permissions

`PUT /api/v1/academy/iam/roles/{roleId}/permissions`

Permission:

`iam.roles.permissions.manage`

This operation is limited to eligible custom roles and registered permissions.

## 15. Role Assignment Endpoints

### 15.1 List Account Assignments

`GET /api/v1/academy/iam/accounts/{accountId}/role-assignments`

Permission:

`iam.roles.assignments.read`

### 15.2 Assign Role

`POST /api/v1/academy/iam/role-assignments`

Permission:

`iam.roles.assign`

Request:

```json
{
  "accountId": "00000000-0000-0000-0000-000000000001",
  "roleId": "00000000-0000-0000-0000-000000000010",
  "scope": {
    "type": "Branch",
    "branchId": "00000000-0000-0000-0000-000000000020"
  },
  "effectiveFrom": "2026-12-13T00:00:00Z",
  "expiresAt": null,
  "reason": "Approved responsibility assignment"
}
```

The server MUST validate account membership, role status, scope ownership, delegation, and protected-role restrictions.

### 15.3 Revoke Assignment

`POST /api/v1/academy/iam/role-assignments/{assignmentId}/revoke`

Permission:

`iam.roles.revoke`

Revocation MUST be terminal for the existing assignment record.

A future reassignment creates a new assignment.

## 16. Delegation Endpoints

### 16.1 List Delegations

`GET /api/v1/academy/iam/delegations`

Permission:

`iam.delegations.read`

### 16.2 Create Delegation

`POST /api/v1/academy/iam/delegations`

Permission:

`iam.delegations.create`

Request:

```json
{
  "delegateAccountId": "00000000-0000-0000-0000-000000000001",
  "grantableRoleIds": [
    "00000000-0000-0000-0000-000000000010"
  ],
  "scope": {
    "type": "Branch",
    "branchId": "00000000-0000-0000-0000-000000000020"
  },
  "expiresAt": "2027-01-01T00:00:00Z"
}
```

The server MUST prevent delegation beyond the caller's authority.

### 16.3 Update Delegation

`PATCH /api/v1/academy/iam/delegations/{delegationId}`

Permission:

`iam.delegations.update`

### 16.4 Suspend Delegation

`POST /api/v1/academy/iam/delegations/{delegationId}/suspend`

Permission:

`iam.delegations.suspend`

### 16.5 Revoke Delegation

`POST /api/v1/academy/iam/delegations/{delegationId}/revoke`

Permission:

`iam.delegations.revoke`

Revoked delegations MUST NOT be silently reactivated.

## 17. Session Endpoints

### 17.1 List Account Sessions

`GET /api/v1/academy/iam/accounts/{accountId}/sessions`

Permission:

`iam.accounts.sessions.read`

Only safe session metadata may be returned.

### 17.2 Revoke Account Sessions

`POST /api/v1/academy/iam/accounts/{accountId}/sessions/revoke`

Permission:

`iam.accounts.sessions.revoke`

### 17.3 Current Session

`GET /api/v1/academy/iam/sessions/current`

Returns safe metadata for the current session.

### 17.4 Revoke Current Session

`POST /api/v1/academy/iam/sessions/current/revoke`

Revokes the current session.

## 18. Security Policy Endpoints

### 18.1 Read Security Policy

`GET /api/v1/academy/iam/security-policy`

Permission:

`iam.security-policy.read`

### 18.2 Update Security Policy

`PATCH /api/v1/academy/iam/security-policy`

Permission:

`iam.security-policy.update`

Updates MUST be validated against platform security minimums.

Sensitive changes SHOULD require step-up authentication and enhanced audit.

## 19. Audit and Security Event Endpoints

### 19.1 List IAM Audit Records

`GET /api/v1/academy/iam/audit`

Permission:

`iam.audit.read`

Supports authorized filtering by:

- Actor.
- Action.
- Target.
- Outcome.
- Date range.
- Correlation ID.

### 19.2 List Security Events

`GET /api/v1/academy/iam/security-events`

Permission:

`iam.security-events.read`

Sensitive event fields MUST be minimized.

Audit access MUST itself be audited.

## 20. Internal Integration Contracts

The following operations are internal module contracts and MUST NOT be exposed as unrestricted public HTTP endpoints.

### 20.1 Tenant Provisioning

Tenant IAM and Tenancy may request initial Academy administrator provisioning through the trusted orchestration layer.

The request MUST include:

- Provisioning request identifier.
- Academy identifier.
- Verified target contact.
- Permitted initial role.
- Trusted caller identity.
- Correlation identifier.

Academy IAM validates the request and creates an Academy-local invitation.

### 20.2 People Integration

Academy IAM coordinates account references and lifecycle events with People.

People owns Person and profile persistence.

### 20.3 Directory Projection

Academy IAM publishes approved account lifecycle events.

The Control Plane consumes them into AcademyUserDirectory.

### 20.4 Notification

Academy IAM requests delivery of invitations, verification, and recovery messages.

Notification does not control IAM state.

### 20.5 Audit

Academy IAM emits security events through the durable integration mechanism.

## 21. API Security Requirements

1. HTTPS is mandatory outside local development.
2. Authentication endpoints MUST be rate-limited.
3. Protected endpoints MUST validate account and membership state.
4. Administrative endpoints MUST enforce permissions and delegation.
5. Client-supplied scope identifiers MUST be validated.
6. Cross-Academy access MUST be denied.
7. Sensitive tokens MUST NOT be returned in ordinary API responses after their initial delivery.
8. Security-sensitive state changes MUST be audited.
9. APIs MUST prevent mass assignment.
10. APIs MUST validate input lengths and formats.
11. APIs MUST apply pagination limits.
12. APIs MUST use concurrency protection for sensitive administrative updates.
13. Unknown permissions MUST be denied.
14. Public errors MUST avoid account enumeration.
15. API logs MUST exclude passwords, tokens, and secrets.

## 22. API Testing Requirements

### Authentication

- Login succeeds only against the resolved Academy.
- Suspended and locked accounts are rejected.
- Refresh-token rotation is enforced.
- Logout revokes the expected session.
- Public recovery does not reveal account existence.
- MFA challenges are validated.

### Registration

- Student registration obeys Academy policy.
- Client-supplied roles are ignored or rejected.
- Public registration cannot create Instructor privileges.
- Duplicate-account responses do not reveal account existence.
- Person association is coordinated without direct People persistence access.

### Invitations

- Unauthorized users cannot create invitations.
- Delegation is enforced.
- Invalid, expired, and revoked tokens are rejected.
- Existing credentials are preserved.
- Resend operations do not create duplicate invitations.
- Existing account acceptance requires authenticated or verified ownership.

### Authorization

- Every protected endpoint checks the required permission.
- Branch and Resource scopes are enforced.
- Cross-Academy identifiers are rejected.
- Revoked assignments stop granting access.
- Role assignment requires delegation.
- Protected ownership cannot be assigned through ordinary APIs.

### Administration

- Suspended membership blocks protected operations.
- Role changes are audited.
- Security policy updates are validated.
- Account deactivation preserves historical records.
- Audit access is restricted and audited.

### API Robustness

- Invalid payloads return consistent errors.
- Oversized page requests are rejected or bounded.
- Idempotency prevents duplicate state changes.
- Concurrent updates do not silently overwrite newer state.
- Sensitive values do not appear in API logs.

## 23. Open API Decisions

The following require implementation-specific decisions:

- Cookie versus bearer-token strategy for each client.
- Exact token and refresh-token response model.
- Whether MFA uses a separate challenge token.
- Pagination response envelope.
- ETag and concurrency implementation.
- Idempotency-key retention.
- Exact API rate limits.
- Public error and problem-details domain.
- Whether selected invitation operations return 201 or 202.
- Exact API versioning policy.
- API deprecation policy.

These decisions MUST preserve the security and ownership boundaries in this contract.

## 24. Final Position

Academy IAM exposes a versioned, module-owned API for local authentication and authorization.

Every request executes inside a trusted Academy context.

Public registration and recovery flows protect account privacy.

Administrative operations enforce explicit permissions, scopes, and delegation.

Business modules retain resource-specific authorization.

No endpoint may bypass Academy isolation or module ownership boundaries.

---

**End of Document**
