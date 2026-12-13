# Tenant Administration IAM — Implementation Plan

**Document ID:** COH-ENG-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio Control Plane

---

## 1. Purpose

This document defines the implementation sequence for Tenant Administration IAM.

It translates the following approved design artifacts into development work:

- Tenant IAM SRS.
- Tenant IAM domain model.
- Tenant IAM lifecycle.
- Tenant IAM architecture.
- Tenant IAM integration contracts.
- Tenant IAM API contract.
- Tenant IAM data model.
- Tenant IAM authorization catalog.
- Tenant IAM security model.
- Tenant IAM testing strategy.
- ADR-0019.
- ADR-0020.

The implementation must preserve the architectural separation between:

1. Platform IAM.
2. Tenant Administration IAM.
3. Academy IAM.

## 2. Implementation Principles

### 2.1 Modular Monolith

Tenant IAM is implemented as an independent module within the Cohesio modular monolith.

It owns:

- Domain.
- Application.
- Infrastructure.
- Presentation.

The API Host composes the module.

No independent deployment is required initially.

### 2.2 Independent Identity Context

Tenant IAM uses its own ASP.NET Core Identity configuration and persistence.

It must not share the Platform IAM user store.

It must not create or manage Academy IAM credentials.

### 2.3 Authorization Is Server-Side

JWT claims may identify the authenticated account and support authentication.

Current memberships, role assignments, delegations, and scope decisions remain server-side authoritative data.

### 2.4 Explicit Module Contracts

Tenant IAM communicates with:

- Tenancy.
- Subscription/Billing.
- Academy IAM.
- Notification.
- Audit.

Communication uses explicit contracts.

Direct access to another module's DbContext or repositories is prohibited.

### 2.5 Testing Is Part of Implementation

Every phase includes tests.

Security-sensitive behavior must not be postponed until the end of the module.

## 3. Module Structure

Suggested initial structure:

```text
src/
  Modules/
    TenantIam/
      Cohesio.TenantIam.Domain/
      Cohesio.TenantIam.Application/
      Cohesio.TenantIam.Infrastructure/
      Cohesio.TenantIam.Presentation/

  Hosts/
    Cohesio.ApiHost/
```

The exact namespace and project naming must follow the existing Cohesio solution conventions.

### 3.1 Domain

Owns:

- TenantAccount.
- TenantMembership.
- TenantRole.
- TenantPermission.
- TenantRoleAssignment.
- AuthorizationDelegation.
- TenantAdministratorInvitation.
- AcademyProvisioningRequest.
- AcademyAdministratorInvitationRequest.
- TenantAdministrativeSecurityPolicy.
- Domain lifecycle and invariants.

No framework or persistence dependencies.

### 3.2 Application

Owns:

- Commands and queries.
- Use-case orchestration.
- Authorization abstractions.
- Integration contracts.
- Validation.
- Transaction coordination.
- Application-level result handling.

### 3.3 Infrastructure

Owns:

- EF Core persistence.
- Tenant IAM ASP.NET Core Identity configuration.
- Database migrations.
- Outbox and inbox.
- Identity stores.
- Integration adapters.
- Background processing.
- Authorization persistence and cache implementation.

### 3.4 Presentation

Owns:

- Tenant IAM HTTP endpoints.
- Request and response DTOs.
- Endpoint-specific validation.
- Authentication requirements.
- OpenAPI metadata.
- HTTP error mapping.

## 4. Phase 0 — Solution and Module Foundation

### Objectives

Establish the module boundary and project references before implementing business behavior.

### Work Items

1. Create the four Tenant IAM projects.
2. Add project references following the established architecture.
3. Register the module through the API Host composition mechanism.
4. Establish module configuration and dependency injection entry points.
5. Establish module-owned EF Core DbContext.
6. Establish module-owned migration configuration.
7. Add a basic health and readiness integration where supported by the host.
8. Add initial architecture tests.

### Required Dependencies

- Existing API Host.
- Existing module registration conventions.
- Existing shared abstractions, if already established.

### Tests

- Project dependency tests.
- Module registration test.
- API Host composition test.
- DbContext registration test.

### Acceptance Criteria

