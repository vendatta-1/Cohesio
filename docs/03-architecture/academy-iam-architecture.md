# Academy IAM — Architecture and Technical Design

**Document ID:** COH-ARCH-ACADEMY-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Academy Identity and Access Management  
**System:** Cohesio  
**Data Plane:** Academy Database

---

## 1. Purpose

This document defines the technical architecture of Academy Identity and Access Management.

It translates the Academy IAM domain model into application components, persistence boundaries, authentication mechanisms, authorization evaluation, and integration contracts.

The architecture must preserve independent Academy identity stores while allowing the initial Cohesio platform to operate through a shared application codebase and runtime.

## 2. Architectural Decisions

Academy IAM follows these principles:

1. Each Academy owns an independent Identity population.
2. Each Academy owns its credentials and authentication state.
3. Each Academy owns its memberships, roles, permissions, and role assignments.
4. ASP.NET Core Identity provides the authentication identity infrastructure.
5. Domain and application rules remain independent of ASP.NET Core Identity types.
6. Trusted Academy resolution happens before Academy-specific operations.
7. Authorization uses server-side authoritative state.
8. Platform IAM and Tenant Administration IAM remain separate.
9. People owns Person and specialized profiles.
10. Business modules own their resource-level policies.
11. Cross-Academy access is denied by default.
12. One API Host composes module endpoints initially.
13. Module contracts prevent direct cross-module persistence access.
14. Reliable integration uses Outbox/Inbox and idempotent processing.

## 3. Deployment and Runtime Context

### 3.1 Shared Application Runtime

The initial deployment uses a shared Cohesio application runtime.

It does not require a separate process or deployment for every Academy.

The runtime contains:

- API Host.
- Academy IAM module.
- Other Academy modules.
- Academy context resolution.
- Database connection resolution.
- Authentication and authorization infrastructure.
- Background processing.
- Integration infrastructure.

### 3.2 Academy Database Isolation

Each Academy has its own database.

Academy IAM persists its records within that Academy database.

```text
                    Cohesio API Host
                           |
                    Trusted Academy
                       Resolution
                           |
              +------------+------------+
              |            |            |
           Academy A    Academy B    Academy C
              |            |            |
          Database A  Database B  Database C
              |            |            |
          IAM Store A IAM Store B IAM Store C
              |            |            |
          Local Roles  Local Roles  Local Roles
          Local Users  Local Users  Local Users
```

No Academy IAM query may use another Academy's Identity persistence.

### 3.3 Academy Database Resolution

The runtime resolves the Academy's database connection through trusted infrastructure.

The connection resolver must:

- Use authoritative Academy registration metadata.
- Validate that the Academy is operational.
- Retrieve the approved database registration.
- Protect connection secrets.
- Avoid accepting arbitrary connection strings from clients.
- Avoid exposing database credentials to application users.
- Support independent connection pools and database lifecycle management.

## 4. Module Structure

Academy IAM follows the module-owned architecture defined by ADR-0001.

```text
src/
  Modules/
    AcademyIAM/
      AcademyIAM.Domain/
      AcademyIAM.Application/
      AcademyIAM.Infrastructure/
      AcademyIAM.Presentation/
```

### 4.1 AcademyIAM.Domain

Owns:

- AcademyAccount domain representation.
- AcademyMembership.
- AcademyRole.
- AcademyPermission.
- AcademyRoleAssignment.
- AcademyAuthorizationDelegation.
- AcademyInvitation.
- AcademySecurityPolicy.
- Domain events.
- Domain invariants.
- Domain exceptions.
- Value objects.
- Domain policies.

Must not reference:

- ASP.NET Core Identity.
- Entity Framework Core.
- HTTP.
- API Host.
- Other module implementations.
- Infrastructure-specific persistence.

### 4.2 AcademyIAM.Application

Owns:

- Commands and queries.
- Application handlers.
- Validation.
- Authorization orchestration.
- Application contracts.
- Integration interfaces.
- DTOs.
- Transaction coordination.
- Idempotency handling.
- Outbox coordination.
- Use-case-specific policies.

Application depends on Domain.

It must not depend on Infrastructure or Presentation.

### 4.3 AcademyIAM.Infrastructure

Owns:

- Academy-specific Identity integration.
- Identity persistence configuration.
- Entity Framework Core configurations.
- Repository implementations where justified.
- Database migrations.
- Session and token persistence adapters.
- Notification adapters.
- Outbox and Inbox implementations.
- Audit persistence adapters.
- Cache implementations.
- Database connection integration.

