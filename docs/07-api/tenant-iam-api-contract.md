# Tenant Administration IAM — API Contract

**Document ID:** COH-API-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio Control Plane

---

## 1. Purpose

This document defines the HTTP API contract for Tenant Administration IAM.

It establishes:

- API boundaries and routing conventions.
- Authentication and tenant-context resolution.
- Membership and scoped authorization operations.
- Role assignment and delegation operations.
- Tenant administrator invitation workflows.
- Academy administrator provisioning requests.
- Tenant security and audit endpoints.
- Request and response conventions.
- Error handling, pagination, idempotency, and concurrency requirements.

This contract describes the public application interface. It does not prescribe internal implementation details beyond required architectural boundaries.

## 2. API Ownership and Boundaries

Tenant Administration IAM owns the following API capabilities:

- Tenant administrative accounts and memberships.
- Tenant-scoped role assignments.
- Authorization delegations.
- Tenant administrator invitations.
- Requests to provision Academy administrators.
- Tenant administrative security settings.
- Tenant IAM audit access.

Tenant Administration IAM does not own:

- Tenant, Academy, or Branch lifecycle.
- Subscription plans, billing records, or payment processing.
- Academy-local accounts, credentials, roles, or permissions.
- People and academic profiles.
- Academy-local authorization policies.

These capabilities are accessed through their owning modules' integration contracts.

### 2.1 API Composition

The initial deployment uses the Cohesio API Host.

Tenant IAM owns its Presentation endpoints and contracts. The API Host composes these endpoints into the application.

Suggested route prefix:

`/api/v1/tenant-iam`

The route prefix identifies the API context. It does not establish the caller's authorization context.

## 3. Authentication and Request Context

### 3.1 Authentication Scheme

Tenant IAM uses its dedicated ASP.NET Core Identity configuration and authentication scheme.

The Tenant IAM authentication context must remain separate from:

- Platform IAM authentication.
- Academy IAM authentication.

A token or session issued for another identity context must not be accepted as Tenant IAM authentication.

### 3.2 Authenticated Principal

The authenticated principal identifies a Tenant IAM account.

The server resolves the associated TenantAccount and its memberships from authoritative server-side data.

The following values must never be trusted merely because they were supplied by the caller:

- Tenant ID.
- Tenant Membership ID.
- Academy ID.
- Role ID.
- Permission ID.
- Scope identifiers.
- Account status.
- Membership status.

### 3.3 Active Tenant Context

Tenant administrative requests operate within an explicitly resolved Tenant context.

For requests that require a Tenant context:

1. Authenticate the Tenant IAM account.
2. Resolve the requested Tenant context.
3. Verify an active TenantMembership exists.
4. Verify account and membership lifecycle restrictions.
5. Resolve the requested operation's permissions.
6. Validate the target scope against authoritative Tenancy data.
7. Execute the operation.
8. Record required audit information.

The requested Tenant identifier is a context selector, not proof of membership or authorization.

### 3.4 Tenant Context Header

The initial API may use:

`X-Tenant-Id`

The header is optional for endpoints that do not operate within a Tenant context.

When required, the server must validate it against the authenticated account's active memberships.

The header must never override server-side membership or authorization decisions.

### 3.5 Academy Scope

When an operation targets an Academy:

- The Academy must exist in authoritative Tenancy data.
- The Academy must belong to the resolved Tenant.
- The Academy lifecycle must permit the requested operation.
- The caller must have the required permission at the applicable scope.

A caller-supplied Academy ID alone never establishes ownership or access.

## 4. API Conventions

### 4.1 Resource Naming

- Use plural resource names.
- Use lowercase kebab-case route segments.
- Use stable identifiers in resource paths.
- Use HTTP methods according to their intended semantics.
- Use UTC timestamps in ISO 8601 format.

### 4.2 Identifiers

Identifiers are opaque values.

Clients must not derive business meaning from identifier formats.