- All four projects build.
- Dependency directions are correct.
- Tenant IAM can be registered without accessing another module's internals.
- Tenant IAM persistence is independently configurable.
- Architecture tests pass.

## 5. Phase 1 — Tenant Identity Foundation

### Objectives

Implement Tenant IAM authentication independently from Platform IAM.

### Work Items

1. Configure dedicated ASP.NET Core Identity types.
2. Create Tenant IAM Identity DbContext.
3. Configure Identity table names or schema.
4. Configure password and lockout policies.
5. Configure email confirmation.
6. Configure authentication scheme separation.
7. Implement TenantAccount.
8. Implement Identity-to-TenantAccount association.
9. Implement account lifecycle.
10. Create initial migrations.
11. Add account lookup and authentication integration.
12. Add secure account status enforcement.

### Security Requirements

- Platform IAM credentials cannot authenticate as Tenant IAM.
- Academy IAM credentials cannot authenticate as Tenant IAM.
- Password hashes and security stamps are never exposed through domain APIs.
- Suspended accounts cannot perform normal administrative operations.
- Identity account association is one-to-one.

### Tests

- Identity registration and authentication.
- Identity persistence separation.
- Account lifecycle tests.
- Account-to-Identity uniqueness.
- Invalid and expired authentication.
- Account suspension behavior.
- Cross-context authentication rejection.

### Acceptance Criteria

- Tenant IAM authentication works independently.
- TenantAccount maps to exactly one Tenant Identity user.
- Platform IAM and Tenant IAM persistence remain separate.
- Account lifecycle restrictions are enforced.
- Migrations apply successfully.

## 6. Phase 2 — Tenant Membership and Context Resolution

### Objectives

Establish Tenant membership as the administrative authorization boundary.

### Work Items

1. Implement TenantMembership.
2. Implement membership lifecycle.
3. Implement account-to-membership queries.
4. Implement active Tenant context resolution.
5. Validate requested Tenant against authoritative membership data.
6. Integrate Tenant lookup through Tenancy contracts.
7. Implement membership repository and persistence mappings.
8. Implement membership lifecycle use cases.
9. Implement current account and membership endpoints.
10. Implement membership listing and details endpoints.

### Context Resolution

For every Tenant-scoped request:

1. Resolve authenticated TenantAccount.
2. Resolve requested Tenant.
3. Verify active membership.
4. Verify account lifecycle.
5. Continue to permission evaluation.

A client-supplied Tenant ID is only a context selector.

### Important Product Decision

Multiple Tenant memberships for one account remain provisional.

The implementation must not make this assumption difficult to change.

If the decision is not finalized before implementation, retain the explicit account-to-membership relationship without building unnecessary cross-Tenant account management workflows.

### Tests

- Membership lifecycle.
- Duplicate membership prevention.
- Tenant context resolution.
- Unknown Tenant.
- Missing membership.
- Suspended and revoked membership.
- Cross-Tenant identifier substitution.
- Tenancy dependency failure.

### Acceptance Criteria

- Tenant context cannot be established without valid membership.
- Membership lifecycle is enforced.
- Tenant membership data is independently persisted.
- Cross-Tenant membership access is denied.
- Tenant lookup uses the Tenancy contract.

## 7. Phase 3 — Authorization Foundation

### Objectives

Implement scoped RBAC, role assignments, permissions, and authorization evaluation.

### Work Items

1. Implement TenantRole.
2. Implement TenantPermission.
3. Implement RolePermission mapping.
4. Seed the initial permission catalog.
5. Seed approved built-in roles.
6. Implement TenantRoleAssignment.
7. Implement scope validation.
8. Implement role assignment lifecycle.
9. Implement delegation authority validation.
10. Implement authorization handlers.
11. Implement permission evaluation service.
12. Implement authorization caching only when needed.
13. Implement cache invalidation and fail-closed behavior.
14. Implement role and assignment endpoints.

### Initial Scope Types

- Tenant.
- Academy.
- Resource.

Branch scope is deferred.

### Authorization Evaluation

Authorization must consider:

- Account lifecycle.
- Membership lifecycle.
- Role assignment lifecycle.
- Effective date and expiration.
- Role status.
- Permission membership.
- Requested scope.
- Tenant and Academy ownership.
- Delegation authority where relevant.