Infrastructure implements Application contracts.

### 4.4 AcademyIAM.Presentation

Owns:

- Academy IAM HTTP endpoints.
- Request and response contracts.
- HTTP-specific validation.
- Endpoint authorization metadata.
- OpenAPI metadata.
- HTTP error mapping.

Presentation depends on Application.

It must not directly access another module's DbContext or repositories.

### 4.5 API Host

The API Host owns:

- Application startup.
- Middleware pipeline.
- Academy resolution middleware.
- Authentication scheme registration.
- Shared exception handling.
- Rate limiting.
- Dependency composition.
- Endpoint composition.
- Health checks.
- Runtime configuration.

The API Host does not own Academy IAM business rules.

## 5. ASP.NET Core Identity Integration

### 5.1 Identity Persistence

Each Academy database contains its own Identity persistence.

The infrastructure layer configures Academy-specific Identity services and stores.

Conceptually:

```text
Academy Database
    |
    +-- Identity Users
    +-- Identity Roles
    +-- Identity User Roles
    +-- Identity Claims
    +-- Identity Logins
    +-- Identity Tokens
    |
    +-- Academy IAM Domain Persistence
        +-- Academy Accounts
        +-- Academy Memberships
        +-- Academy Roles
        +-- Academy Permissions
        +-- Academy Role Assignments
        +-- Academy Delegations
        +-- Academy Invitations
        +-- Academy Security Policies
```

The final schema must avoid storing the same authoritative state in two conflicting places.

### 5.2 Identity User Adapter

An Academy-specific Identity user represents the local authentication principal.

The domain-facing AcademyAccount remains independent of IdentityUser.

An infrastructure adapter maps between them.

The adapter must not expose password hashes or Identity security material to the domain model.

### 5.3 Identity Configuration

The following are Academy-specific:

- Identity user store.
- Password policy configuration.
- Lockout configuration.
- Email confirmation configuration.
- MFA configuration.
- Token providers.
- Security stamp behavior.
- User and role managers.
- Authentication persistence.

### 5.4 Password and Credential Ownership

Only Academy-local Identity infrastructure may manage credentials.

Credentials must never be:

- Copied into the Control Plane.
- Shared between Academies.
- Exposed through People.
- Included in AcademyUserDirectory.
- Included in ordinary logs.
- Returned through account management APIs.

## 6. Academy Context Resolution

### 6.1 Requirement

Every Academy IAM request must execute within a trusted Academy context.

The requested host or Academy identifier is a lookup input, not an authorization decision.

### 6.2 Resolution Flow

```mermaid id="1k4tcz"
flowchart TD
    A[Incoming HTTP Request] --> B[Resolve Host and Trusted Routing Data]
    B --> C[Lookup Academy Registration]
    C --> D{Academy Exists?}
    D -->|No| E[Reject Request]
    D -->|Yes| F{Academy Operational?}
    F -->|No| G[Reject or Restrict Request]
    F -->|Yes| H[Resolve Academy Database]
    H --> I[Create Trusted Academy Context]
    I --> J[Resolve Academy Authentication]
    J --> K[Execute Endpoint]
```

### 6.3 Trusted Academy Context

The context must contain at minimum:

- AcademyId.
- TenantId where required for routing and administrative context.
- Verified domain or routing identity.
- Academy lifecycle state.
- Database registration identifier.
- Correlation identifier.

Sensitive connection details must remain within infrastructure.

### 6.4 Context Validation

The system must reject:

- Unknown Academy identifiers.
- Unverified domains.
- Suspended Academies where normal operations are prohibited.
- Database registration mismatches.
- Cross-Academy resource identifiers.
- Client-supplied connection details.

### 6.5 Context Immutability

Once established for a request, Academy context must not be changed by endpoint input or client-controlled claims.

Background jobs must carry explicit, validated Academy identifiers and resolve the correct database before execution.

## 7. Authentication Architecture

### 7.1 Authentication Scheme

Academy IAM has an independent authentication scheme from:

- Platform IAM.
- Tenant Administration IAM.

The host may register multiple authentication schemes, but each scheme must have an explicit identity context and validation rules.

### 7.2 Authentication Flow

