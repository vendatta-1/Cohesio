# Platform IAM — Architecture and Integration

**Document ID:** COH-ARCH-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Module:** Platform IAM  
**Bounded Context:** Platform Identity and Access Management  
**System:** Cohesio

---

## 1. Purpose

This document defines the technical architecture and integration boundaries of Platform IAM.

It describes:

- Platform identity storage and authentication.
- Authorization evaluation.
- Role and permission management.
- Scoped authorization.
- Delegation.
- Privileged customer-data access.
- Emergency access.
- Audit integration.
- Integration with Control Plane modules.

The architecture follows the Cohesio modular monolith approach and preserves independent identity contexts.

## 2. Architectural Position

Platform IAM is a Control Plane module.

It owns the identities and authorization state of Cohesio platform operators.

It is not a shared identity module for customer Tenant administrators or Academy users.

The three identity contexts remain independent:

| Identity context | Identity owner | Identity store |
|---|---|---|
| Platform IAM | Platform IAM | Control Plane |
| Tenant Administration IAM | Tenant Administration IAM | Control Plane |
| Academy IAM | Academy IAM | Individual Academy database |

The fact that Platform IAM and Tenant Administration IAM share the Control Plane database does not mean they share identity records, credentials, roles, or authorization policies.

## 3. Module Structure

Platform IAM follows the established module structure:

```text
PlatformIAM/
├── Domain/
├── Application/
├── Infrastructure/
└── Presentation/
```

### 3.1 Domain

Owns:

- PlatformOperator.
- PlatformRole.
- PlatformPermission.
- PlatformRoleAssignment.
- AuthorizationDelegation.
- CustomerDataAccessGrant.
- EmergencyAccessAuthorization.
- Domain invariants.
- Domain events.

The Domain project must not depend on ASP.NET Core Identity, EF Core, HTTP, or infrastructure-specific services.

### 3.2 Application

Owns:

- Operator management use cases.
- Role and permission management use cases.
- Role assignment and delegation workflows.
- Customer-data access request and approval workflows.
- Emergency access workflows.
- Platform IAM authorization contracts.
- Integration contracts and command validation.

Application orchestrates domain behavior and infrastructure-independent workflows.

### 3.3 Infrastructure

Owns:

- EF Core persistence.
- ASP.NET Core Identity integration.
- Platform IAM repositories.
- Security event publication.
- Audit infrastructure integration.
- External identity and security integrations where required.

Infrastructure implements contracts defined by Domain or Application.

### 3.4 Presentation

Owns:

- Platform IAM HTTP endpoints.
- Request and response contracts.
- Endpoint-level validation and metadata.
- Authentication endpoint composition where owned by Platform IAM.

The module exposes its endpoints to the API Host.

The API Host does not own Platform IAM business logic.

## 4. Identity Architecture

### 4.1 ASP.NET Core Identity

ASP.NET Core Identity is the initial authentication foundation for Platform IAM.

The Control Plane identity store must maintain a distinct Platform IAM identity population.

Platform identity accounts must not be confused with Tenant Administration accounts.

Recommended initial persistence concepts:

- PlatformIdentityUser.
- PlatformIdentityRole only if required by the authentication implementation.
- PlatformIdentityUserClaim where required.
- PlatformIdentityUserLogin where required.
- PlatformIdentityUserToken where required.
- Platform identity authentication and security metadata.

Platform authorization roles and permissions remain owned by Platform IAM domain concepts.

ASP.NET Core Identity roles must not become the source of truth for scoped platform authorization.

### 4.2 Platform Operator Association

PlatformOperator references its Platform Identity user.

The relationship is:

```text
PlatformOperator
    |
    | IdentityUserId
    v
PlatformIdentityUser
```

PlatformOperator owns operator lifecycle and platform-specific identity metadata.

ASP.NET Core Identity owns authentication mechanisms and credential storage.

### 4.3 Authentication Boundary

Platform authentication must establish a Platform identity context.

The authentication pipeline must distinguish the identity context using trusted server-side authentication configuration and validated identity information.

A valid Tenant Administration session must not automatically satisfy Platform IAM authentication.

An Academy token must not be accepted as a Platform identity.

Identity context must be established before platform authorization is evaluated.

### 4.4 Authentication Security

Initial requirements:

- Secure password hashing through ASP.NET Core Identity.
- MFA support.
- Account lockout.
- Secure recovery workflows.
- Session expiration.
- Session invalidation following suspension or deactivation.
- Reauthentication for high-risk operations.
- Security event recording.

Authentication secrets must never be stored in Platform IAM domain entities.

## 5. Authorization Architecture