JWT role claims must not be the sole authorization source.

### Protected Ownership

Do not implement Tenant ownership as an ordinary assignable role.

Until the ownership model is finalized:

- Prevent ordinary role assignment from creating ownership.
- Enforce existing ownership protection constraints.
- Keep ownership transfer and recovery outside ordinary role management.

### Tests

- Role-permission mapping.
- Scope validation.
- Assignment lifecycle.
- Expired assignment rejection.
- Wrong-Tenant Academy rejection.
- Resource scope validation.
- Permission evaluation.
- Authorization cache invalidation.
- Protected ownership restrictions.
- Unauthorized mutation prevention.

### Acceptance Criteria

- Scoped RBAC works.
- Permission checks are server-side.
- Assignments cannot exceed administrator authority.
- Tenant scope does not imply global Platform authority.
- Cross-Tenant access fails closed.
- Protected ownership cannot be granted through ordinary role assignment.

## 8. Phase 4 — Delegation

### Objectives

Implement controlled delegation of administrative authority.

### Work Items

1. Implement AuthorizationDelegation.
2. Implement delegated role mappings.
3. Implement delegation lifecycle.
4. Implement delegator authority validation.
5. Implement scope containment validation.
6. Implement delegation creation.
7. Implement delegation revocation.
8. Link assignments to their originating delegation where applicable.
9. Add delegation endpoints.
10. Implement audit integration.

### Tests

- Delegator authority validation.
- Delegate membership validation.
- Scope containment.
- Expired delegation rejection.
- Suspended delegation rejection.
- Revoked delegation rejection.
- Protected ownership restriction.
- Revocation and existing assignment behavior.
- Concurrent delegation revocation and assignment.

### Acceptance Criteria

- Administrators cannot delegate authority they do not possess.
- Delegation cannot exceed the delegator's scope.
- Delegation is time-bound.
- Revoked delegation cannot authorize new assignments.
- Existing assignments preserve their own lifecycle.

## 9. Phase 5 — Tenant Administrator Invitations

### Objectives

Implement secure Tenant administrator onboarding.

### Work Items

1. Implement TenantAdministratorInvitation.
2. Implement secure token generation.
3. Implement token hashing or protected storage.
4. Implement invitation expiration.
5. Implement invitation revocation.
6. Implement initial role assignment requests.
7. Implement email ownership verification.
8. Implement account creation or eligible account association.
9. Implement membership creation.
10. Implement invitation acceptance.
11. Implement notification integration.
12. Implement idempotent acceptance.
13. Implement invitation endpoints.
14. Implement audit events.

### Security Requirements

- No public account enumeration.
- No raw token persistence.
- No token reuse.
- No acceptance after expiry or revocation.
- No recipient-controlled Tenant substitution.
- No unauthorized initial role assignment.
- Existing account association requires proof of ownership.

### Tests

- Invitation creation.
- Token security.
- Invitation expiry.
- Invitation revocation.
- Email verification.
- Account association.
- Membership creation.
- Role assignment validation.
- Concurrent acceptance.
- Duplicate acceptance.
- Notification failure.
- Enumeration resistance.

### Acceptance Criteria

- Tenant administrators can be securely invited.
- Invitation acceptance is idempotent.
- One invitation creates at most one membership.
- Existing account association is secure.
- Notification failure does not corrupt invitation state.
- Invitation operations are audited.

## 10. Phase 6 — Academy Administration Integration

### Objectives

Allow Tenant administrators to initiate Academy administrative operations without crossing ownership boundaries.

### Work Items

1. Implement Tenancy Academy directory integration.
2. Implement Academy ownership validation.
3. Implement Subscription/Billing entitlement reader integration.
4. Implement AcademyProvisioningRequest.
5. Implement provisioning request idempotency.
6. Implement provisioning outbox messages.
7. Implement provisioning result handling.
8. Implement Academy administrator invitation requests.
9. Integrate with Academy IAM invitation contract.
10. Implement inbox processing.
11. Implement retry and reconciliation workflows.
12. Implement Academy administration endpoints.

### Academy Provisioning

Tenant IAM requests provisioning.

Tenancy owns Academy creation and lifecycle.

Tenant IAM must not create Academy records or Academy databases directly.

