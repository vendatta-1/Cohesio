# Platform IAM — API Contract

**Document ID:** COH-API-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the initial HTTP API contract for the Platform IAM module.

It describes:

- API boundaries and conventions.
- Authentication endpoints.
- Operator management.
- Role and permission catalog management.
- Role assignments.
- Authorization delegation.
- Customer-data access requests and grants.
- Emergency access.
- Security sessions and events.
- Audit-related operations.
- Error handling.
- Authorization requirements.
- Integration boundaries.

The API is designed for the Cohesio Control Plane.

It does not define Tenant Administration IAM or Academy IAM endpoints.

## 2. API Ownership and Architecture

Platform IAM owns its own Presentation project.

The initial module structure is:

```text
PlatformIAM/
├── PlatformIAM.Domain/
├── PlatformIAM.Application/
├── PlatformIAM.Infrastructure/
└── PlatformIAM.Presentation/
```

Responsibilities:

| Project | Responsibility |
|---|---|
| Domain | Platform IAM entities, invariants, domain policies |
| Application | Use cases, commands, queries, authorization orchestration |
| Infrastructure | ASP.NET Core Identity persistence, repositories, integrations |
| Presentation | HTTP endpoints, request/response contracts, endpoint metadata |

The API Host composes Platform IAM endpoints with other module endpoints.

The API Host must not implement Platform IAM business rules.

Platform IAM Presentation may depend on its own Application project but must not depend on another module's Infrastructure or Domain implementation.

## 3. API Conventions

### 3.1 Base Path

Initial API prefix:

`/api/platform/v1`

The prefix identifies the Platform context.

It does not replace authorization or establish operator identity.

### 3.2 HTTP Conventions

| Method | Purpose |
|---|---|
| GET | Retrieve a resource or collection |
| POST | Create a resource or execute an explicit action |
| PUT | Replace a resource representation where appropriate |
| PATCH | Modify selected resource properties |
| DELETE | Use only where deletion semantics are explicitly defined |

Lifecycle operations should use explicit action endpoints where they represent business transitions.

Examples:

- `POST /operators/{operatorId}/suspend`
- `POST /role-assignments/{assignmentId}/revoke`
- `POST /customer-data-access-requests/{requestId}/approve`

These actions are not ordinary CRUD updates. They invoke domain transitions.

### 3.3 Identifiers

Public API resources use opaque identifiers.

The API must not expose internal database primary-key assumptions.

Identifiers supplied by clients must always be resolved and validated server-side.

### 3.4 Pagination

Collection endpoints use cursor-based pagination where practical.

Initial query parameters:

| Parameter | Description |
|---|---|
| `cursor` | Continuation cursor |
| `pageSize` | Requested page size |
| `sort` | Supported sort field |
| `direction` | `asc` or `desc` |
| `search` | Optional supported search term |

The server enforces a maximum page size.

### 3.5 Filtering

Only documented filter fields are supported.

Clients must not be allowed to construct arbitrary database filters or query expressions.

### 3.6 Dates and Times

All timestamps use ISO 8601 UTC representations.

Example:

`2026-12-11T10:30:00Z`

Effective periods are evaluated using server-side time.

### 3.7 Concurrency

Resources that support concurrent modification should expose an ETag or version identifier.

Updates must reject stale versions rather than silently overwriting concurrent changes.

### 3.8 Idempotency

Operations that may be retried and can create externally visible effects should support idempotency keys.

Examples include:

- Operator invitation.
- Role assignment creation.
- Customer-data access request.
- Emergency access request.
- Provisioning-related authorization requests.

Repeated requests with the same idempotency key and equivalent payload must not create duplicate business operations.

## 4. Authentication API

Authentication endpoints are part of Platform IAM, but some are intentionally accessible before authentication.

### 4.1 Sign In

`POST /api/platform/v1/auth/sign-in`

Purpose:

Authenticate a Platform Operator using primary credentials.

Request:

```json
{
  "email": "operator@example.com",
  "password": "example-password"
}
```

Response:

```json
{
  "status": "mfa_required",
  "challengeId": "challenge-id",
  "availableMethods": [
    "totp"
  ]
}
```

If the operator is not required to complete a separate MFA challenge because an approved authentication flow already satisfied it, the server may establish the authenticated session directly.

Authentication failures must not disclose whether an email address belongs to an existing operator.

### 4.2 Complete MFA Challenge

`POST /api/platform/v1/auth/mfa/verify`

Request:

```json
{
  "challengeId": "challenge-id",
  "code": "123456"
}
```

Response:

```json
{
  "authenticated": true,
  "operator": {
    "id": "operator-id",
    "displayName": "Platform Operator"
  },
  "authentication": {
    "assurance": "AAL2",
    "authenticatedAt": "2026-12-11T10:30:00Z"
  }
}
```

The actual browser session is established using the configured secure session mechanism.

### 4.3 Sign Out

`POST /api/platform/v1/auth/sign-out`

Purpose:

Revoke the current session.

Authentication:

Required.

Response:

`204 No Content`

### 4.4 Current Operator

`GET /api/platform/v1/auth/me`

Purpose:

Retrieve the authenticated operator's basic identity and current Platform authorization context.

Response:

```json
{
  "id": "operator-id",
  "displayName": "Platform Operator",
  "email": "operator@example.com",
  "status": "active",
  "authentication": {
    "assurance": "AAL2",
    "authenticatedAt": "2026-12-11T10:30:00Z"
  },
  "permissions": [
    "platform.operators.view",
    "platform.tenants.view"
  ]
}
```

The returned permissions are informational UI data.

They are not authoritative authorization evidence. Every protected operation must be authorized server-side.

### 4.5 Password Recovery

`POST /api/platform/v1/auth/password/forgot`

`POST /api/platform/v1/auth/password/reset`

The forgot-password endpoint must return a generic response regardless of whether the supplied account exists.

Password reset tokens must be short-lived and single-use.

### 4.6 MFA Management

`POST /api/platform/v1/auth/mfa/enrollment`

`POST /api/platform/v1/auth/mfa/enrollment/confirm`

`POST /api/platform/v1/auth/mfa/recovery`

`POST /api/platform/v1/auth/mfa/disable`

Disabling or resetting MFA requires an independently verified recovery or administrative process.

MFA recovery codes must be displayed only at generation time and must not be retrievable later.

## 5. Platform Operator API

### 5.1 List Operators

`GET /api/platform/v1/operators`

Permission:

`platform.operators.view`

Supported filters:

- `status`
- `search`
- `createdFrom`
- `createdUntil`

### 5.2 Get Operator

`GET /api/platform/v1/operators/{operatorId}`

Permission:

`platform.operators.view`

The response must exclude credentials, password hashes, MFA secrets, recovery codes, and authentication tokens.

### 5.3 Create Operator

`POST /api/platform/v1/operators`

Permission:

`platform.operators.create`

Request:

```json
{
  "email": "operator@example.com",
  "displayName": "Platform Operator",
  "invitationMessage": "You have been invited to Cohesio Platform."
}
```

The initial workflow creates an invitation or pending activation record.

It must not automatically create privileged role assignments.

### 5.4 Activate Operator

`POST /api/platform/v1/operators/{operatorId}/activate`

Permission:

`platform.operators.activate`

Activation must validate the invitation and required authentication setup.

### 5.5 Suspend Operator

`POST /api/platform/v1/operators/{operatorId}/suspend`

Permission:

`platform.operators.suspend`

Request:

```json
{
  "reason": "Security investigation"
}
```

Suspension must prevent new authenticated operations and invalidate active sessions according to the security policy.

### 5.6 Reactivate Operator

`POST /api/platform/v1/operators/{operatorId}/reactivate`

Permission:

`platform.operators.reactivate`

Reactivation must not silently restore revoked role assignments or delegations.

### 5.7 Deactivate Operator

`POST /api/platform/v1/operators/{operatorId}/deactivate`

Permission:

`platform.operators.deactivate`

Deactivation must invalidate active sessions and prevent future authentication.

Historical audit records and assignment history must remain preserved.

## 6. Platform Role API

### 6.1 List Roles

`GET /api/platform/v1/roles`

Permission:

`platform.roles.view`

### 6.2 Get Role

`GET /api/platform/v1/roles/{roleId}`

Permission:

`platform.roles.view`

The response includes:

- Role identifier.
- Role code.
- Display name.
- Description.
- Lifecycle status.
- Assigned permissions.
- System-defined indicator.
- Version.

### 6.3 Create Role

`POST /api/platform/v1/roles`

Permission:

`platform.roles.create`

Request:

```json
{
  "code": "platform.custom.support",
  "name": "Custom Support Role",
  "description": "Restricted support capabilities."
}
```

Custom role creation is subject to the platform role governance policy.

### 6.4 Update Role

`PATCH /api/platform/v1/roles/{roleId}`

Permission:

`platform.roles.update`

Updates must preserve stable role identity and validate role lifecycle constraints.

### 6.5 Modify Role Permissions

`PUT /api/platform/v1/roles/{roleId}/permissions`

Permission:

`platform.roles.permissions.manage`

Request:

```json
{
  "permissionCodes": [
    "platform.tenants.view",
    "platform.academies.view"
  ]
}
```

The server must validate every permission code and enforce role governance restrictions.

High-risk role composition changes require the configured approval and step-up authentication controls.

### 6.6 Deactivate Role

`POST /api/platform/v1/roles/{roleId}/deactivate`

Permission:

`platform.roles.deactivate`

Deactivation must not delete assignment history.

The system must evaluate the effect on existing active assignments before completing the transition.

## 7. Permission Catalog API

### 7.1 List Permissions

`GET /api/platform/v1/permissions`

Permission:

`platform.roles.view`

Optional filters:

- `resource`
- `riskLevel`
- `scopeType`

### 7.2 Get Permission

`GET /api/platform/v1/permissions/{permissionCode}`

Permission:

`platform.roles.view`

Permission definitions are platform-owned catalog records.

The API does not expose an endpoint to arbitrarily create permission codes at runtime in the initial release.

Permission catalog changes require controlled application and governance changes.

## 8. Role Assignment API

### 8.1 List Assignments

`GET /api/platform/v1/role-assignments`

Permission:

`platform.roles.view`

Supported filters:

- `operatorId`
- `roleId`
- `scopeType`
- `scopeId`
- `status`

### 8.2 Get Assignment

`GET /api/platform/v1/role-assignments/{assignmentId}`

Permission:

`platform.roles.view`

### 8.3 Create Assignment

`POST /api/platform/v1/role-assignments`

Permission:

`platform.roles.assign`

Request:

```json
{
  "operatorId": "operator-id",
  "roleId": "role-id",
  "scope": {
    "type": "Tenant",
    "id": "tenant-id"
  },
  "effectiveFrom": "2026-12-11T10:30:00Z",
  "effectiveUntil": null,
  "reason": "Assigned to support Tenant administration."
}
```

The server must:

1. Resolve the operator.
2. Resolve the role.
3. Validate role lifecycle.
4. Validate scope compatibility.
5. Validate the assigner's delegation authority.
6. Evaluate approval requirements.
7. Enforce separation of duties.
8. Record the assignment and audit event.

### 8.4 Get Assignment Approval

`GET /api/platform/v1/role-assignment-requests/{requestId}`

Permission:

`platform.roles.view`

### 8.5 Approve Assignment

`POST /api/platform/v1/role-assignment-requests/{requestId}/approve`

Permission:

`platform.roles.approve`

The requester must not approve their own high-risk assignment request.

### 8.6 Revoke Assignment

`POST /api/platform/v1/role-assignments/{assignmentId}/revoke`

Permission:

`platform.roles.revoke`

Request:

```json
{
  "reason": "Administrative responsibility ended."
}
```

Revocation must take effect according to the authorization freshness policy.