### 5.1 Authorization Model

Platform IAM uses contextual, scoped RBAC.

Authorization requires the evaluation of:

1. Authenticated Platform Operator.
2. Operator lifecycle state.
3. Current role assignments.
4. Role lifecycle state.
5. Role permissions.
6. Assignment effective period.
7. Assignment scope.
8. Target resource ownership.
9. Applicable business policies.
10. Additional privileged access requirements.

A role name alone never establishes authorization.

### 5.2 Permission Evaluation

The Application layer exposes an authorization contract that other Control Plane modules can consume.

Conceptual contract:

```csharp
public interface IPlatformAuthorizationService
{
    Task<AuthorizationDecision> AuthorizeAsync(
        PlatformAuthorizationRequest request,
        CancellationToken cancellationToken);
}
```

The request identifies:

- Operator identifier.
- Permission code.
- Target resource type.
- Target resource identifier.
- Relevant scope information.
- Authorization purpose or context when required.

The decision should include:

- Allowed or denied.
- Reason code.
- Applicable assignment or grant reference where appropriate.
- Correlation identifier.

The response must not expose sensitive internal authorization data unnecessarily.

### 5.3 ASP.NET Core Authorization Integration

ASP.NET Core authorization policies and custom authorization handlers enforce endpoint-level and operation-level authorization.

Platform IAM provides the underlying authorization decision.

Other modules remain responsible for their own business invariants.

For example:

- Tenancy owns Tenant and Academy lifecycle rules.
- Subscription and Billing owns subscription business rules.
- Platform IAM decides whether the operator has permission to invoke an authorized administrative operation.

An authorization decision does not replace domain validation.

### 5.4 Resource Ownership Resolution

A scope identifier supplied by a client is not proof of ownership.

Before authorizing a resource-scoped operation, the system must resolve the actual resource and verify its relationship to the specified Tenant or Academy.

Where resource ownership cannot be established, authorization must fail closed.

### 5.5 Current Authorization State

The authoritative authorization state is stored server-side.

JWT claims may identify the authenticated operator and carry limited security context.

JWT role or permission claims must not be treated as the sole authority for sensitive operations.

Changes to assignments, operator state, role composition, and access grants must be reflected in authorization decisions.

Caching may be used only with explicit expiration and revocation-aware invalidation.

## 6. Authorization Scope Model

Initial scope types:

| Scope | Meaning |
|---|---|
| Platform | Platform-wide operation |
| Tenant | One specified Tenant |
| Academy | One specified Academy |
| Resource | One explicitly identified resource |

Scope evaluation must be hierarchical only where the permission explicitly allows descendant access.

For example:

- Tenant-scoped access may cover Academy metadata belonging to that Tenant when the permission defines this behavior.
- Academy-scoped access may cover only that Academy.
- Resource-scoped access may cover only the identified resource and permitted operations.

No scope implicitly grants unrelated permissions.

Branch scope may be introduced for platform operations if a real requirement emerges, but it is not part of the initial Platform IAM scope taxonomy.

## 7. Role Assignment and Delegation

### 7.1 Assignment Workflow

A role assignment workflow should:

1. Authenticate the acting Platform Operator.
2. Authorize the assignment operation.
3. Validate the target operator.
4. Validate the role.
5. Validate the requested scope.
6. Verify delegation authority.
7. Apply required approval policy.
8. Create the assignment.
9. Persist the change.
10. Publish the corresponding event.
11. Record the administrative audit event.

### 7.2 Delegation Enforcement

Delegation must be evaluated at assignment time.

The delegator must possess authority to assign the specified role and scope.

The system must prevent:

- Assigning a higher privilege than authorized.
- Expanding a scope beyond delegated boundaries.
- Assigning inactive roles.
- Using expired or revoked delegations.
- Circumventing approval requirements.

Delegation revocation must prevent future assignments through that delegation.

Existing assignments remain independently evaluated unless a separate revocation workflow is executed.

## 8. Privileged Customer Data Access Architecture

### 8.1 Separate Authorization Mechanism

Customer Data Access Grants are separate from Platform Role Assignments.

A support operator may possess:

```text
platform.support.cases.view
platform.customer-data-access.request
```

This does not grant permission to inspect Academy academic records.

A separate approved grant is required.

### 8.2 Request and Approval Flow

Conceptual workflow:

```mermaid
flowchart TD
    A[Platform Operator] --> B[Request Customer Data Access]
    B --> C[Validate Operator and Target]
    C --> D{Request Valid?}
    D -->|No| E[Reject Request]
    D -->|Yes| F[Apply Approval Policy]
    F --> G{Approved?}
    G -->|No| H[Reject Request]
    G -->|Yes| I[Create Approved Grant]
    I --> J[Wait for Effective Time]
    J --> K[Authorize Access at Point of Use]
    K --> L{Grant Valid?}
    L -->|No| M[Deny Access]
    L -->|Yes| N[Execute Permitted Operation]
    N --> O[Record Access Audit]
```

### 8.3 Enforcement Boundary

A grant is not sufficient merely because it exists in the Control Plane.

The actual access path must enforce the grant.

For Academy data access:

1. The Control Plane authenticates the Platform Operator.
2. Platform IAM evaluates the operator's platform permissions.
3. The Customer Data Access Grant is validated.
4. The target Academy and resource boundary are resolved.
5. The request is forwarded through an authorized internal access mechanism.
6. The Academy data-access boundary validates the grant context and permitted operation.
7. The operation is executed only within the approved boundary.
8. An audit record is generated.

The mechanism must not expose Academy database credentials to Platform Operators or allow arbitrary database queries.

### 8.4 Customer Data Access Gateway

A dedicated application-level gateway is the preferred initial architectural boundary for privileged customer-data access.

Conceptual contract:

```csharp
public interface ICustomerDataAccessGateway
{
    Task<CustomerDataAccessResult> ExecuteAsync(
        CustomerDataAccessCommand command,
        CancellationToken cancellationToken);
}
```

The command should identify:

- Grant identifier.
- Operator identifier.
- Tenant identifier.
- Academy identifier.
- Resource boundary.
- Requested operation.
- Correlation identifier.

The gateway must:

- Validate the grant at point of use.
- Validate the target Academy.
- Enforce allowed operations.
- Enforce resource boundaries.
- Avoid arbitrary database access.
- Record the access operation.
- Reject expired or revoked grants.
- Fail closed if authorization cannot be verified.

This is an application-level boundary, not permission to bypass module ownership or business rules.

### 8.5 Academy-Side Enforcement

The Academy Data Plane must not trust an arbitrary request simply because it originated from the Control Plane.

A trusted internal authorization context must be authenticated and validated.

The context must be bound to:

- The authorized Platform Operator.
- The Customer Data Access Grant.
- The target Academy.
- The permitted resource boundary.
- The permitted operations.
- The validity period.
- A unique request or correlation identifier.

The Academy boundary must reject:

- Missing authorization context.
- Invalid signatures or credentials.
- Incorrect Academy identifiers.
- Expired grants.
- Revoked grants.
- Unsupported operations.
- Resources outside the authorized boundary.

### 8.6 No Direct Database Access

Platform Operators must not receive direct customer Academy database credentials.

The system must not implement ordinary support access through unrestricted SQL consoles or arbitrary database browsing.

Database-level emergency recovery remains a separate infrastructure procedure with stronger controls and independent audit.

## 9. Emergency Access Architecture

Emergency access is a separate authorization path.

It must not be implemented as a permanent administrator role or a hidden authorization bypass.

### 9.1 Activation

The emergency access workflow:

1. Authenticates the requesting operator.
2. Validates eligibility for emergency access.
3. Requires an incident reference and justification.
4. Defines a minimal target boundary.
5. Applies the emergency approval policy.
6. Creates a time-limited authorization.
7. Activates access through the controlled access gateway.
8. Records activation and every relevant operation.

### 9.2 Emergency Enforcement

Emergency authorization must use the same enforcement boundary as ordinary customer-data access.

The emergency flag alone must never bypass Academy-side validation.

The gateway must distinguish ordinary grants from emergency authorizations and apply the corresponding policy.

### 9.3 Post-Event Review

After expiration or revocation:

- A review record must be created.
- Relevant audit records must be correlated.
- An independent reviewer must assess the access when required.
- Policy violations must be escalated.
- Corrective actions must be recorded.

## 10. Audit Integration

Platform IAM owns the meaning of its security events.

The platform audit infrastructure owns durable audit storage and audit-query capabilities.

### 10.1 Events

Examples:

- PlatformOperatorActivated.
- PlatformOperatorSuspended.
- PlatformRoleAssignmentCreated.
- PlatformRoleAssignmentRevoked.
- AuthorizationDelegationRevoked.
- CustomerDataAccessApproved.
- CustomerDataAccessUsed.
- CustomerDataAccessRevoked.
- EmergencyAccessActivated.
- EmergencyAccessReviewed.

### 10.2 Audit Record

An audit record should include:

- Event identifier.
- Actor identity.
- Identity context.
- Action.
- Target resource.
- Relevant authorization reference.
- Timestamp.
- Outcome.
- Correlation identifier.
- Source context where available.