### Academy Administrator Invitation

Tenant IAM requests an invitation.

Academy IAM owns:

- Academy account creation.
- Credentials.
- Local role validation.
- Invitation lifecycle.
- Final account activation.

### Tests

- Academy ownership validation.
- Subscription entitlement validation.
- Provisioning request creation.
- Duplicate request handling.
- Outbox reliability.
- Inbox idempotency.
- Provisioning failure and reconciliation.
- Academy IAM unavailable.
- Requested Academy role rejection.
- Cross-Tenant Academy identifier substitution.

### Acceptance Criteria

- Academy provisioning is asynchronous and idempotent.
- Academy administrator invitations use Academy IAM contracts.
- No Academy credentials are stored by Tenant IAM.
- Tenant IAM never directly accesses Academy databases.
- Dependency failures remain observable and recoverable.

## 11. Phase 7 — Security Policy and Sessions

### Objectives

Implement Tenant administrative security controls.

### Work Items

1. Implement TenantAdministrativeSecurityPolicy.
2. Implement platform security minimum enforcement.
3. Implement policy history.
4. Implement session metadata and revocation integration.
5. Implement session listing.
6. Implement session revocation.
7. Implement MFA enforcement integration where configured.
8. Implement audit events.
9. Implement rate limits for sensitive operations.

### Tests

- Policy validation.
- Platform minimum enforcement.
- Policy update authorization.
- Session expiration.
- Session revocation.
- Account suspension and session behavior.
- MFA enforcement.
- Security policy concurrency.

### Acceptance Criteria

- Tenant policy cannot weaken mandatory platform controls.
- Security policy changes are audited.
- Session revocation takes effect within the documented bound.
- Session secrets are never exposed.

## 12. Phase 8 — Audit and Operational Reliability

### Objectives

Complete audit, idempotency, observability, and background processing.

### Work Items

1. Implement durable audit records.
2. Implement audit queries.
3. Implement audit export requests.
4. Implement idempotency persistence.
5. Implement outbox publisher.
6. Implement inbox processing infrastructure.
7. Implement retry policy.
8. Implement dead-letter or terminal failure handling.
9. Implement reconciliation jobs.
10. Implement structured logging.
11. Implement metrics and tracing.
12. Implement correlation identifier propagation.

### Tests

- Audit durability.
- Audit scope isolation.
- Audit metadata minimization.
- Idempotency behavior.
- Concurrent idempotency requests.
- Outbox retries.
- Inbox duplicate handling.
- Reconciliation.
- Poison message behavior.
- Logging secret leakage.

### Acceptance Criteria

- Privileged operations produce durable audit records.
- Retried operations do not produce duplicate business effects.
- Failed messages can be diagnosed and recovered.
- Integration outcomes can be reconciled.
- Logs and traces contain no credentials or raw tokens.

## 13. Phase 9 — API Completion

### Objectives

Complete and stabilize Tenant IAM HTTP endpoints.

### Work Items

1. Implement account endpoints.
2. Implement membership endpoints.
3. Implement invitation endpoints.
4. Implement role endpoints.
5. Implement delegation endpoints.
6. Implement Academy administration endpoints.
7. Implement subscription summary and invoice read endpoints through owning contracts.
8. Implement security endpoints.
9. Implement audit endpoints.
10. Implement Problem Details error mapping.
11. Implement pagination and filtering.
12. Implement idempotency headers.
13. Implement conditional update support where needed.
14. Publish OpenAPI documentation.
15. Verify API Host composition.

### Tests

- Route coverage.
- Authentication scheme coverage.
- Endpoint authorization matrix.
- Validation errors.
- Response DTO contracts.
- Pagination.
- Error mapping.
- Idempotency headers.
- Cross-Tenant resource substitution.
- OpenAPI generation.

### Acceptance Criteria

- All required endpoints follow the API contract.
- API errors are consistent.
- Endpoint authorization is enforced.
- No endpoint bypasses domain/application rules.
- OpenAPI accurately describes the public API.

## 14. Phase 10 — Full Testing and Security Verification

### Objectives

Validate the module as an integrated system.

### Work Items

