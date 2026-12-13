# Academy IAM — Implementation Plan

**Document ID:** COH-ENG-ACADEMY-IAM
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the implementation sequence for Academy IAM.

It converts the Academy IAM requirements, domain model, architecture, security model, API contract, and data model into ordered engineering phases.

The implementation MUST preserve:

- Academy-local identity ownership.
- ASP.NET Core Identity authentication.
- Scoped authorization.
- Explicit membership.
- Delegation-controlled administration.
- Student self-registration.
- Instructor invitation.
- People integration.
- Academy database isolation.
- Reliable integration events.
- Auditable security operations.

## 2. Implementation Principles

1. Implement domain rules before HTTP endpoints.
2. Establish persistence ownership before integrating Identity.
3. Implement authentication before authorization-dependent administrative workflows.
4. Build authorization around explicit permission identifiers and scopes.
5. Do not use Identity roles as the authoritative scoped authorization model.
6. Implement delegation before exposing privileged role assignment.
7. Keep People persistence outside Academy IAM.
8. Use application contracts for cross-module communication.
9. Use outbox/inbox for reliable asynchronous integration.
10. Include automated tests throughout implementation.
11. Avoid premature abstractions and distributed-service infrastructure.
12. Deliver a working vertical slice before expanding feature coverage.

## 3. Module Structure

Initial module projects:

```text
src/
  Modules/
    AcademyIAM/
      AcademyIAM.Domain/
      AcademyIAM.Application/
      AcademyIAM.Infrastructure/
      AcademyIAM.Presentation/
```

Responsibilities:

### AcademyIAM.Domain

- Account lifecycle concepts.
- Membership.
- Roles.
- Permissions.
- Role assignments.
- Delegation.
- Invitations.
- Security policy.
- Domain invariants.
- Domain events.

### AcademyIAM.Application

- Commands and queries.
- Validators.
- Authorization orchestration.
- Application services.
- Integration contracts.
- Transaction boundaries.
- Use-case coordination.

### AcademyIAM.Infrastructure

- ASP.NET Core Identity integration.
- EF Core persistence.
- Database configurations.
- Repository implementations where needed.
- Outbox/inbox persistence.
- Token and session infrastructure.
- Notification and integration adapters.

### AcademyIAM.Presentation

- Authentication endpoints.
- IAM administrative endpoints.
- Request/response contracts.
- Endpoint validation.
- OpenAPI metadata.
- HTTP error mapping.

The API Host composes the module endpoints.

## 4. Dependencies and Integration Boundaries

Academy IAM requires:

| Dependency | Responsibility |
|---|---|
| Tenancy | Trusted Academy context and lifecycle |
| People | Person and specialized profile management |
| Notification | Invitation and verification delivery |
| Audit | Durable audit integration |
| Control Plane | AcademyUserDirectory projection |
| Academy database infrastructure | Academy-local persistence |

The following boundaries MUST be preserved:

- Academy IAM does not own Person.
- Academy IAM does not own course or enrollment data.
- Academy IAM does not own Tenant identity.
- Academy IAM does not own Platform identity.
- Academy IAM does not own billing or subscription state.
- Academy IAM does not authenticate users from another Academy.

## 5. Phase 0 — Engineering Foundation

### Objectives

Prepare the module structure and integration conventions.

### Tasks

1. Create the four AcademyIAM projects.
2. Add project references according to architecture boundaries.
3. Register the module with the API Host.
4. Define module dependency rules.
5. Configure logging and correlation identifiers.
6. Configure validation conventions.
7. Define common API response and error mapping.
8. Establish database migration conventions.
9. Configure automated test projects.

### Deliverables

- AcademyIAM.Domain.
- AcademyIAM.Application.
- AcademyIAM.Infrastructure.
- AcademyIAM.Presentation.
- Module registration.
- Dependency rules.
- Initial test project structure.

### Completion Criteria

- Module builds independently.
- API Host can register Academy IAM endpoints.
- Project references respect module boundaries.
- Automated build and test execution are available.

## 6. Phase 1 — Trusted Academy Context

### Objectives

Ensure every Academy IAM operation executes against the correct Academy.

### Tasks

