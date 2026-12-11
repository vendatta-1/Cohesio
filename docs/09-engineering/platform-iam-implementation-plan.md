# Platform IAM — Implementation Plan

**Document ID:** COH-ENG-PLATFORM-IAM-IMPLEMENTATION  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the implementation sequence for Platform IAM.

It translates the approved requirements, domain model, architecture, authorization catalog, security model, API contract, and data model into an incremental engineering plan.

The implementation must establish a secure and maintainable platform-operator identity and authorization foundation before enabling privileged customer-data access.

This plan is focused on the initial modular-monolith implementation.

It does not require independent Platform IAM deployment or microservices.

## 2. Implementation Objectives

The initial implementation must provide:

1. Independent Platform Operator identity.
2. Authentication through ASP.NET Core Identity.
3. Operator activation, suspension, and deactivation.
4. Platform roles and explicit permissions.
5. Scoped role assignments.
6. Authorization delegation.
7. Server-side authorization evaluation.
8. Secure privileged administrative APIs.
9. Security audit records.
10. Reliable integration events.
11. Customer-data access request and grant lifecycle.
12. Emergency access lifecycle.
13. Controlled integration with Tenancy, Subscription and Billing, Provisioning, and the Academy Data Plane.

## 3. Implementation Principles

- Implement the smallest complete vertical slice before expanding functionality.
- Keep Domain independent of ASP.NET Core, EF Core, and HTTP.
- Keep Application independent of Presentation and Infrastructure implementations.
- Keep module-owned HTTP contracts in Platform IAM Presentation.
- Use ASP.NET Core Identity for authentication credentials.
- Keep Platform IAM authorization data separate from Identity role tables.
- Use explicit permission codes.
- Enforce scope restrictions on the server.
- Fail closed when authorization cannot be established.
- Keep customer-data access disabled until its complete enforcement boundary exists.
- Use local transactions and Outbox rather than distributed transactions.
- Avoid premature microservice infrastructure.
- Do not introduce features solely to anticipate hypothetical future requirements.

## 4. Implementation Dependencies

Platform IAM depends on several foundational capabilities.

| Dependency | Required capability |
|---|---|
| API Host | Module composition, routing, middleware |
| Authentication infrastructure | ASP.NET Core Identity and authentication configuration |
| Control Plane persistence | Platform IAM database schema |
| Tenancy contracts | Tenant and Academy resolution |
| Security audit infrastructure | Reliable security-event recording |
| Notification infrastructure | Operator invitations and security alerts |
| Provisioning contracts | Authorized provisioning operations |
| Subscription and Billing contracts | Authorized commercial administration |
| Customer Data Access Gateway | Controlled customer-data operations |

Dependencies must be introduced through published contracts.

A missing dependency must not be replaced with direct access to another module's database.

## 5. Delivery Phases

## Phase 0 — Engineering Foundation

### Objectives

Establish the Platform IAM module structure and its integration boundaries.

### Work Items

1. Create the Platform IAM module projects:
   - `Cohesio.PlatformIAM.Domain`
   - `Cohesio.PlatformIAM.Application`
   - `Cohesio.PlatformIAM.Infrastructure`
   - `Cohesio.PlatformIAM.Presentation`

2. Register the module in the API Host through the approved module-composition mechanism.

3. Establish dependency injection registration for each layer.

4. Establish module configuration and options.

5. Establish the Platform IAM persistence boundary.

6. Define the initial module contract assembly or public application contracts.

7. Establish the migration ownership convention.

8. Establish structured logging and correlation identifiers.

### Completion Criteria

- The module can be registered by the API Host.
- Layer dependencies follow the approved architecture.
- Platform IAM owns its persistence configuration.
- No other module's internal persistence is referenced.

## Phase 1 — Platform Operator Identity

### Objectives

Implement the independent identity population for Cohesio platform personnel.

### Domain Work

Implement:

- `PlatformOperator`
- Operator lifecycle.
- Operator status transitions.
- Operator activation rules.
- Operator suspension and deactivation rules.

### Infrastructure Work

Configure ASP.NET Core Identity for Platform Operators.

Implement:

- Platform Identity user.
- Identity persistence.
- Password hashing and validation configuration.
- Lockout configuration.
- Security stamp handling.
- Authentication token or cookie configuration as selected by the host.

Platform authentication must remain separate from Academy and Tenant Administration authentication populations.