The API must not expose internal database implementation details.

### 4.3 Request Correlation

Every request should carry or receive:

- `X-Correlation-Id`
- `X-Request-Id`

The server generates an identifier when one is not supplied.

Correlation identifiers must be included in structured logs and relevant audit records.

### 4.4 Versioning

The initial version uses URL-based versioning:

`/api/v1/tenant-iam`

Breaking contract changes require a new API version.

Additive response fields may be introduced without changing the major API version, subject to client compatibility requirements.

## 5. Common Response Contracts

### 5.1 Success Response

Successful resource retrieval and creation use resource-specific response DTOs.

Example:

```json
{
  "id": "opaque-id",
  "status": "Active",
  "createdAt": "2026-12-13T10:00:00Z"
}
```

The example is illustrative. Actual fields depend on the resource contract.

### 5.2 No Content

Operations that complete successfully without returning a resource may return:

`204 No Content`

### 5.3 Validation Error

Validation failures use `application/problem+json`.

Example:

```json
{
  "type": "https://cohesio.example/problems/validation",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "code": "VALIDATION_FAILED",
  "traceId": "correlation-id",
  "errors": {
    "email": [
      "A valid email address is required."
    ]
  }
}
```

### 5.4 Error Codes

The API uses stable machine-readable error codes.

| HTTP Status | Code | Meaning |
|---|---|---|
| 400 | VALIDATION_FAILED | Invalid request |
| 401 | UNAUTHENTICATED | Missing or invalid authentication |
| 403 | FORBIDDEN | Authenticated caller lacks required authority |
| 404 | RESOURCE_NOT_FOUND | Resource does not exist or must not be disclosed |
| 409 | RESOURCE_CONFLICT | State or uniqueness conflict |
| 409 | CONCURRENCY_CONFLICT | Concurrent modification detected |
| 410 | RESOURCE_EXPIRED | Resource has expired |
| 422 | OPERATION_NOT_ALLOWED | Operation violates a business lifecycle rule |
| 429 | RATE_LIMITED | Request rate limit exceeded |
| 500 | INTERNAL_ERROR | Unexpected server failure |
| 503 | DEPENDENCY_UNAVAILABLE | Required dependency unavailable |

The API must not disclose whether an email address belongs to an existing account through public or unauthenticated workflows.

### 5.5 Error Disclosure

Error responses must not include:

- Passwords or credential material.
- Raw invitation or recovery tokens.
- Internal stack traces.
- Database connection information.
- Internal secrets.
- Sensitive Identity implementation details.

## 6. Account and Membership APIs

### 6.1 Get Current Tenant Account

`GET /api/v1/tenant-iam/me`

Returns the authenticated Tenant IAM account's public administrative identity.

Example response:

```json
{
  "accountId": "account-id",
  "displayName": "Tenant Administrator",
  "email": "admin@example.com",
  "status": "Active"
}
```

The response must not expose Identity security fields or credential data.

### 6.2 List My Tenant Memberships

`GET /api/v1/tenant-iam/me/memberships`

Returns the authenticated account's Tenant memberships.

Example response:

```json
{
  "items": [
    {
      "membershipId": "membership-id",
      "tenantId": "tenant-id",
      "tenantName": "Example Organization",
      "status": "Active"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1
}
```

Only memberships belonging to the authenticated account may be returned.

This endpoint does not grant access to any Tenant.

### 6.3 Get Tenant Memberships

`GET /api/v1/tenant-iam/memberships`

Permission:

`tenant.memberships.read`

Returns memberships within the resolved Tenant context.

Supported query parameters:

- `status`
- `search`
- `page`
- `pageSize`
- `sortBy`
- `sortDirection`

The server enforces the caller's authorized Tenant scope.

### 6.4 Get Membership Details

`GET /api/v1/tenant-iam/memberships/{membershipId}`

Permission:

`tenant.memberships.read`

Returns a membership only when it belongs to the resolved Tenant.