1. Integrate with Tenancy domain-resolution contracts.
2. Resolve Academy from trusted domain metadata.
3. Validate Academy lifecycle status.
4. Resolve Academy database registration.
5. Establish request-scoped Academy context.
6. Reject unknown or unverified domains.
7. Prevent client-supplied Academy identifiers from selecting a database.
8. Implement context propagation for background operations.

### Deliverables

- Trusted Academy context abstraction.
- Domain-resolution integration.
- Academy database resolution contract.
- Request context middleware or equivalent host integration.
- Context resolution tests.

### Completion Criteria

- Valid Academy requests resolve to the correct database.
- Unknown domains are rejected.
- Suspended Academies cannot perform prohibited operations.
- A request cannot switch Academy context by changing a request identifier.

## 7. Phase 2 — Identity and Persistence Foundation

### Objectives

Establish Academy-local account persistence.

### Tasks

1. Implement the custom Academy Identity user.
2. Configure ASP.NET Core Identity.
3. Configure Academy-local Identity stores.
4. Implement Academy account lifecycle persistence.
5. Implement Academy membership persistence.
6. Configure Identity security options.
7. Implement database mappings and migrations.
8. Define account creation and lifecycle application contracts.
9. Configure password hashing and lockout policies.
10. Add database isolation tests.

### Deliverables

- AcademyIdentityUser.
- Identity configuration.
- AcademyAccountState.
- AcademyMembership.
- EF Core mappings.
- Initial IAM migration.
- Account persistence tests.

### Completion Criteria

- Accounts are stored only in the resolved Academy database.
- Same email can exist in different Academy databases.
- Account lifecycle is distinct from Identity lockout.
- Membership is explicit.
- No global Academy account database is introduced.

## 8. Phase 3 — Authentication

### Objectives

Implement secure Academy-local authentication.

### Tasks

1. Implement login.
2. Implement logout.
3. Implement current-account retrieval.
4. Implement session and refresh behavior.
5. Implement email verification.
6. Implement password recovery.
7. Implement password change.
8. Implement account lockout.
9. Implement authentication rate limits.
10. Implement session revocation.
11. Implement safe authentication error responses.

### Deliverables

- Authentication use cases.
- Authentication endpoints.
- Token or cookie integration.
- Password recovery workflow.
- Email verification workflow.
- Authentication integration tests.

### Completion Criteria

- Authentication is Academy-local.
- Suspended and deactivated accounts cannot authenticate.
- Lockout is enforced.
- Password recovery does not reveal account existence.
- Logout and revocation invalidate the intended session.

## 9. Phase 4 — Membership and Account Administration

### Objectives

Implement the lifecycle of Academy participation.

### Tasks

1. Implement membership creation.
2. Implement membership activation.
3. Implement membership suspension.
4. Implement membership reactivation.
5. Implement membership revocation.
6. Implement account suspension.
7. Implement account reactivation.
8. Implement account deactivation.
9. Implement administrative account queries.
10. Implement lifecycle audit events.

### Deliverables

- Membership commands and queries.
- Account administration commands and queries.
- Membership endpoints.
- Account administration endpoints.
- Lifecycle tests.

### Completion Criteria

- Account and membership lifecycle remain independent.
- Revoked membership blocks protected Academy access.
- Account suspension blocks authentication and protected access.
- Historical records remain available according to authorization policy.
- All privileged lifecycle changes are audited.

## 10. Phase 5 — Permission Catalog and Roles

### Objectives

Establish the Academy authorization catalog.

### Tasks

1. Define stable permission identifiers.
2. Implement permission catalog persistence.
3. Seed initial system permissions.
4. Implement system role definitions.
5. Seed initial system roles.
6. Implement role-permission associations.
7. Implement role catalog queries.
8. Implement custom role management if enabled.
9. Prevent modification of protected roles.
10. Implement catalog versioning and migration rules.

### Deliverables

- AcademyPermission.
- AcademyRole.
- AcademyRolePermission.
- Permission catalog.
- Initial system roles.
- Catalog seeding mechanism.
- Role and permission tests.

### Completion Criteria

