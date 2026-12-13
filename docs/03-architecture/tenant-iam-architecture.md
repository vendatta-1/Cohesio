# Tenant Administration IAM — Architecture

**Document ID:** COH-ARCH-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio  
**Deployment Boundary:** Control Plane

---

## 1. Purpose

This document defines the technical architecture and module boundaries for Tenant Administration IAM.

It translates the Tenant Administration IAM requirements and domain model into an implementable modular architecture.

The design preserves the separation between:

1. Platform IAM.
2. Tenant Administration IAM.
3. Academy IAM.

Tenant Administration IAM operates in the Control Plane and provides customer-side administrative authentication and authorization.

## 2. Architectural Decisions

The initial implementation follows these decisions:

- Modular Monolith.
- Module-owned Presentation project.
- One initial API Host composing module endpoints.
- Clean Architecture within the module.
- Domain-driven design.
- ASP.NET Core Identity for Tenant Administration authentication.
- Independent Tenant Administration Identity population.
- Scoped RBAC with explicit permissions.
- Server-side authorization evaluation.
- Control Plane database persistence.
- Transactional Outbox and idempotent Inbox for cross-context workflows.
- Explicit integration contracts with Tenancy, Subscription and Billing, and Academy IAM.

Tenant IAM does not depend on Platform IAM identity records or Academy IAM internals.

## 3. Deployment and Context Boundaries

### 3.1 Control Plane

The Control Plane hosts:

- Platform IAM.
- Tenant Administration IAM.
- Tenancy.
- Subscription and Billing.
- Shared platform infrastructure and integration capabilities.

These modules may share the initial runtime and database server.

They must preserve their logical ownership boundaries.

### 3.2 Academy Data Plane

Each Academy has its own database and local IAM context.

Academy IAM owns Academy accounts, credentials, roles, permissions, and local authentication.

Tenant Administration IAM communicates with Academy IAM only through explicit contracts.

### 3.3 Identity Separation

| Concern | Platform IAM | Tenant Administration IAM | Academy IAM |
|---|---|---|---|
| Identity population | Cohesio operators | Customer administrators | Academy users |
| Runtime boundary | Control Plane | Control Plane | Academy Data Plane |
| Identity persistence | Platform identity store | Tenant identity store | Academy database |
| Authentication | Platform authentication | Tenant authentication | Academy authentication |
| Authorization | Platform scoped RBAC | Tenant scoped RBAC | Academy scoped RBAC |
| Primary scope | Platform and customer access grants | Tenant and Academy administration | Academy resources |
| Owns Academy credentials | No | No | Yes |
| Owns Tenant membership | No | Yes | No |
| Owns platform operator identity | Yes | No | No |

The three contexts must not share authentication cookies, Identity user tables, role assignments, or authorization claims as a common source of authority.

## 4. Module Structure

The module follows the established Cohesio module structure:

```text
TenantAdministrationIAM/
  TenantAdministrationIAM.Domain/
  TenantAdministrationIAM.Application/
  TenantAdministrationIAM.Infrastructure/
  TenantAdministrationIAM.Presentation/
```

### 4.1 Domain

Owns:

- TenantAccount.
- TenantMembership.
- TenantRole.
- TenantPermission.
- TenantRolePermission.
- TenantRoleAssignment.
- AuthorizationDelegation.
- TenantAdministratorInvitation.
- AcademyProvisioningRequest.
- TenantSecurityPolicy.
- Domain policies.
- Domain events.
- Domain invariants.

The Domain project must not depend on ASP.NET Core Identity, EF Core, HTTP, or external integration clients.

### 4.2 Application

Owns:

- Commands and queries.
- Use cases.
- Authorization orchestration.
- Application validation.
- DTOs and application contracts.
- Integration ports.
- Transaction boundaries.
- Outbox and Inbox orchestration.
- Idempotency handling.

Example feature organization:

```text
Features/
  Accounts/
    Activate/
    Suspend/
    Deactivate/
    Get/
  Memberships/
    Create/
    Activate/
    Suspend/
    Revoke/
    List/
  Roles/
    Create/
    Update/
    Deactivate/
    List/
  Permissions/
    List/
  RoleAssignments/
    Assign/
    Activate/
    Suspend/
    Revoke/
    List/
  Delegations/
    Grant/
    Revoke/
    List/
  Invitations/
    Create/
    Accept/
    Revoke/
    Resend/
  AcademyProvisioning/
    Create/
    Submit/
    Cancel/
    Get/
    Reconcile/
  SecurityPolicies/
    Get/
    Update/
  Authorization/
    Evaluate/
```

Features should be organized by use case rather than creating a generic service for every entity.

### 4.3 Infrastructure

Owns:

- EF Core persistence.
- Tenant Administration Identity configuration.
- Identity stores and user management.
- Database mappings.
- Repository implementations where needed.
- Outbox and Inbox persistence.
- Integration client implementations.
- Notification delivery adapters.
- Audit integration.
- Authorization cache implementation.
- Background processing.
- Idempotency persistence.

Infrastructure implements Application ports without moving business rules out of Domain.

### 4.4 Presentation

Owns:

- Tenant IAM HTTP endpoints.
- Request and response contracts.
- Authentication endpoint integration.
- Endpoint-level validation.
- OpenAPI metadata.
- HTTP status and error mapping.

Presentation must not access EF Core DbContexts directly.

Presentation must not contain business authorization rules.

## 5. ASP.NET Core Identity Architecture

### 5.1 Identity Population

Tenant Administration IAM uses a separate ASP.NET Core Identity configuration.

It must not use the Platform IAM Identity population or an Academy Identity population.

The initial implementation may use a dedicated Tenant Administration Identity DbContext and distinct Identity tables in the Control Plane database.

### 5.2 Identity User

The ASP.NET Core Identity user represents the authentication principal.

TenantAccount is the domain representation of the administrative identity.

The relationship is established through a stable identifier:

```text
Identity User
    |
    | IdentityUserId
    |
TenantAccount
```

Identity owns:

- Password hashes.
- Authentication credentials.
- MFA configuration and secrets.
- Lockout state.
- Password recovery.
- Authentication tokens.
- Identity-level security stamps.

Tenant IAM Domain owns:

- TenantAccount lifecycle.
- Tenant Memberships.
- Role assignments.
- Delegations.
- Administrative identity relationships.

The application must not expose IdentityUser entities outside the infrastructure and application integration boundary.

### 5.3 Authentication

Authentication is handled by the Tenant Administration authentication configuration.

The initial API Host must distinguish the authentication context being used.

Tenant administrator authentication must not be accepted as Platform IAM authentication.

Academy authentication must not be accepted as Tenant Administration authentication.

Authentication configuration must define:

- Separate cookie schemes or bearer validation contexts as appropriate.
- Explicit authentication scheme selection.
- Independent session policy.
- Independent token issuance and validation.
- Issuer and audience validation for token-based authentication.
- Session revocation and security-stamp behavior.

### 5.4 Token Claims

The authenticated principal may contain stable identity information and limited authentication metadata.

Tenant Memberships, role assignments, and scopes must not be treated as permanently authoritative JWT claims.

The system must resolve or validate the active Tenant context and current authorization state server-side.

A selected Tenant identifier is a requested context, not proof of membership.

## 6. Tenant Context Resolution

### 6.1 Request Context

Tenant administration requests operate within an explicit Tenant context.

The context may be selected through:

- A trusted route structure.
- A validated request context.
- A server-side context selection mechanism.

The exact transport mechanism belongs to the API contract.

### 6.2 Resolution Pipeline

The application must resolve:

1. Authenticated Tenant Account.
2. Requested Tenant context.
3. Active Tenant Membership.
4. Tenant lifecycle eligibility.
5. Requested operation and resource.
6. Applicable role assignments.
7. Permission.
8. Scope ownership.
9. Module-specific business policy.

The request must be denied if any required authoritative condition cannot be established.

### 6.3 Tenant and Academy Ownership