### 6.5 Invite Tenant Administrator

`POST /api/v1/tenant-iam/invitations`

Permission:

`tenant.memberships.invite`

Request:

```json
{
  "email": "new.admin@example.com",
  "displayName": "New Administrator",
  "initialRoleAssignments": [
    {
      "roleId": "tenant-administrator-role",
      "scope": {
        "type": "Tenant"
      }
    }
  ],
  "message": "Welcome to the organization."
}
```

The server must:

- Validate the requested role and scope.
- Validate the caller's delegation authority.
- Prevent assignment of permissions beyond the caller's authority.
- Generate a cryptographically secure invitation token.
- Store only a protected token representation or hash.
- Send the invitation through the notification integration.
- Record the operation in the audit log.

The response must not disclose whether the email already belongs to an account.

Example response:

```json
{
  "invitationId": "invitation-id",
  "status": "Sent",
  "expiresAt": "2026-12-20T10:00:00Z"
}
```

### 6.6 List Invitations

`GET /api/v1/tenant-iam/invitations`

Permission:

`tenant.memberships.read`

Supported filters:

- `status`
- `email`
- `createdFrom`
- `createdTo`
- `page`
- `pageSize`

Email search is available only to authorized Tenant administrators.

### 6.7 Revoke Invitation

`POST /api/v1/tenant-iam/invitations/{invitationId}/revoke`

Permission:

`tenant.memberships.manage`

Request:

```json
{
  "reason": "Invitation no longer required."
}
```

Revocation must invalidate the invitation token.

An already accepted invitation cannot be revoked through this endpoint.

### 6.8 Accept Invitation

`POST /api/v1/tenant-iam/invitations/accept`

This endpoint is available to an invitation recipient and does not require an existing authenticated Tenant session.

Request:

```json
{
  "token": "single-use-invitation-token",
  "displayName": "New Administrator",
  "password": "user-supplied-password"
}
```

The workflow must:

- Validate token authenticity, expiry, and lifecycle.
- Verify the recipient's email ownership.
- Create a TenantAccount or associate an existing eligible account.
- Create the TenantMembership.
- Apply only authorized initial role assignments.
- Consume the invitation exactly once.
- Audit the acceptance.

The API must not allow the recipient to select another email or Tenant.

If the recipient already has an eligible Tenant IAM account, the workflow must authenticate or verify ownership of that account before association.

The response must not reveal account existence before successful verification.

## 7. Membership Lifecycle APIs

### 7.1 Activate Membership

`POST /api/v1/tenant-iam/memberships/{membershipId}/activate`

Permission:

`tenant.memberships.activate`

Request:

```json
{
  "reason": "Membership approved."
}
```

### 7.2 Suspend Membership

`POST /api/v1/tenant-iam/memberships/{membershipId}/suspend`

Permission:

`tenant.memberships.suspend`

Request:

```json
{
  "reason": "Temporary administrative suspension."
}
```

### 7.3 Revoke Membership

`POST /api/v1/tenant-iam/memberships/{membershipId}/revoke`

Permission:

`tenant.memberships.revoke`

Request:

```json
{
  "reason": "Organization access terminated."
}
```

Membership suspension or revocation must affect only the specified Tenant membership.

It must not automatically suspend the TenantAccount or memberships in other Tenants.

Protected ownership invariants must be enforced before changing membership or role assignments.

## 8. Role APIs

### 8.1 List Built-in Roles

`GET /api/v1/tenant-iam/roles`

Permission:

`tenant.roles.read`

Returns roles available in the resolved Tenant authorization context.

Protected ownership concepts must be distinguished from ordinary assignable roles.

### 8.2 Get Role Details

`GET /api/v1/tenant-iam/roles/{roleId}`

Permission:

`tenant.roles.read`

Returns role metadata and its associated permissions when the caller is authorized to inspect them.

### 8.3 List Role Assignments