### Application Work

Implement:

- Create operator.
- Invite operator.
- Activate operator.
- Suspend operator.
- Reactivate operator where permitted.
- Deactivate operator.
- Retrieve operator details.
- List and search operators.

### Presentation Work

Expose the corresponding Platform IAM authentication and operator-administration endpoints according to the API contract.

### Completion Criteria

- Platform Operators have an independent authentication population.
- Operator lifecycle is represented independently of Identity credential state.
- Suspended and deactivated operators cannot perform protected operations.
- Operator administration is auditable.

## Phase 2 — Platform Authorization Foundation

### Objectives

Implement the Platform IAM authorization model.

### Domain Work

Implement:

- `PlatformRole`
- `PlatformPermission`
- `PlatformRolePermission`
- `PlatformRoleAssignment`
- Scope representation.
- Assignment lifecycle.
- Authorization delegation.

### Application Work

Implement:

- Create and update roles.
- Activate and deactivate roles.
- Assign permissions to roles.
- Assign roles to operators.
- Revoke assignments.
- Suspend and reactivate assignments where permitted.
- Validate assignment scope.
- Validate role-assignment delegation.
- Evaluate authorization.

### Authorization Requirements

The authorization evaluator must consider:

1. Operator lifecycle.
2. Authentication state.
3. Role lifecycle.
4. Assignment lifecycle.
5. Assignment effective period.
6. Permission membership.
7. Requested scope.
8. Delegation restrictions where applicable.
9. Target Tenant or Academy state where relevant.
10. Resource-specific policy when required.

An authenticated operator is not automatically authorized.

A permission name supplied by a client is never authoritative.

### Infrastructure Work

Implement persistence and efficient retrieval of authorization state.

Caching may be introduced only with explicit invalidation and freshness rules.

The authoritative authorization state remains server-side.

### Presentation Work

Implement role and assignment administration endpoints.

### Completion Criteria

- Permission codes are explicit and centrally defined.
- Roles contain permissions rather than being hardcoded into business endpoints.
- Multiple scoped assignments can coexist.
- Assignments cannot exceed the assigning administrator's delegation authority.
- Protected operations use server-side authorization evaluation.

## Phase 3 — Authorization Enforcement and Administration

### Objectives

Integrate Platform IAM with ASP.NET Core authorization.

### Work Items

1. Implement the Platform IAM authorization policy provider or equivalent policy registration mechanism.
2. Implement authorization handlers.
3. Implement permission-based authorization requirements.
4. Implement scope resolution.
5. Implement target-resource ownership validation.
6. Implement consistent forbidden and unauthorized responses.
7. Integrate authorization with Platform IAM Presentation endpoints.
8. Integrate authorization with other Control Plane modules through documented contracts.

### Enforcement Rules

- Authentication and authorization remain separate.
- Policies must not depend solely on JWT role claims.
- Tenant-scoped operations require Tenant scope validation.
- Academy-scoped operations require Academy ownership validation.
- Resource-scoped operations require resource-specific authorization.
- Cross-Academy operations are denied unless an explicit authorization model allows them.
- Authorization failures must not reveal unnecessary information about protected resources.

### Completion Criteria

- Platform IAM authorization is enforced consistently.
- Administrative endpoints cannot bypass permission checks.
- Scope validation is independent of client-supplied claims.
- Authorization decisions are observable and auditable without logging sensitive data.

## Phase 4 — Delegation and Privileged Administration

### Objectives

Control who may assign which roles and permissions.

### Work Items

1. Implement delegation records.
2. Implement delegation lifecycle.
3. Define assignable-role constraints.
4. Define maximum assignable scope.
5. Validate assignment operations against the caller's authority.
6. Prevent privilege escalation through role modification.
7. Protect changes to highly privileged roles.
8. Implement administrative visibility and filtering.

### Important Rule

An operator must not be able to grant another operator privileges that exceed the operator's own delegation authority.

Possessing a role-management permission does not automatically authorize unrestricted assignment of every role.

### Completion Criteria

- Delegation is explicit.
- Role assignment is scope-aware.
- Privilege escalation paths are restricted.
- Delegation changes are auditable.

## Phase 5 — Security Audit and Reliable Events

### Objectives

Establish reliable evidence of privileged operations.

### Work Items