Tenancy is the authoritative source for Tenant and Academy ownership.

Tenant IAM must not trust client-supplied Academy identifiers.

For an Academy-scoped operation, the application must establish that:

- The Academy exists.
- The Academy belongs to the active Tenant.
- The current membership has applicable Academy scope.
- The Tenant and Academy lifecycle permit the operation.

## 7. Authorization Architecture

### 7.1 Authorization Model

Tenant IAM uses scoped RBAC:

```text
TenantAccount
    |
TenantMembership
    |
TenantRoleAssignment
    |
TenantRole
    |
TenantPermission
```

A role assignment includes:

- Tenant Membership.
- Role.
- Scope type.
- Scope identifier.
- Effective period.
- Lifecycle.
- Assigning membership.

### 7.2 Authorization Components

Application-level abstractions may include:

- ITenantAuthorizationService.
- ITenantContextAccessor.
- ITenantMembershipRepository.
- ITenantRoleAssignmentRepository.
- ITenantRoleRepository.
- ITenantScopeResolver.
- ITenantDelegationPolicy.
- ITenantAuthorizationStateProvider.

These are Application contracts. Infrastructure supplies persistence and integration implementations.

### 7.3 ASP.NET Core Authorization Integration

The Presentation and API Host layers integrate Tenant IAM authorization with ASP.NET Core authorization policies and custom authorization handlers.

An endpoint declares the required permission and applicable scope requirements.

The handler delegates the authoritative decision to Tenant IAM Application services.

Example conceptual endpoint requirement:

```csharp
[Authorize(Policy = "tenant.academies.manage")]
```

The policy name identifies a required capability, not a complete authorization decision.

The handler must evaluate the active Tenant context and target Academy scope.

### 7.4 Authorization Cache

Authorization data may be cached for performance.

The cache must define:

- Tenant and membership identity.
- Relevant role and permission versions.
- Scope identity.
- Expiration.
- Invalidation triggers.
- Maximum stale authorization window.
- Behavior during invalidation failure.

Membership revocation, assignment revocation, role permission changes, and account suspension must invalidate affected authorization state.

Highly privileged operations may require fresh authoritative evaluation.

### 7.5 Resource Authorization

Tenant IAM provides administrative authorization capabilities.

A module that owns a business resource remains responsible for its resource-level policies.

Tenant IAM must not become a universal resource authorization engine for academic modules.

## 8. Persistence Architecture

### 8.1 Database Ownership

Tenant IAM persists its domain data in the Control Plane database.

It may share the database server with other Control Plane modules, but its tables and mappings remain module-owned.

### 8.2 Suggested Schema Boundaries

```text
TenantIdentity
  IdentityUsers
  IdentityRoles
  IdentityClaims
  IdentityLogins
  IdentityTokens

TenantIAM
  TenantAccounts
  TenantMemberships
  TenantRoles
  TenantPermissions
  TenantRolePermissions
  TenantRoleAssignments
  AuthorizationDelegations
  TenantAdministratorInvitations
  AcademyProvisioningRequests
  TenantSecurityPolicies

TenantIAMIntegration
  OutboxMessages
  InboxMessages
  ProcessedMessages
  IdempotencyRecords
```

The exact physical schema can be adjusted to the chosen EF Core Identity integration, but ownership must remain explicit.

### 8.3 Persistence Rules

- Tenant IAM owns its tables.
- Platform IAM owns its own identity and authorization tables.
- Tenancy owns Tenant and Academy records.
- Subscription and Billing owns commercial records.
- No module may directly modify another module's tables.
- No Academy database may be treated as a Control Plane shared identity store.
- Cross-context integration must use contracts and events.

### 8.4 Concurrency

Use optimistic concurrency for sensitive lifecycle and authorization entities.

Invitation acceptance, role assignment changes, and delegation changes must prevent conflicting updates.

## 9. Tenant Administrator Invitation Architecture

The invitation workflow is:

1. Authorized administrator requests an invitation.
2. Application validates active membership and invitation permission.
3. Delegation policy validates proposed initial role assignments.
4. Invitation aggregate is created.
5. Token hash is persisted.
6. Outbox event is committed in the same transaction.
7. Notification integration sends the invitation.
8. Invitee accepts using the secure token.
9. Application validates expiration and token state.
10. Tenant Account is created or associated.
11. Tenant Membership is established.
12. Validated initial role assignments are created.
13. Acceptance and audit events are committed.

Invitation delivery is asynchronous.

The invitation workflow must be idempotent.

## 10. Academy Administrator Provisioning Architecture

### 10.1 Ownership

Tenant IAM initiates the request.

Tenancy validates Tenant and Academy ownership.

Academy IAM owns the resulting local invitation and account.

### 10.2 Request Flow

```text
Tenant Administrator
        |
        v
Tenant IAM Presentation
        |
        v
Tenant IAM Application
        |
        +--> Validate membership and permission
        |
        +--> Validate Tenant / Academy ownership
        |
        +--> Validate requested Academy role
        |
        v
AcademyProvisioningRequest
        |
        v
Control Plane Outbox
        |
        v
Academy Provisioning Integration
        |
        v
Target Academy IAM
        |
        +--> Validate request
        |
        +--> Create Academy-local invitation
        |
        +--> Return authoritative outcome
        |
        v
Control Plane Inbox
        |
        v
Update provisioning request
```

### 10.3 Integration Rules

- Every request has an idempotency identity.
- Every request has a correlation identifier.
- The target Academy is determined from trusted Tenancy metadata.
- Academy IAM validates the target context.
- No Academy credentials cross the integration boundary.
- No direct Academy database writes are permitted.
- Unknown outcomes require reconciliation.
- Duplicate messages must not create duplicate invitations.
- A provisioning request accepted by Academy IAM does not imply account activation.

### 10.4 Transport

The initial implementation may use an in-process module integration abstraction or a transport adapter, provided that:

- The contract is independent of transport.
- Reliability semantics are explicit.
- The workflow is asynchronous where necessary.
- Outbox and Inbox behavior is preserved.
- The design does not assume distributed ACID transactions.

## 11. Tenancy Integration

Tenant IAM depends on Tenancy for:

- Tenant lookup.
- Academy lookup.
- Tenant-to-Academy ownership.
- Tenant lifecycle.
- Academy lifecycle.
- Academy provisioning metadata.
- Trusted routing metadata where needed.

Tenant IAM must not own or duplicate these records as its source of truth.

Tenancy changes must be reflected through explicit contracts or events.

## 12. Subscription and Billing Integration

Tenant IAM consumes approved commercial information from Subscription and Billing.

It may use subscription status and entitlement information when evaluating permitted administrative operations.

It must not:

- Create subscriptions.
- Change payment state.
- Define plan entitlements.
- Modify paid-through dates.
- Treat commercial entitlements as authorization permissions.

Commercial restrictions must be evaluated through explicit policy.

## 13. Audit Architecture

Tenant IAM emits security and administrative events to the platform audit infrastructure.

Important events include:

- Account activation and suspension.
- Membership activation and revocation.
- Role creation and modification.
- Role assignment creation and revocation.
- Delegation creation and revocation.
- Invitation acceptance and revocation.
- Academy provisioning requests and outcomes.
- Security policy changes.
- Denied privileged operations.

Audit records must identify actor, Tenant, scope, target, operation, timestamp, and outcome.

Sensitive authentication secrets and raw invitation tokens must never be recorded.

Security-critical operations must use durable audit/outbox persistence according to the platform audit policy.

## 14. Notification Integration

Tenant IAM may request notifications for:

- Tenant administrator invitations.
- Invitation expiration.
- Administrative security events.
- Academy provisioning outcomes.
- Security policy changes.

Notification delivery must not be part of the aggregate's synchronous transaction.

The notification provider is an infrastructure adapter.

## 15. Background Processing

Background workers may process:

- Invitation expiration.
- Invitation delivery retries.
- Role assignment expiration.
- Delegation expiration.
- Provisioning message dispatch.
- Provisioning reconciliation.
- Authorization cache invalidation recovery.
- Outbox and Inbox cleanup according to retention policy.

Expiration must also be enforced during request-time authorization.

Background processing is not the sole enforcement mechanism.

## 16. Security Boundaries

The implementation must enforce:

- Independent identity populations.
- Separate authentication schemes.
- Tenant isolation.
- Server-side membership validation.
- Explicit role and scope evaluation.
- Delegation constraints.
- Fail-closed authorization.
- Secure invitation token handling.
- No direct Academy database access.
- No implicit Platform IAM privileges.
- No implicit Academy IAM privileges.
- No trust in client-selected Tenant or Academy identifiers.
- Audit durability for privileged actions.

## 17. Failure Handling

### Authorization Dependency Failure

Privileged operations must fail closed if authoritative membership, scope ownership, or authorization state cannot be established.

### Tenancy Dependency Failure

Tenant or Academy scoped operations must fail closed when ownership or lifecycle cannot be validated.

### Academy IAM Unavailable

Provisioning requests remain recoverable through Outbox/Inbox and reconciliation.

### Notification Failure

Invitation state remains recoverable. Delivery can be retried without creating another invitation.

### Audit Failure

Security-critical operations must follow the durable audit policy. Where audit persistence is mandatory, the operation must not commit without a durable audit/outbox record.

### Cache Invalidation Failure

The system must use a bounded and explicit consistency policy. Privileged operations must not rely on stale authorization beyond the approved window.

## 18. Observability

The module must expose structured operational telemetry for:

- Authentication outcomes.
- Authorization decisions.
- Membership lifecycle transitions.
- Role assignment operations.
- Delegation operations.
- Invitation delivery and acceptance.
- Academy provisioning workflows.
- Integration retries and reconciliation.
- Outbox and Inbox failures.
- Authorization cache invalidation.

Telemetry must not disclose credentials, raw tokens, or unnecessary personal information.

## 19. Architecture Constraints

1. Domain has no dependency on ASP.NET Core Identity or EF Core.
2. Application owns use cases and integration abstractions.
3. Infrastructure implements persistence and external integration.
4. Presentation owns HTTP contracts.
5. API Host composes module endpoints.
6. Tenant IAM cannot access Platform IAM internals.
7. Tenant IAM cannot access Academy IAM internals.
8. Tenant IAM cannot directly access Academy databases.
9. Tenancy owns Tenant and Academy lifecycle.
10. Subscription and Billing owns commercial lifecycle.
11. Modules do not modify each other's tables.
12. Cross-context communication uses explicit contracts.
13. Authorization fails closed.
14. Cross-database distributed transactions are not assumed.

## 20. Future Evolution

The initial architecture must allow future evolution without requiring it now:

- Dedicated Control Plane deployment.
- Dedicated Tenant IAM API deployment.
- External identity providers.
- Enterprise SSO.
- More advanced delegated administration.
- Step-up authentication.
- Advanced customer approval workflows.
- Separate authorization policy services.
- Distributed messaging infrastructure.
- Dedicated customer security policy management.

These capabilities must not compromise the initial identity and authorization boundaries.

## 21. Related Documents

- `docs/02-requirements/modules/tenant-iam-srs/current/tenant-iam-srs.md`
- `docs/05-domain/tenant-iam-domain-model.md`
- `docs/05-domain/tenant-iam-lifecycle.md`
- `docs/03-architecture/architecture-overview.md`
- `docs/03-architecture/iam-module-boundaries.md`
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/05-domain/tenancy-domain-model.md`
- `docs/05-domain/subscription-billing-domain-model.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/04-architecture-decisions/ADR-0001-module-owned-presentation.md`
- `docs/04-architecture-decisions/ADR-0003-separated-platform-and-academy-iam.md`
- `docs/04-architecture-decisions/ADR-0006-three-identity-contexts.md`
- `docs/04-architecture-decisions/ADR-0007-scoped-role-assignments.md`