`GET /api/v1/tenant-iam/role-assignments`

Permission:

`tenant.roles.read`

Supported filters:

- `membershipId`
- `roleId`
- `scopeType`
- `scopeId`
- `status`
- `page`
- `pageSize`

### 8.4 Assign Role

`POST /api/v1/tenant-iam/role-assignments`

Permission:

`tenant.roles.assign`

Request:

```json
{
  "membershipId": "membership-id",
  "roleId": "tenant-billing-administrator",
  "scope": {
    "type": "Tenant"
  },
  "effectiveFrom": "2026-12-13T10:00:00Z",
  "expiresAt": null,
  "reason": "Billing administration responsibility."
}
```

The server must validate:

- Membership belongs to the resolved Tenant.
- Membership is eligible for the assignment.
- Role is active and assignable.
- Requested scope is valid.
- Delegation permits assigning the requested role.
- Assignment does not violate protected ownership invariants.

A client cannot create an ownership assignment by supplying an owner role identifier.

### 8.5 Revoke Role Assignment

`POST /api/v1/tenant-iam/role-assignments/{assignmentId}/revoke`

Permission:

`tenant.roles.revoke`

Request:

```json
{
  "reason": "Administrative responsibility ended."
}
```

The operation must preserve assignment history.

### 8.6 Role Assignment Details

`GET /api/v1/tenant-iam/role-assignments/{assignmentId}`

Permission:

`tenant.roles.read`

Returns the assignment, effective period, scope, and lifecycle state.

## 9. Delegation APIs

### 9.1 List Delegations

`GET /api/v1/tenant-iam/delegations`

Permission:

`tenant.delegations.read`

Supports filtering by:

- `delegatorMembershipId`
- `delegateMembershipId`
- `status`
- `page`
- `pageSize`

### 9.2 Create Delegation

`POST /api/v1/tenant-iam/delegations`

Permission:

`tenant.delegations.create`

Request:

```json
{
  "delegateMembershipId": "delegate-membership-id",
  "permittedRoleIds": [
    "tenant-billing-administrator"
  ],
  "scope": {
    "type": "Tenant"
  },
  "effectiveFrom": "2026-12-13T10:00:00Z",
  "expiresAt": "2027-01-13T10:00:00Z",
  "reason": "Temporary delegated administration."
}
```

The server must ensure:

- Delegator and delegate belong to the resolved Tenant.
- Delegator has authority to delegate the requested capabilities.
- Delegation scope does not exceed delegator authority.
- Delegation duration complies with policy.
- Delegation does not grant prohibited ownership capabilities.

Delegation does not automatically create role assignments.

### 9.3 Revoke Delegation

`POST /api/v1/tenant-iam/delegations/{delegationId}/revoke`

Permission:

`tenant.delegations.revoke`

Request:

```json
{
  "reason": "Temporary delegation ended."
}
```

Revocation prevents future operations relying on that delegation.

Existing assignments created under a valid delegation are not automatically revoked unless a separate policy explicitly requires it.

## 10. Academy Administration APIs

These APIs request administrative actions through Tenancy and Academy IAM.

They do not directly create Academy accounts, credentials, roles, or permissions.

### 10.1 List Academies

`GET /api/v1/tenant-iam/academies`

Permission:

`tenant.academies.read`

The server obtains Academy information through the authoritative Tenancy integration contract.

Supported filters:

- `status`
- `search`
- `page`
- `pageSize`

Only Academies belonging to the resolved Tenant may be returned.

### 10.2 Get Academy Summary

`GET /api/v1/tenant-iam/academies/{academyId}`

Permission:

`tenant.academies.read`

Returns an authorized administrative summary.

This endpoint does not expose Academy-local identity or credential information.

### 10.3 Request Academy Provisioning

`POST /api/v1/tenant-iam/academies`

Permission:

`tenant.academies.provision`

Request:

```json
{
  "name": "Example Academy",
  "slug": "example-academy",
  "primaryDomain": "academy.example.com",
  "initialAdministrator": {
    "email": "academy.admin@example.com",
    "displayName": "Academy Administrator"
  }
}
```

The API must:

- Validate Tenant authority.
- Validate applicable Subscription/Billing entitlements.
- Submit an idempotent provisioning request to Tenancy.
- Record the operation.
- Return a provisioning request resource.

Example response:

```json
{
  "provisioningRequestId": "provisioning-request-id",
  "status": "Submitted",
  "academyId": null,
  "createdAt": "2026-12-13T10:00:00Z"
}
```

The actual Academy identifier may become available after successful provisioning.

### 10.4 Get Provisioning Request

`GET /api/v1/tenant-iam/academy-provisioning-requests/{requestId}`

Permission:

`tenant.academies.read`

Returns the current provisioning state and safe failure information.

It must not expose infrastructure secrets or internal provisioning credentials.

### 10.5 Invite Academy Administrator

`POST /api/v1/tenant-iam/academies/{academyId}/administrator-invitations`

Permission:

`tenant.academies.administrators.invite`

Request:

```json
{
  "email": "academy.admin@example.com",
  "displayName": "Academy Administrator",
  "requestedRole": "academy_administrator"
}
```

This endpoint requests an administrator invitation from the target Academy IAM through the established integration contract.

Tenant IAM does not:

- Create the Academy Identity account.
- Set the Academy password.
- Store Academy credentials.
- Assign the final Academy role.
- Bypass Academy IAM invitation policy.

Academy IAM validates the requested role and owns the resulting invitation and account lifecycle.

Example response:

```json
{
  "requestId": "academy-admin-request-id",
  "academyId": "academy-id",
  "status": "Submitted"
}
```

### 10.6 List Academy Administrator Requests

`GET /api/v1/tenant-iam/academies/{academyId}/administrator-invitation-requests`

Permission:

`tenant.academies.administrators.read`

Returns requests initiated through Tenant IAM, including safe status information returned by the integration.

## 11. Subscription and Billing Read APIs

Tenant IAM does not own commercial records.

It may expose authorized read operations by consuming Subscription/Billing contracts.

### 11.1 Get Subscription Summary

`GET /api/v1/tenant-iam/subscription`

Permission:

`tenant.billing.read`

Returns a summary of the resolved Tenant's subscription.

Example:

```json
{
  "subscriptionId": "subscription-id",
  "status": "Active",
  "currentPeriodEndsAt": "2027-01-13T00:00:00Z",
  "serviceAvailability": "Available"
}
```

### 11.2 List Invoices

`GET /api/v1/tenant-iam/invoices`

Permission:

`tenant.billing.read`

Supported filters:

- `status`
- `from`
- `to`
- `page`
- `pageSize`

### 11.3 Billing Management

Payment method management, billing changes, invoice operations, and payment processing remain owned by Subscription/Billing.

If exposed through the Cohesio API Host, their routes and contracts must be owned by Subscription/Billing Presentation rather than Tenant IAM.

Tenant IAM authorization is evaluated before invoking those capabilities.

## 12. Tenant Security APIs

### 12.1 Get Security Policy

`GET /api/v1/tenant-iam/security-policy`

Permission:

`tenant.security.read`

Returns the effective Tenant administrative security policy.

### 12.2 Update Security Policy

`PUT /api/v1/tenant-iam/security-policy`

Permission:

`tenant.security.manage`

Request:

```json
{
  "requireMfa": true,
  "sessionLifetimeMinutes": 480,
  "maximumConcurrentSessions": 5
}
```

The server validates requested values against platform-enforced security boundaries.

Tenant policies cannot weaken mandatory Cohesio security controls.

### 12.3 List Sessions

`GET /api/v1/tenant-iam/sessions`

Permission:

`tenant.security.sessions.read`

Returns authorized Tenant administrative session metadata.