1. Resolve trusted Academy context.
2. Resolve Academy-local Identity store.
3. Validate supplied credentials.
4. Verify account state.
5. Verify membership state.
6. Apply MFA requirements.
7. Issue an Academy-scoped authentication result.
8. Establish session metadata.
9. Record relevant security events.

### 7.3 Token Requirements

Tokens must:

- Identify the correct authentication context.
- Carry the intended Academy identifier.
- Have explicit issuer, audience, and expiration.
- Use secure signing and validation.
- Avoid unnecessary personal data.
- Avoid treating role claims as permanently authoritative.
- Be rejected when used in another Academy context.

### 7.4 Session Revocation

Security-sensitive changes must invalidate applicable sessions.

Examples:

- Account suspension.
- Account deactivation.
- Membership suspension or revocation.
- Password reset.
- MFA security changes.
- Administrative session revocation.

The architecture must define a bounded revocation consistency model.

A valid signature alone does not prove that an account remains authorized.

## 8. Authorization Architecture

### 8.1 Authorization Model

Academy IAM uses scoped RBAC.

Roles contain explicit permissions.

Role assignments specify:

- Academy account.
- Role.
- Scope type.
- Scope identifier.
- Effective period.
- Lifecycle.
- Assigning authority.

### 8.2 Authorization Pipeline

```mermaid id="gsc4rt"
flowchart TD
    A[Incoming Protected Request] --> B[Trusted Academy Context]
    B --> C[Authenticated Academy Account]
    C --> D[Validate Account State]
    D --> E[Validate Membership]
    E --> F[Resolve Permission]
    F --> G[Resolve Active Assignments]
    G --> H[Validate Scope and Effective Period]
    H --> I[Evaluate Module Business Policy]
    I --> J{Authorized?}
    J -->|Yes| K[Execute Operation]
    J -->|No| L[Reject and Audit]
```

### 8.3 Authorization Components

The initial implementation uses:

- ASP.NET Core authorization policies.
- Custom authorization requirements.
- Custom authorization handlers.
- Academy authorization application services.
- Module-owned resource policy contracts.

Authorization handlers must obtain authoritative state through application interfaces.

They must not directly query arbitrary module DbContexts.

### 8.4 Permission Evaluation

The authorization service evaluates:

1. Trusted Academy context.
2. Account eligibility.
3. Membership eligibility.
4. Role assignment status.
5. Effective dates.
6. Role permission composition.
7. Scope compatibility.
8. Resource ownership.
9. Business-module authorization policies.

A request is denied if required authoritative data cannot be established.

### 8.5 Scope Evaluation

**Academy scope**

Grants authority within the Academy according to the role's permissions.

**Branch scope**

Grants authority only within the specified Branch.

**Resource scope**

Grants authority only over an explicitly supported resource.

The relevant business module remains authoritative for resource ownership and business constraints.

### 8.6 Delegation

Role assignment operations must validate delegation.

The application service must verify:

- Assigning account eligibility.
- Permission to assign the requested role.
- Allowed scope.
- Delegation lifecycle.
- Delegation effective period.
- Protected ownership restrictions.

Client-supplied role or scope values must never be trusted without server validation.

## 9. Authorization Caching

Caching may be used to reduce database reads.

However:

- The database remains authoritative.
- Cache keys must include AcademyId.
- Cache keys must include account and scope identity.
- Cache entries must have bounded lifetime.
- Account suspension and deactivation invalidate applicable entries.
- Membership changes invalidate applicable entries.
- Role permission changes invalidate affected authorization decisions.
- Assignment revocation invalidates affected decisions.
- Delegation revocation invalidates applicable administrative decisions.
- Cache failure must fail closed for sensitive authorization operations.

Revocation-sensitive operations may require an authoritative lookup rather than relying on cached permissions.

## 10. Student Registration Architecture

### 10.1 Registration Policy

Academy IAM evaluates AcademySecurityPolicy registration settings.

Registration policy may support:

- Disabled.
- EnabledWithEmailVerification.
- EnabledWithAdministrativeApproval.
- EnabledWithBoth.

The initial release should implement the minimum policy variants justified by the SRS and defer unnecessary configuration complexity.

### 10.2 Registration Workflow

1. Resolve Academy.
2. Check Academy lifecycle.
3. Evaluate registration policy.
4. Validate registration request.
5. Apply anti-enumeration controls.
6. Create Academy-local Identity account.
7. Create AcademyAccount.
8. Create membership in the appropriate state.
9. Complete verification or approval.
10. Activate account and membership.
11. Assign Student through server-controlled policy.
12. Invoke People integration.
13. Publish reliable events.
14. Record audit events.