1. Run the full Domain test suite.
2. Run the full Application test suite.
3. Run Infrastructure tests against the real database provider.
4. Run Presentation integration tests.
5. Run cross-Tenant isolation tests.
6. Run invitation security tests.
7. Run role escalation tests.
8. Run delegation abuse tests.
9. Run concurrency tests.
10. Run outbox/inbox integration tests.
11. Run architecture tests.
12. Run critical end-to-end scenarios.
13. Review unresolved security findings.
14. Verify migration and rollback procedures.
15. Verify CI execution.

### Acceptance Criteria

- Required tests pass.
- Critical authorization and isolation scenarios pass.
- No unresolved critical security defect remains.
- Database migrations are repeatable and safe.
- Integration failure recovery is demonstrated.
- CI executes the required test suites.

## 15. Implementation Dependencies

Recommended order:

```text
Module Foundation
       |
       v
Tenant Identity
       |
       v
Membership and Context
       |
       v
Authorization Foundation
       |
       +------------------+
       |                  |
       v                  v
   Delegation       Invitations
       |                  |
       +--------+---------+
                |
                v
      Academy Integrations
                |
                v
       Security and Sessions
                |
                v
       Audit and Reliability
                |
                v
          API Completion
                |
                v
       Full Testing and Release
```

Some implementation work may proceed in parallel after its dependencies are established.

For example:

- API contract tests can be written alongside endpoint implementation.
- Persistence tests can be developed with their corresponding entities.
- Audit integration can begin alongside privileged command implementation.
- Security testing must run continuously, not only in Phase 10.

## 16. Out of Scope for Initial Implementation

Do not introduce the following without a separate approved decision:

- Independent Tenant IAM microservice.
- Shared Platform/Tenant Identity user store.
- Academy credentials in the Control Plane.
- Direct Academy database access from Tenant IAM.
- Branch-level Tenant IAM scope.
- Arbitrary custom role builder.
- Cross-Tenant administration without explicit membership.
- Distributed ACID transactions.
- Automatic ownership transfer.
- Automatic role assignment from subscription entitlements.
- A general-purpose policy engine without demonstrated need.
- Complex multi-party approval workflows.

## 17. Delivery Milestones

The phases can be grouped into practical delivery milestones:

### Delivery A — Identity and Tenant Context

Includes:

- Phase 0.
- Phase 1.
- Phase 2.

Outcome: independent Tenant authentication and membership context.

### Delivery B — Authorization

Includes:

- Phase 3.
- Phase 4.

Outcome: scoped RBAC and controlled delegation.

### Delivery C — Administrative Onboarding

Includes:

- Phase 5.

Outcome: secure Tenant administrator invitation and acceptance.

### Delivery D — Academy Administration

Includes:

- Phase 6.

Outcome: Tenant administrators can request Academy provisioning and administrator invitations through module contracts.

### Delivery E — Security and Reliability

Includes:

- Phase 7.
- Phase 8.

Outcome: security policy, sessions, audit, idempotency, and reliable integration processing.

### Delivery F — API and Verification

Includes:

- Phase 9.
- Phase 10.

Outcome: complete Tenant IAM API with verified authorization and integration behavior.

## 18. Definition of Module Completion

Tenant IAM is ready for integration into the initial Cohesio platform when:

- Its four project boundaries are implemented.
- Its Identity context is independent.
- Tenant accounts and memberships function correctly.
- Scoped authorization is enforced server-side.
- Delegation is constrained.
- Tenant administrator invitations are secure.
- Academy provisioning and invitation requests use explicit contracts.
- Security policies and sessions are handled safely.
- Audit and integration reliability are operational.
- APIs conform to the API contract.
- Required tests pass.
- Architecture constraints are enforced by automated tests.
- No unresolved critical security defect remains.

## 19. Implementation Governance

During implementation:

- Update the SRS when an approved requirement changes.
- Update the domain model when domain behavior changes.
- Create an ADR for significant architectural decisions.
- Update the API contract when public behavior changes.
- Update the data model when persistence decisions change.
- Add tests with every meaningful behavior.
- Keep migrations owned by Tenant IAM.
- Do not silently turn open decisions into permanent assumptions.
- Do not expand scope merely because an implementation detail makes it convenient.

The implementation should favor the simplest design that preserves the documented domain boundaries and security requirements.

---

**End of Document**