Sensitive session credentials and refresh tokens are never returned.

### 12.4 Revoke Session

`POST /api/v1/tenant-iam/sessions/{sessionId}/revoke`

Permission:

`tenant.security.sessions.revoke`

Revokes the selected session and records an audit event.

## 13. Audit APIs

### 13.1 List Audit Records

`GET /api/v1/tenant-iam/audit-records`

Permission:

`tenant.audit.read`

Supported filters:

- `actorMembershipId`
- `action`
- `resourceType`
- `resourceId`
- `from`
- `to`
- `page`
- `pageSize`

Results must be restricted to the resolved Tenant.

Sensitive values, credentials, invitation tokens, and authentication secrets must never be returned.

### 13.2 Get Audit Record

`GET /api/v1/tenant-iam/audit-records/{auditRecordId}`

Permission:

`tenant.audit.read`

Returns the authorized audit record and its safe metadata.

### 13.3 Export Audit Records

`POST /api/v1/tenant-iam/audit-exports`

Permission:

`tenant.audit.export`

Request:

```json
{
  "from": "2026-12-01T00:00:00Z",
  "to": "2026-12-13T23:59:59Z",
  "format": "Csv"
}
```

The export operation must enforce Tenant scope, retention policy, data minimization, and export auditing.

Large exports should be asynchronous.

## 14. Pagination and Filtering

List endpoints use consistent pagination.

Default:

- Page: 1
- Page size: 20
- Maximum page size: 100