## 9. Delegation API

### 9.1 List Delegations

`GET /api/platform/v1/delegations`

Permission:

`platform.delegations.view`

### 9.2 Create Delegation

`POST /api/platform/v1/delegations`

Permission:

`platform.delegations.create`

Request:

```json
{
  "delegateOperatorId": "operator-id",
  "permissions": [
    "platform.tenants.view",
    "platform.academies.view"
  ],
  "scope": {
    "type": "Tenant",
    "id": "tenant-id"
  },
  "effectiveFrom": "2026-12-11T10:30:00Z",
  "effectiveUntil": "2026-12-18T10:30:00Z",
  "reason": "Temporary administrative delegation."
}
```

The server must ensure the delegator cannot grant authority beyond their own permitted delegation boundary.

### 9.3 Suspend Delegation

`POST /api/platform/v1/delegations/{delegationId}/suspend`

Permission:

`platform.delegations.suspend`

### 9.4 Revoke Delegation

`POST /api/platform/v1/delegations/{delegationId}/revoke`

Permission:

`platform.delegations.revoke`

## 10. Customer-Data Access API

### 10.1 List Requests and Grants

`GET /api/platform/v1/customer-data-access`

Permission:

`platform.customer-data-access.view`

Filters:

- `tenantId`
- `academyId`
- `requesterId`
- `status`
- `createdFrom`
- `createdUntil`

### 10.2 Create Access Request

`POST /api/platform/v1/customer-data-access-requests`

Permission:

`platform.customer-data-access.request`

Request:

```json
{
  "tenantId": "tenant-id",
  "academyId": "academy-id",
  "purpose": "Investigate a reported application issue.",
  "justification": "The customer reported an error that requires reviewing a specific record.",
  "dataBoundary": {
    "resourceTypes": [
      "SupportDiagnostic"
    ],
    "resourceIds": [
      "resource-id"
    ]
  },
  "allowedOperations": [
    "Read"
  ],
  "effectiveUntil": "2026-12-11T12:00:00Z"
}
```

The requested access must be as narrow as possible.

The server must validate the target Tenant and Academy relationship.

### 10.3 Get Access Request

`GET /api/platform/v1/customer-data-access-requests/{requestId}`

Permission:

`platform.customer-data-access.view`

### 10.4 Approve Access Request

`POST /api/platform/v1/customer-data-access-requests/{requestId}/approve`

Permission:

`platform.customer-data-access.approve`

Request:

```json
{
  "decisionReason": "Approved for the documented support investigation."
}
```

The requester cannot approve their own ordinary access request.

Approval must not expand the original requested data boundary without an explicit amended request.

### 10.5 Reject Access Request

`POST /api/platform/v1/customer-data-access-requests/{requestId}/reject`

Permission:

`platform.customer-data-access.approve`

Request:

```json
{
  "decisionReason": "The requested access is not sufficiently justified."
}
```

### 10.6 Revoke Grant

`POST /api/platform/v1/customer-data-access-grants/{grantId}/revoke`

Permission:

`platform.customer-data-access.revoke`

Request:

```json
{
  "reason": "Investigation completed."
}
```

### 10.7 Use Approved Grant

Customer-data access is not exposed as a generic unrestricted Platform IAM read endpoint.

The controlled gateway validates an active grant and permits only the approved operation set.

Actual data retrieval belongs to the owning Academy service or approved integration.

## 11. Emergency Access API

### 11.1 List Emergency Authorizations

`GET /api/platform/v1/emergency-access`

Permission:

`platform.emergency-access.view`

### 11.2 Request Emergency Access

`POST /api/platform/v1/emergency-access-requests`

Permission:

`platform.emergency-access.request`

Request:

```json
{
  "tenantId": "tenant-id",
  "academyId": "academy-id",
  "incidentReference": "incident-reference",
  "reason": "Critical production incident requiring exceptional investigation.",
  "dataBoundary": {
    "resourceTypes": [
      "SupportDiagnostic"
    ]
  },
  "allowedOperations": [
    "Read"
  ],
  "requestedDurationMinutes": 30
}
```