### 10.3 Security Constraints

- The client cannot select privileged roles.
- Registration cannot create Instructor or Administrator assignments.
- Email enumeration must be prevented.
- Duplicate requests must be idempotent.
- Failed People integration must be recoverable.

## 11. Instructor Invitation Architecture

### 11.1 Invitation Workflow

1. Resolve Academy context.
2. Authenticate inviter.
3. Validate membership and permission.
4. Validate delegation and scope.
5. Validate requested Instructor role.
6. Create invitation.
7. Persist invitation and outbox event.
8. Request notification delivery.
9. Accept invitation using secure verification.
10. Resolve existing local account.
11. Create a new account only when necessary.
12. Preserve existing credentials and roles.
13. Create or activate membership.
14. Create Instructor assignment.
15. Invoke People profile and association contracts.
16. Record audit events.

### 11.2 Existing Account Resolution

The lookup must be Academy-local.

If an existing account is found:

- The user must prove account ownership.
- Existing credentials remain unchanged.
- Existing Student role remains unless separately revoked.
- Instructor role is added independently.
- Existing Person association is reused where valid.
- Duplicate Person creation is prevented.

If an account exists in another Academy, it is not considered a local account.

### 11.3 Invitation Security

- Tokens are random, cryptographically secure, and single-use.
- Only token hashes are stored.
- Acceptance checks expiry and revocation.
- Inviter authority is revalidated.
- Requested roles and scopes are revalidated.
- Acceptance is idempotent.
- Existing credentials cannot be replaced implicitly.

## 12. People Integration Architecture

### 12.1 Contract Boundary

Academy IAM does not directly access People persistence.

It uses explicit application integration contracts.

Conceptual contracts:

```csharp
public interface IPersonAccountAssociation
{
    Task<AssociationResult> AssociateAsync(
        AssociatePersonAccountRequest request,
        CancellationToken cancellationToken);
}

public interface IPersonProfileWorkflow
{
    Task<ProfileWorkflowResult> EnsureInstructorProfileAsync(
        EnsureInstructorProfileRequest request,
        CancellationToken cancellationToken);

    Task<ProfileWorkflowResult> EnsureStudentProfileAsync(
        EnsureStudentProfileRequest request,
        CancellationToken cancellationToken);
}
```

These signatures are conceptual contracts. Final names and result types belong to the implementation milestone.

### 12.2 Ownership Rules

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- PersonAccountLink.

Academy IAM owns:

- AcademyAccount.
- Credentials.
- Membership.
- Roles.
- Assignments.

### 12.3 Failure Handling

If People integration fails:

- Do not create a false local association.
- Preserve the committed identity state if the workflow permits.
- Persist a reliable retry request.
- Record correlation identifiers.
- Reconcile incomplete associations.
- Avoid duplicate profiles on retry.

## 13. Tenancy Integration

Academy IAM requires:

- Trusted Academy resolution.
- Academy lifecycle status.
- Academy-to-Tenant ownership metadata where necessary.
- Branch ownership validation.
- Academy provisioning readiness.

Tenancy remains authoritative for Academy and Branch identity.

Academy IAM must not modify Tenancy-owned records directly.

## 14. Control Plane Directory Projection

The Control Plane may maintain an AcademyUserDirectory projection.

Academy IAM is the source of truth.

The projection may contain approved fields such as:

- AcademyId.
- AcademyAccountId.
- Approved display identifier.
- Account status.
- Membership status.
- Role summary where explicitly approved.
- CreatedAt.
- LastUpdatedAt.

The projection must not contain:

- Password hashes.
- MFA secrets.
- Recovery codes.
- Refresh tokens.
- Session secrets.
- Authentication tokens.
- Private credential material.

The projection is not used for authentication or authorization.

Directory updates use reliable asynchronous integration.

Projection failures must not invalidate local account operations.

## 15. Notification Integration

Notification handles delivery.

Academy IAM owns invitation and verification business state.

Integration responsibilities:

- Invitation creation.
- Verification notification request.
- Recovery notification request.
- Delivery retry.
- Delivery outcome correlation.

Notification infrastructure must not receive raw credentials or unnecessary sensitive identity information.

## 16. Audit Integration