- Permission identifiers are stable.
- Unknown permissions are denied.
- System roles are protected.
- Role permissions are managed through controlled operations.
- Identity role tables do not become an alternative authorization authority.

## 11. Phase 6 — Scoped Authorization Engine

### Objectives

Implement server-side permission evaluation.

### Tasks

1. Implement Academy scope evaluation.
2. Implement Branch scope evaluation.
3. Implement Resource scope integration.
4. Implement active role-assignment resolution.
5. Implement permission resolution.
6. Implement assignment expiration enforcement.
7. Implement membership and account state checks.
8. Implement ASP.NET Core authorization policies.
9. Implement authorization handlers.
10. Implement authorization caching and invalidation.
11. Implement fail-closed behavior.

### Deliverables

- Authorization evaluation service.
- Scope evaluation services.
- ASP.NET Core policies.
- Authorization handlers.
- Cache invalidation mechanism.
- Authorization integration tests.

### Completion Criteria

- Effective access is calculated from current server-side state.
- Branch scope cannot grant access to unrelated Branches.
- Resource ownership is checked by the owning module.
- Revoked or expired assignments cannot authorize.
- Cross-Academy access is denied.

## 12. Phase 7 — Delegation and Role Assignment

### Objectives

Enable controlled administrative assignment of roles.

### Tasks

1. Implement delegation persistence.
2. Implement delegation lifecycle.
3. Implement grantable-role validation.
4. Implement delegation scope validation.
5. Implement delegation creation.
6. Implement delegation suspension and revocation.
7. Implement role assignment creation.
8. Implement role assignment revocation.
9. Implement assignment history.
10. Enforce protected ownership rules.
11. Add concurrency protection for privileged changes.

### Deliverables

- AcademyAuthorizationDelegation.
- AcademyDelegationRole.
- AcademyRoleAssignment.
- Delegation use cases.
- Role assignment use cases.
- Delegation and assignment endpoints.
- Authorization tests.

### Completion Criteria

- Administrators cannot grant privileges beyond their delegation.
- Delegation cannot exceed the delegator's scope.
- Role assignments retain their granting delegation.
- Revocation is terminal.
- Privileged operations are audited.

## 13. Phase 8 — Invitation and Instructor Onboarding

### Objectives

Implement administrator-controlled onboarding.

### Tasks

1. Implement invitation creation.
2. Generate secure invitation tokens.
3. Persist token hashes only.
4. Implement invitation expiration.
5. Implement invitation revocation.
6. Implement invitation resend.
7. Implement invitation acceptance.
8. Support new-account activation.
9. Support existing-account verification and acceptance.
10. Preserve existing credentials.
11. Revalidate inviter authority during acceptance.
12. Apply requested role assignments through authorization rules.
13. Integrate invitation delivery with Notification.

### Deliverables

- AcademyInvitation.
- AcademyInvitationRole.
- Invitation workflows.
- Invitation endpoints.
- Notification integration.
- Instructor onboarding tests.

### Completion Criteria

- Only authorized administrators can invite instructors.
- Existing local accounts are reused after verification.
- Existing credentials are never silently replaced.
- Invalid or expired invitations cannot be accepted.
- Student role assignments are not removed when Instructor is added.
- Invitation acceptance is safe under retries and concurrent requests.

## 14. Phase 9 — Student Self-Registration

### Objectives

Implement policy-controlled student registration.

### Tasks

1. Implement registration policy.
2. Implement public registration endpoint.
3. Create Academy-local account.
4. Apply Student role through server-side policy.
5. Create or coordinate Person through People.
6. Coordinate PersonAccountLink verification.
7. Implement email verification.
8. Handle duplicate registration safely.
9. Prevent role selection by the client.
10. Ensure public responses do not reveal account existence.

### Deliverables

- Student registration workflow.
- Registration policy.
- People integration.
- Registration endpoints.
- Registration tests.

### Completion Criteria

- Registration is available only when enabled.
- Student privileges are assigned by server policy.
- No public endpoint creates Instructor privileges.
- Existing accounts are not duplicated.
- Person and account association follows People ownership.

## 15. Phase 10 — People and Directory Integration

### Objectives

Complete reliable integration with People and the Control Plane.