The requested duration must be bounded by emergency access policy.

### 11.3 Approve Emergency Access

`POST /api/platform/v1/emergency-access-requests/{requestId}/approve`

Permission:

`platform.emergency-access.approve`

Approval must enforce the configured separation-of-duties procedure.

### 11.4 Activate Emergency Access

`POST /api/platform/v1/emergency-access-requests/{requestId}/activate`

Permission:

`platform.emergency-access.activate`

Activation requires a valid approval or an explicitly defined emergency exception procedure.

### 11.5 Revoke Emergency Access

`POST /api/platform/v1/emergency-access/{authorizationId}/revoke`

Permission:

`platform.emergency-access.revoke`

### 11.6 Review Emergency Access

`POST /api/platform/v1/emergency-access/{authorizationId}/review`

Permission:

`platform.emergency-access.review`

Request:

```json
{
  "reviewOutcome": "Justified",
  "findings": "Access was limited to the documented incident."
}
```

Emergency access must expire automatically even if no manual revocation occurs.

## 12. Session and Security API

### 12.1 List Operator Sessions

`GET /api/platform/v1/operators/{operatorId}/sessions`

Permission:

`platform.operators.security.view`

### 12.2 Revoke Session

`POST /api/platform/v1/sessions/{sessionId}/revoke`

Permission:

`platform.security.sessions.revoke`

The current operator may also revoke their own session through sign-out.

### 12.3 List Security Events

`GET /api/platform/v1/security-events`

Permission:

`platform.security.events.view`

Supported filters:

- `eventType`
- `operatorId`
- `targetType`
- `targetId`
- `outcome`
- `from`
- `until`

Security event retrieval must apply scope restrictions.

## 13. Audit API

### 13.1 Search Audit Records

`GET /api/platform/v1/audit-events`

Permission:

`platform.audit.view`

Supported filters:

- `actorId`
- `action`
- `targetType`
- `targetId`
- `scopeType`
- `scopeId`
- `from`
- `until`
- `outcome`

### 13.2 Get Audit Record

`GET /api/platform/v1/audit-events/{eventId}`

Permission:

`platform.audit.view`

### 13.3 Export Audit Records

`POST /api/platform/v1/audit-exports`

Permission:

`platform.audit.export`

Exports must be restricted by scope and filtering policy.

Export generation must be auditable.

### 13.4 Audit Integrity

The public API must not provide ordinary update or delete operations for historical audit events.

Retention and archival administration are separate privileged workflows.

## 14. Authorization API

### 14.1 Check Permission

`POST /api/platform/v1/authorization/check`

This endpoint may support administrative diagnostics.

It must not become a general authorization bypass or replace enforcement inside protected operations.

Request:

```json
{
  "operatorId": "operator-id",
  "permission": "platform.tenants.view",
  "scope": {
    "type": "Tenant",
    "id": "tenant-id"
  }
}
```

Permission:

`platform.security.investigations.manage`

The endpoint must not allow a caller to impersonate an arbitrary operator for real operations.

Its result is diagnostic and must not be accepted as a reusable authorization token.

### 14.2 Effective Permissions

`GET /api/platform/v1/authorization/effective-permissions`

Returns the current authenticated operator's effective permissions and scopes for UI display.

The response must not replace server-side authorization checks.

## 15. Standard Response Conventions

### 15.1 Successful Resource Response

```json
{
  "data": {
    "id": "resource-id",
    "status": "active"
  }
}
```

### 15.2 Collection Response

```json
{
  "data": [],
  "page": {
    "nextCursor": null,
    "hasMore": false
  }
}
```

### 15.3 Validation Error

Use `application/problem+json`.

Example:

```json
{
  "type": "https://cohesio.example/problems/validation",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "errors": {
    "effectiveUntil": [
      "The effective end time must be later than the effective start time."
    ]
  },
  "traceId": "trace-id"
}
```

### 15.4 Error Status Codes