Academy IAM must record security-sensitive operations.

The audit integration must support:

- Actor identity.
- Target identity.
- Academy context.
- Operation.
- Timestamp.
- Correlation identifier.
- Outcome.
- Relevant reason.

Audit failure must not silently erase evidence of a privileged operation.

Critical audit events must be persisted reliably with the operation or through an equivalent durable mechanism.

## 17. Database and Transaction Architecture

### 17.1 Local Transactions

Operations entirely within Academy IAM should use local database transactions.

Examples:

- Role assignment and its audit/outbox event.
- Invitation state transition and its outbox event.
- Membership lifecycle and related domain events.

### 17.2 Cross-Module Operations

Do not assume distributed ACID transactions.

Use:

- Outbox.
- Inbox.
- Idempotency.
- Retry.
- Reconciliation.
- Explicit workflow state.

### 17.3 Database Access

Each Academy database connection is resolved from trusted infrastructure.

No module may open arbitrary Academy connections using client-provided identifiers.

No direct SQL joins across Academy databases are permitted.

## 18. Background Processing

Background workers must process Academy IAM operations with explicit Academy context.

Responsibilities include:

- Invitation expiration.
- Role assignment expiration.
- Delegation expiration.
- Session cleanup.
- Outbox publication.
- Inbox processing.
- Directory projection delivery.
- Failed workflow retry.
- Reconciliation.

A background worker must resolve the correct Academy database for each operation.

Expired authorization must be denied synchronously during authorization evaluation, regardless of background job delay.

## 19. Failure Handling

### Academy Resolution Failure

Reject the request.

Do not fall back to another Academy database.

### Database Resolution Failure

Reject the request and report an operational failure.

Do not use a cached connection string supplied by a client.

### Identity Store Failure

Fail authentication safely.

### Authorization Store Failure

Deny sensitive protected operations.

### Notification Failure

Retain invitation state and retry safely.

### People Integration Failure

Retain workflow state and reconcile.

### Control Plane Projection Failure

Keep local Academy operations independent and retry projection delivery.

### Outbox or Inbox Failure

Preserve durable messages and make failures observable.

## 20. Observability

Logs and telemetry should include:

- AcademyId.
- CorrelationId.
- TraceId.
- Operation name.
- Outcome.
- Failure category.
- Relevant duration.
- Module identity.

Never log:

- Passwords.
- Password hashes.
- Raw invitation tokens.
- Refresh tokens.
- MFA secrets.
- Recovery codes.
- Full sensitive authentication payloads.

Metrics should cover:

- Authentication success and failure.
- Authorization denial.
- Invitation delivery and acceptance.
- Account activation.
- Membership suspension.
- Role assignment and revocation.
- Session revocation.
- Outbox backlog.
- Integration retry count.
- Directory projection lag.
- Academy database resolution failures.

## 21. Testing Architecture Requirements

The architecture must support independent testing of:

- Domain invariants.
- Application use cases.
- Identity infrastructure.
- Academy context resolution.
- Authorization handlers.
- Scope validation.
- Cross-Academy isolation.
- Invitation workflows.
- People integration.
- Outbox and Inbox reliability.
- Database migration and provisioning.
- Session revocation.

Integration tests must use a real relational database provider for persistence-sensitive behavior.

Architecture tests must prevent forbidden module dependencies.

## 22. Architectural Constraints

The following are prohibited:

1. One shared Identity user store across Academies.
2. Direct Academy database access using client-supplied connection information.
3. Cross-Academy SQL joins.
4. People storing passwords or credentials.
5. Control Plane directory projection acting as identity authority.
6. Tenant IAM authenticating Academy users.
7. Platform IAM authenticating Academy users.
8. Business modules directly modifying Academy IAM tables.
9. Client-controlled role assignment.
10. Authorization based only on token role claims.
11. Implicit Branch scope inheritance without explicit policy.
12. Cross-module direct DbContext access.
13. Cross-Academy account association.
14. Invitation acceptance that overwrites existing credentials.
15. Distributed ACID transaction assumptions.

## 23. Future Evolution

The architecture should permit:

- Dedicated Academy deployments.
- Independent Academy database servers.
- External identity providers.
- Advanced MFA and passkeys.
- Custom Academy security policies.
- More advanced session management.
- Dedicated identity infrastructure where justified.

These capabilities must not compromise the current independent Academy identity boundary.

---

**End of Document**