Example:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0
}
```

The API must:

- Validate page and page size.
- Apply authorization before returning data.
- Avoid leaking resources outside the resolved Tenant.
- Use deterministic ordering.
- Prefer stable cursor pagination for large or frequently changing datasets where appropriate.

Unsupported filters must return a validation error rather than being silently ignored.

## 15. Idempotency

Idempotency is required for operations that may be retried after network failures or uncertain outcomes.

Applicable operations include:

- Tenant administrator invitation creation.
- Invitation acceptance.
- Academy provisioning requests.
- Academy administrator invitation requests.
- Audit export creation.
- Other externally observable commands with retry ambiguity.

Clients use:

`Idempotency-Key`

The server must:

1. Associate the key with the authenticated caller and relevant Tenant context.
2. Store a request fingerprint.
3. Return the original result for an identical repeated request.
4. Reject reuse with a different request payload.
5. Retain records for a defined operational period.
6. Ensure concurrency-safe processing.

Invitation acceptance also requires token-level single-use enforcement.

## 16. Concurrency and Conditional Updates

State-changing endpoints must protect against concurrent modifications.

Where appropriate, resources expose a version or ETag.

Clients may submit:

`If-Match`

If the resource has changed since it was retrieved, the API returns:

`409 CONCURRENCY_CONFLICT`

A conflict response must not silently overwrite a newer state.

Critical operations, especially membership revocation, role assignment, delegation changes, and protected ownership operations, must enforce invariants transactionally within their owning persistence boundary.

## 17. Security Requirements

### 17.1 Authorization

Every protected endpoint must enforce permission-based authorization on the server.

The API must not rely solely on:

- Client-side visibility.
- JWT role claims.
- Client-provided Tenant or Academy IDs.
- Route-level authentication without resource-level checks.

### 17.2 Cross-Tenant Isolation

Every resource lookup and mutation must be constrained by the resolved Tenant context.

A resource identifier from another Tenant must never enable access.

The API should return a consistent not-found response where resource existence itself must not be disclosed.

### 17.3 Invitation Security

Invitation tokens must be:

- Cryptographically unpredictable.
- Single-use.
- Time-limited.
- Stored in protected form.
- Invalidated after acceptance or revocation.
- Excluded from logs and telemetry.

### 17.4 Rate Limiting

Apply rate limits to:

- Authentication-related endpoints.
- Invitation creation and acceptance.
- Recovery-related operations.
- Sensitive security operations.
- Expensive audit queries and exports.

### 17.5 Audit

Privileged operations must produce durable audit records.

Audit information should include:

- Actor account and membership.
- Tenant context.
- Action.
- Target resource.
- Result.
- Timestamp.
- Correlation identifier.
- Reason where applicable.

Audit records must not contain secrets or raw tokens.

## 18. API Permission Matrix

| API capability | Required permission |
|---|---|
| Read memberships | `tenant.memberships.read` |
| Invite administrators | `tenant.memberships.invite` |
| Activate membership | `tenant.memberships.activate` |
| Suspend membership | `tenant.memberships.suspend` |
| Revoke membership | `tenant.memberships.revoke` |
| Read roles | `tenant.roles.read` |
| Assign roles | `tenant.roles.assign` |
| Revoke assignments | `tenant.roles.revoke` |
| Read delegations | `tenant.delegations.read` |
| Create delegation | `tenant.delegations.create` |
| Revoke delegation | `tenant.delegations.revoke` |
| Read Academies | `tenant.academies.read` |
| Request Academy provisioning | `tenant.academies.provision` |
| Request Academy administrator invitation | `tenant.academies.administrators.invite` |
| Read subscription | `tenant.billing.read` |
| Read security policy | `tenant.security.read` |
| Manage security policy | `tenant.security.manage` |
| Read sessions | `tenant.security.sessions.read` |
| Revoke sessions | `tenant.security.sessions.revoke` |
| Read audit | `tenant.audit.read` |
| Export audit | `tenant.audit.export` |

The permission catalog remains authoritative for permission definitions and role composition.

## 19. API Ownership Matrix

| Capability | Owning module |
|---|---|
| Tenant IAM accounts | Tenant Administration IAM |
| Tenant memberships | Tenant Administration IAM |
| Tenant role assignments | Tenant Administration IAM |
| Tenant delegations | Tenant Administration IAM |
| Tenant invitations | Tenant Administration IAM |
| Academy registration and lifecycle | Tenancy |
| Academy database provisioning | Tenancy / infrastructure integration |
| Academy local accounts | Academy IAM |
| Academy administrator invitation | Academy IAM |
| Subscription and invoices | Subscription/Billing |
| Tenant administrative audit access | Tenant Administration IAM |
| Platform operator identity | Platform IAM |

API Host composition does not transfer domain or endpoint ownership between modules.

## 20. Open Decisions

The following decisions remain open and must not be silently assumed by implementation:

1. Whether one Tenant IAM account may hold memberships in multiple Tenants.
2. Final Tenant Owner representation and ownership transfer workflow.
3. Whether Tenant IAM supports custom roles in the initial release.
4. Whether sensitive administrative actions require dual approval.
5. Whether Tenant-level permissions imply any default Academy-level authority.
6. Whether Branch scope should be introduced in a later version.
7. Whether Tenant security policy requires mandatory step-up authentication.
8. Audit retention and export limits.
9. Invitation expiration and resend policies.
10. Idempotency record retention.
11. Exact session management and revocation semantics.
12. Whether all billing operations are exposed through separate Subscription/Billing endpoints.

## 21. Acceptance Criteria

The API contract is acceptable when:

- Tenant IAM endpoints are separated from Platform IAM and Academy IAM.
- Tenant context is resolved and validated server-side.
- Membership and authorization checks cannot be bypassed using client-supplied identifiers.
- Role assignment enforces delegation and protected ownership invariants.
- Invitation flows do not expose account existence.
- Academy provisioning and administrator invitations use explicit integration contracts.
- Tenant IAM never creates Academy credentials or directly accesses Academy databases.
- Billing and Tenancy remain owners of their respective operations.
- State-changing operations have defined concurrency and idempotency behavior.
- API errors follow a stable contract.
- Audit and security requirements are defined.
- No endpoint exposes credentials, raw tokens, or internal secrets.

---

**End of Document**