| HTTP status | Meaning |
|---|---|
| 400 | Invalid request or validation failure |
| 401 | Authentication required or invalid |
| 403 | Authenticated but unauthorized |
| 404 | Resource not found or intentionally concealed |
| 409 | State conflict or duplicate operation |
| 412 | Concurrency precondition failed |
| 422 | Valid request structure but invalid business transition |
| 429 | Rate limit exceeded |
| 500 | Unexpected server error |
| 503 | Required dependency unavailable |

The system must avoid disclosing sensitive resource existence through error responses.

## 16. Security Requirements for Endpoints

1. Authentication endpoints must use rate limiting.
2. Password recovery must not reveal account existence.
3. Protected endpoints must enforce server-side authorization.
4. Client-supplied scope identifiers must be validated against authoritative ownership.
5. Every privileged action must be audited.
6. High-risk operations must enforce step-up authentication.
7. Customer-data access must validate a separate active grant.
8. Emergency access must validate a separate emergency authorization.
9. Revocation must be enforced promptly.
10. Sensitive values must not be returned in API responses.
11. Error responses must not reveal stack traces or secrets.
12. Mutating requests must support CSRF protection when cookie authentication is used.
13. Idempotency must be enforced for applicable retryable operations.
14. Resource access must not cross Tenant or Academy boundaries without explicit authorization.
15. Authorization failures must not expose internal policy details to untrusted clients.

## 17. API and Domain Boundary Rules

The API must not:

- Expose EF Core entities directly.
- Expose ASP.NET Identity internal persistence entities.
- Accept arbitrary permission expressions.
- Allow arbitrary role-to-permission composition without governance.
- Accept client-provided claims as proof of authorization.
- Provide unrestricted Academy database access.
- Provide direct customer academic-data browsing through ordinary operator endpoints.
- Expose emergency access as a permanent role.
- Allow deletion of historical assignments or audit records through ordinary endpoints.

Request and response contracts must be independent of persistence models.

## 18. Integration Ownership

| Integration | Direction | Responsibility |
|---|---|---|
| API Host | Host to Platform IAM Presentation | Endpoint composition |
| Platform Identity | Platform IAM to Identity infrastructure | Authentication and credentials |
| Tenancy | Platform IAM to Tenancy contracts | Validate Tenant and Academy targets |
| Subscription and Billing | Platform IAM to module contracts | Authorized commercial administration |
| Provisioning | Platform IAM to provisioning contracts | Authorized provisioning operations |
| Security and Audit | Platform IAM to audit infrastructure | Security event persistence |
| Academy Data Plane | Controlled gateway to Academy boundary | Approved customer-data operations |

Cross-module integration must use public contracts rather than direct access to another module's internal persistence.

## 19. Initial API Scope

The first implementation should prioritize:

1. Operator sign-in and MFA.
2. Current operator and sign-out.
3. Operator invitation and lifecycle.
4. Role and permission catalog retrieval.
5. Role assignment and revocation.
6. Delegation management.
7. Authorization evaluation.
8. Security event recording and retrieval.

Customer-data access and emergency access should follow after their security and integration contracts are established.

The API contract does not imply that every endpoint must be implemented in the first development iteration.

## 20. Open Decisions

1. Whether authentication uses cookie sessions only or also issues access tokens.
2. Exact API versioning and deprecation policy.
3. Whether administrative APIs use cursor or offset pagination in all cases.
4. Whether operator invitations are delivered by an internal notification module or an external email provider.
5. Exact request and approval workflow for privileged role assignments.
6. Exact customer-data gateway transport and authorization context.
7. Whether security event and audit APIs share one query contract.
8. Whether long-running exports use asynchronous jobs.
9. Exact idempotency retention period.
10. Whether the diagnostic authorization endpoint is included in the initial release.

These decisions must be finalized before the corresponding endpoints are implemented.

## 21. Related Documents

- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/03-architecture/authorization-model.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
- `docs/04-architecture-decisions/ADR-0018-explicit-customer-data-access.md`

## 22. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM API contract |