Audit records must not contain:

- Passwords.
- MFA secrets.
- Access tokens.
- Refresh tokens.
- Recovery codes.
- Unnecessary customer academic content.

### 10.3 Reliability

Security-sensitive state changes and their corresponding event publication must use reliable persistence patterns.

Where publication crosses module or database boundaries, an outbox-based integration pattern should be used.

Audit failures must not silently convert a failed security-sensitive operation into an apparently successful one.

The exact transactional audit strategy will be defined in the engineering and operations design.

## 11. Integration with Other Modules

| Module | Integration |
|---|---|
| Tenant Administration IAM | Independent identity context; no credential or role sharing |
| Tenancy | Validates Tenant, Academy, domain, and lifecycle references |
| Subscription and Billing | Authorizes platform commercial administration operations |
| Platform Audit | Receives security and administrative events |
| Platform Administration | Consumes platform authorization decisions |
| Support | Requests controlled customer-data access |
| Academy IAM | Remains the authority for Academy user authentication and authorization |
| Academy Business Modules | Enforce their own business invariants when explicitly authorized customer-data access is exercised |

Platform IAM must not directly manipulate another module's owned entities.

## 12. Database and Persistence Boundaries

Platform IAM uses the Control Plane database.

Its persistence model may include:

- Platform Operators.
- Platform Roles.
- Platform Permissions.
- Platform Role Permissions.
- Platform Role Assignments.
- Authorization Delegations.
- Customer Data Access Grants.
- Emergency Access Authorizations.
- Approval records or references.
- ASP.NET Core Identity tables for Platform identity accounts.

Identity account tables must remain logically separated from Tenant Administration identity tables.

The initial deployment may use the same physical Control Plane database while preserving independent entity ownership, configurations, and access boundaries.

Audit infrastructure may use a separate persistence boundary according to the platform-wide audit architecture.

Platform IAM must never store Academy credentials or customer academic records.

## 13. Security and Threat Considerations

| Threat | Architectural Control |
|---|---|
| Tenant administrator impersonates Platform Operator | Independent authentication context |
| Academy token accepted by Control Plane | Explicit identity-context validation |
| Privilege escalation | Scoped assignments and delegation enforcement |
| Stale JWT permissions | Server-side authorization state |
| Support operator reads customer grades | Explicit Customer Data Access Grant |
| Grant replay | Grant validity checks and request binding |
| Access to another Academy | Academy-bound authorization context |
| Expired grant reused | Point-of-use expiration enforcement |
| Revoked grant reused | Revocation-aware validation |
| Arbitrary database access | Application-level gateway |
| Emergency access abuse | Narrow scope, short duration, audit, independent review |
| Audit tampering | Protected audit storage and restricted access |
| Concurrent privilege changes | Concurrency control and current-state validation |

## 14. Initial Implementation Decisions

The initial implementation shall:

1. Use ASP.NET Core Identity for Platform Operator authentication.
2. Keep Platform IAM identities separate from Tenant Administration IAM.
3. Keep Platform role and permission models independent of Identity roles.
4. Use scoped RBAC and explicit delegation.
5. Evaluate sensitive authorization using current server-side state.
6. Use ASP.NET Core authorization policies and custom handlers.
7. Treat Customer Data Access Grants as a separate authorization mechanism.
8. Use an application-level gateway for privileged customer-data access.
9. Never expose Academy database credentials to Platform Operators.
10. Use a separate emergency authorization workflow.
11. Publish security-relevant events reliably.
12. Preserve immutable or tamper-evident audit history through platform audit infrastructure.

## 15. Deferred Capabilities

The following are not required for the initial implementation:

- External enterprise identity federation for platform operators.
- Hardware security key enforcement.
- Dedicated privileged access management infrastructure.
- Automated customer approval portal for every support-access category.
- Cross-Academy data warehouse access.
- Independent Platform IAM deployment.
- Advanced risk-based authorization.
- Automated anomaly detection and adaptive access policies.

These may be introduced when justified by operational and security requirements.

## 16. Open Architecture Decisions

1. Whether Platform IAM authentication uses a separate API host or a distinct authentication scheme within the Control Plane host.
2. Exact trusted internal authentication mechanism between Control Plane and Academy Data Plane.
3. Whether the Customer Data Access Gateway is implemented as part of Platform IAM or a separate Platform Security module.
4. Whether audit storage is a dedicated module or a shared platform infrastructure capability.
5. How immediate grant revocation is propagated to Academy-side enforcement.
6. Whether a dedicated privileged session mechanism is required.
7. Exact transactional guarantees for security event and audit persistence.

## 17. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM architecture |