### Tasks

1. Define account lifecycle integration events.
2. Define Person association contracts.
3. Publish approved account events through the outbox.
4. Consume People integration outcomes.
5. Publish directory projection events.
6. Implement Control Plane projection consumption.
7. Add idempotent inbox processing.
8. Implement retry and reconciliation.
9. Minimize projected personal data.
10. Ensure projection failures do not block Academy-local account operations.

### Deliverables

- Integration event contracts.
- Outbox and inbox.
- People integration handlers.
- Directory projection integration.
- Retry and reconciliation workflows.
- Integration tests.

### Completion Criteria

- People remains the source of truth for Person and profiles.
- Academy IAM remains the source of truth for local accounts.
- Directory projection is not used for authentication.
- Duplicate events do not duplicate state.
- Temporary integration failure is recoverable.

## 16. Phase 11 — Security Policy, MFA, and Audit

### Objectives

Complete Academy IAM security administration.

### Tasks

1. Implement versioned Academy security policy.
2. Enforce password policy.
3. Enforce lockout policy.
4. Implement MFA enrollment.
5. Implement MFA verification.
6. Implement recovery procedures.
7. Implement session management.
8. Implement privileged-operation step-up requirements where configured.
9. Persist security audit records.
10. Implement security event queries.
11. Add monitoring for suspicious activity.

### Deliverables

- AcademySecurityPolicy.
- MFA workflows.
- Session administration.
- Audit integration.
- Security event endpoints.
- Security integration tests.

### Completion Criteria

- Security policy cannot weaken platform minimum requirements.
- MFA state is enforced by the authentication pipeline.
- Sensitive administrative actions are auditable.
- Recovery procedures do not bypass account authorization.
- Session revocation works according to policy.

## 17. Phase 12 — API Completion

### Objectives

Expose supported IAM use cases through the module Presentation project.

### Tasks

1. Implement authentication endpoints.
2. Implement registration endpoints.
3. Implement account and membership endpoints.
4. Implement invitation endpoints.
5. Implement role and permission endpoints.
6. Implement role assignment endpoints.
7. Implement delegation endpoints.
8. Implement security policy endpoints.
9. Implement session endpoints.
10. Implement audit endpoints.
11. Apply validation and error mapping.
12. Generate OpenAPI documentation.
13. Apply pagination and rate limits.
14. Apply idempotency and concurrency conventions.

### Deliverables

- Complete supported API surface.
- OpenAPI documentation.
- API integration tests.
- API security tests.

### Completion Criteria

- API behavior matches the API contract.
- Protected endpoints enforce authorization.
- No sensitive persistence entity is returned directly.
- Error responses are consistent.
- Authentication and administrative APIs remain Academy-local.

## 18. Phase 13 — Testing and Verification

### Objectives

Verify the complete module and its integration boundaries.

### Test categories

#### Domain Tests

- Account lifecycle.
- Membership lifecycle.
- Role and permission invariants.
- Assignment lifecycle.
- Delegation boundaries.
- Invitation lifecycle.
- Security policy validation.

#### Application Tests

- Command validation.
- Permission enforcement.
- Scope enforcement.
- Idempotency.
- Transaction behavior.
- Integration orchestration.

#### Infrastructure Tests

- Identity persistence.
- EF Core mappings.
- Database constraints.
- Outbox and inbox.
- Migration execution.
- Token and session persistence.

#### API Tests

- Authentication.
- Registration.
- Invitation acceptance.
- Administrative operations.
- Error contracts.
- Rate limiting.
- Pagination.

#### Security Tests

- Account enumeration.
- Cross-Academy isolation.
- Privilege escalation.
- Delegation abuse.
- Scope bypass.
- Token replay.
- Session revocation.
- Mass assignment.
- Unauthorized role assignment.

#### Integration Tests

- Tenancy context resolution.
- People account association.
- Notification delivery failure.
- Directory projection recovery.
- Audit event delivery.

#### Architecture Tests

- Module dependency boundaries.
- Domain isolation from Infrastructure and Presentation.
- No direct cross-module DbContext access.
- No forbidden project references.

### Completion Criteria