1. Implement Platform IAM security-event records.
2. Define the shared audit writer contract.
3. Implement audit correlation identifiers.
4. Implement Platform IAM Outbox persistence.
5. Implement event publication.
6. Implement consumer idempotency conventions.
7. Implement retry and failure handling.
8. Define operational visibility for undelivered events.

### Required Event Categories

- Operator lifecycle.
- Authentication security.
- Role lifecycle.
- Permission changes.
- Role assignments.
- Delegation.
- Customer-data access.
- Emergency access.

### Completion Criteria

- Required security events are persisted reliably.
- Domain transitions and outbox records are committed atomically where they share the same database.
- Event publication can be retried safely.
- Duplicate event delivery does not duplicate business effects.

## Phase 6 — Tenancy and Control Plane Integration

### Objectives

Connect Platform IAM authorization to real Tenant and Academy records.

### Work Items

1. Implement Tenancy lookup contracts.
2. Resolve Tenant scopes.
3. Resolve Academy scopes.
4. Validate Academy-to-Tenant ownership.
5. Handle Tenant suspension and reactivation events.
6. Handle Academy suspension and reactivation events.
7. Invalidate affected authorization caches.
8. Prevent administrative actions against invalid lifecycle states.

### Completion Criteria

- Tenant and Academy scopes are validated against Tenancy.
- Platform IAM does not own or modify Tenant and Academy lifecycle.
- Lifecycle changes are reflected in authorization enforcement.
- Cross-Academy scope confusion is prevented.

## Phase 7 — Subscription and Provisioning Administration

### Objectives

Enable authorized platform administration of commercial and infrastructure operations.

### Subscription and Billing Work

1. Integrate the Subscription and Billing public contracts.
2. Define platform permissions for commercial administration.
3. Enforce Tenant-scoped authorization.
4. Support subscription visibility and authorized administrative commands.
5. Record operator actions.
6. Consume subscription lifecycle events.

### Provisioning Work

1. Integrate Provisioning contracts.
2. Define provisioning permissions.
3. Validate Tenant and Academy ownership.
4. Authorize provisioning requests and retries.
5. Track provisioning operation identifiers.
6. Consume provisioning lifecycle events.
7. Record privileged operation outcomes.

### Completion Criteria

- Platform Operators can perform only explicitly authorized commercial and provisioning operations.
- Subscription and Billing remains the source of truth for commercial state.
- Provisioning remains the source of truth for infrastructure operations.
- Platform IAM cannot directly modify either module's internal state.

## Phase 8 — Customer Data Access

### Objectives

Implement explicit, controlled, auditable access to customer academic data.

This phase must not begin merely because Platform IAM authentication and authorization are operational.

It requires the customer-data access boundary to be designed and enforced end to end.

### Domain Work

Implement:

- `CustomerDataAccessRequest`
- `CustomerDataAccessGrant`
- Approval records.
- Grant lifecycle.
- Purpose restrictions.
- Data-boundary restrictions.
- Expiration and revocation.

### Application Work

Implement:

- Request customer-data access.
- Review access request.
- Approve or reject access.
- Activate grant.
- Revoke grant.
- Validate grant use.
- Record access usage.

### Gateway Work

Implement:

- Trusted service authentication.
- Protected authorization context.
- Audience validation.
- Target Academy validation.
- Purpose validation.
- Operation validation.
- Expiration validation.
- Revocation enforcement.
- Replay protection where required.

### Academy Data Plane Work

Implement independent validation of the trusted access context at the receiving boundary.

The Academy must still enforce resource-level and data-isolation rules.

### Security Restriction

Ordinary Platform Operators must not receive direct Academy database credentials or unrestricted SQL access.

The gateway must expose approved application-level operations.

### Completion Criteria

- Customer-data grants are explicit and time-limited.
- Every access request is purpose-bound.
- The gateway enforces the approved data boundary.
- Academy-side enforcement is operational.
- Grant revocation is effective within the documented security guarantees.
- Access is auditable end to end.

## Phase 9 — Emergency Access

### Objectives

Provide a controlled mechanism for exceptional operational incidents.

### Work Items

1. Implement emergency access authorization.
2. Define eligible emergency scenarios.
3. Implement approval or emergency exception procedures.
4. Enforce strict target and operation boundaries.
5. Enforce short expiration.
6. Implement immediate revocation.
7. Record every emergency operation.
8. Require post-incident review.
9. Integrate with incident references.