- Automated test suite passes.
- Security-critical negative cases are covered.
- Database migrations work against a clean Academy database.
- Academy isolation tests pass.
- Integration failure and recovery paths are tested.
- Architecture rules are enforced automatically where practical.

## 19. Phase 14 — Operational Readiness

### Objectives

Prepare Academy IAM for controlled deployment.

### Tasks

1. Define migration orchestration across Academy databases.
2. Add migration status reporting.
3. Add structured security logging.
4. Add authentication and authorization metrics.
5. Add failed-login monitoring.
6. Add invitation failure monitoring.
7. Add outbox backlog monitoring.
8. Add session cleanup jobs.
9. Define database backup and restore validation.
10. Document security incident procedures.
11. Document account recovery and Academy owner recovery.
12. Define operational runbooks.

### Deliverables

- Operational metrics.
- Structured logs.
- Migration status visibility.
- Background processing configuration.
- Recovery runbooks.
- Operational tests.

### Completion Criteria

- Failures are observable.
- Database migrations can be tracked per Academy.
- Outbox backlogs are detectable.
- Backup and restore procedures preserve Academy isolation.
- Security incidents can be investigated through audit records.

## 20. Initial Release Scope

The first usable Academy IAM release MUST include:

- Trusted Academy context resolution.
- Academy-local ASP.NET Core Identity.
- Account lifecycle.
- Membership lifecycle.
- Login and logout.
- Password recovery.
- Email verification.
- Permission catalog.
- Initial system roles.
- Scoped role assignments.
- Delegation enforcement.
- Administrator invitations.
- Existing-account invitation acceptance.
- Student self-registration under Academy policy.
- Instructor onboarding.
- People integration.
- Durable audit events.
- Essential security tests.
- Academy database isolation tests.

MFA administration, custom roles, advanced session management, and configurable security policy may be phased according to the initial release security requirements. Mandatory platform security controls MUST NOT be deferred.

## 21. Deferred Capabilities

The following capabilities are not required for the first implementation unless a later product requirement makes them necessary:

- External identity providers.
- Social login.
- Cross-Academy global accounts.
- Global identity federation.
- Advanced risk-based authentication.
- Customer-defined authentication providers.
- Complex multi-party approval workflows.
- Advanced custom role templates.
- Centralized cross-Academy user authentication.
- Separate Academy IAM deployments.

Deferred capabilities MUST NOT compromise current identity isolation.

## 22. Engineering Risks

| Risk | Mitigation |
|---|---|
| Identity and domain state duplication | Define one authoritative source for each fact |
| Cross-Academy database selection | Trusted context resolution |
| Privilege escalation | Delegation and scope validation |
| Stale authorization cache | Explicit invalidation and short-lived cache |
| Invitation replay | Single-use token hashes and lifecycle validation |
| Existing account duplication | Verified account reuse |
| Integration failure | Outbox, inbox, retries, reconciliation |
| Migration inconsistency | Per-Academy migration tracking |
| Excessive initial scope | Deliver ordered vertical slices |
| Sensitive audit leakage | Minimized structured metadata |

## 23. Implementation Dependencies

The following dependencies MUST be available before their corresponding phases:

| Capability | Required before |
|---|---|
| Trusted Academy context | Identity persistence |
| Academy database resolver | Identity persistence |
| Identity persistence | Authentication |
| Membership model | Protected authorization |
| Permission catalog | Scoped authorization |
| Delegation model | Privileged role assignment |
| Notification contract | Invitation delivery |
| People contract | Person association |
| Outbox/inbox | Reliable asynchronous integration |
| Audit contract | Privileged security operations |

The implementation MAY build shared infrastructure in parallel where project dependencies permit, but MUST preserve these logical prerequisites.

## 24. Final Position

Academy IAM will be implemented incrementally as a module within the Cohesio modular monolith.

The implementation begins with trusted Academy context and local identity persistence, then adds authentication, membership, authorization, delegation, onboarding, integrations, security, and operational readiness.

Every phase includes explicit deliverables and automated testing requirements.

The result MUST remain Academy-local, independently secure, and consistent with the Control Plane and People ownership boundaries.

---

**End of Document**