### Completion Criteria

- Emergency access is separate from ordinary role assignments.
- Emergency access cannot become permanent authorization.
- Access is narrowly scoped and time-limited.
- Every use has an audit trail and review outcome.

## 6. Initial Permission Catalog Implementation

The authorization catalog is the source for initial permission identifiers.

The implementation must define permissions centrally rather than scattering string literals throughout handlers.

Initial permission groups include:

| Group | Responsibility |
|---|---|
| `platform.operators.*` | Operator administration |
| `platform.roles.*` | Role administration |
| `platform.permissions.*` | Permission catalog administration |
| `platform.authorization.*` | Assignments and delegation |
| `platform.tenants.*` | Tenant administration |
| `platform.academies.*` | Academy administration |
| `platform.subscriptions.*` | Commercial administration |
| `platform.provisioning.*` | Infrastructure administration |
| `platform.customer-data.*` | Customer-data access |
| `platform.security.*` | Security administration |
| `platform.emergency-access.*` | Emergency access |

The exact identifiers, descriptions, scope compatibility, and role mappings must follow:

`docs/06-security/platform-iam-authorization-catalog.md`

Permission groups are organizational categories, not permissions by themselves.

## 7. Recommended Implementation Order

The recommended implementation order is:

1. Module foundation.
2. Platform Operator identity.
3. Platform roles and permissions.
4. Scoped role assignments.
5. Authorization evaluator.
6. ASP.NET Core authorization integration.
7. Delegation.
8. Security audit and Outbox.
9. Tenancy integration.
10. Subscription administration.
11. Provisioning administration.
12. Customer-data access.
13. Emergency access.

The first usable Platform IAM milestone is reached after step 8, provided the core operator and authorization flows are complete.

Customer-data access and emergency access are later security-sensitive capabilities.

## 8. Explicitly Deferred Work

The initial implementation does not require:

- Independent Platform IAM microservice deployment.
- Separate Platform IAM API deployment.
- A distributed authorization service.
- A custom identity provider.
- Keycloak integration.
- Global Academy user identity.
- Direct cross-Academy database access.
- Arbitrary SQL-based support tooling.
- Automatic customer-data access for Platform Operators.
- Permanent emergency access.
- Complex multi-region authorization replication.
- Advanced policy-language engines.
- Automated AI-based authorization decisions.

These capabilities may be reconsidered only when concrete requirements justify them.

## 9. Engineering Deliverables

The implementation should produce:

- Platform IAM module projects.
- Domain aggregates and value objects.
- Application commands and queries.
- Authorization evaluator.
- Permission catalog.
- ASP.NET Core Identity integration.
- EF Core persistence and migrations.
- Platform IAM Presentation endpoints.
- Security audit integration.
- Outbox and event contracts.
- Tenancy integration.
- Subscription and Provisioning integration.
- Customer-data access gateway integration.
- Operational configuration and documentation.

## 10. Implementation Constraints

1. No direct cross-module database access.
2. No dependency on another module's Infrastructure project.
3. No credentials in Platform IAM domain entities.
4. No global `User.Role`.
5. No implicit customer-data access.
6. No authorization based solely on client-provided identifiers.
7. No cross-Academy access by default.
8. No unbounded role delegation.
9. No direct database access as a gateway fallback.
10. No unreviewed emergency access.
11. No distributed ACID transaction assumptions.
12. No premature decomposition into microservices.

## 11. Completion Definition

Platform IAM's initial implementation is considered complete when:

- Platform Operators can authenticate independently.
- Operator lifecycle is enforced.
- Roles and permissions are managed.
- Scoped assignments are supported.
- Delegation restrictions are enforced.
- Protected operations use server-side authorization.
- Security-relevant operations are auditable.
- Reliable integration events are available.
- Tenancy scope validation is integrated.
- Subscription and Provisioning operations use their owning module contracts.
- Customer-data access remains disabled until its dedicated gateway and Academy enforcement are complete.
- Emergency access remains disabled until its separate authorization and review controls are complete.

Completion of the initial Platform IAM implementation does not imply that every future security capability is enabled.

## 12. Related Documents

- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/07-api/platform-iam-api-contract.md`
- `docs/08-data/platform-iam-data-model.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
- `docs/04-architecture-decisions/ADR-0018-explicit-customer-data-access.md`

## 13. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM implementation plan |
