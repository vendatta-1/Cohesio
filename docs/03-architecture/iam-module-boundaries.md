# IAM Module Boundaries

## 1. Purpose

This document defines the architectural boundaries of Identity and Access Management in Cohesio and its integration with Tenancy and the Academy Data Plane.

## 2. Architectural Decision

Cohesio contains two independent IAM modules:

1. Platform.Identity
2. Academy.Identity

They may reuse implementation components and ASP.NET Core Identity, but they must not share identity stores, credentials, sessions, or authorization contexts.

## 3. Platform.Identity

### Ownership

- Platform operator accounts.
- Platform credentials and authentication.
- Platform roles and permissions.
- Platform sessions.
- Privileged access policies.
- Platform identity auditing.

### Data ownership

Platform.Identity owns its identity data in the Control Plane database.

### Presentation

Platform.Identity owns its HTTP endpoints for platform authentication and identity administration.

These endpoints are composed into the platform administration API host.

## 4. Academy.Identity

### Ownership

- Academy-local user accounts.
- Credentials and authentication.
- Academy roles and permissions.
- Invitations and account activation.
- Password recovery.
- MFA configuration.
- Academy sessions.
- Academy identity auditing.

### Data ownership

Each Academy has its own Academy.Identity data in its dedicated Academy database.

The module operates within the resolved Academy context. It must never query another Academy's identity store to authenticate or authorize a user.

### Presentation

Academy.Identity owns the HTTP endpoints for Academy authentication and identity management.

These endpoints are composed into the shared Academy API host.

The Academy context must be resolved and validated before any Academy identity operation.

## 5. Relationship with Tenancy

Tenancy owns:

- Tenant registration.
- Academy registration.
- Academy status and lifecycle.
- Academy domain registration and verification.
- Academy database registration and provisioning metadata.
- Mapping between an Academy and its operational database.

Tenancy is responsible for providing trusted Academy context to the application.

Academy.Identity consumes that context to select the correct Academy identity store.

Tenancy does not own Academy credentials, passwords, roles, or permissions.

An Academy being successfully resolved does not mean that the requesting user is authenticated or authorized.

## 6. Request Flow

An Academy authentication request follows this conceptual flow:

1. Receive the request.
2. Resolve the Academy using its verified domain and trusted server-side metadata.
3. Validate that the Academy is available for the requested operation.
4. Establish the Academy execution context.
5. Resolve that Academy's database.
6. Authenticate against that Academy's identity store.
7. Issue a session or token scoped to that Academy.
8. Apply Academy authorization policies to subsequent requests.

Authentication must not fall back to another Academy.

Platform authentication follows a separate flow using Platform.Identity and the Control Plane identity store.

## 7. Authorization Boundaries

- Platform.Identity authorizes platform-level operations.
- Academy.Identity authorizes Academy-local operations.
- Platform roles must not be interpreted as Academy roles.
- Academy roles must not be interpreted as platform roles.
- A platform session must not automatically authenticate a user in an Academy.
- An Academy session must not authenticate a user in another Academy.
- Business modules own their resource-level authorization requirements and expose the necessary policies or contracts.

## 8. Shared Implementation

Shared technical components may provide:

- Identity configuration helpers.
- Password policy configuration.
- Token and claims utilities.
- Authentication abstractions.
- Security event contracts.
- Common validation and error handling.

Shared components must not introduce:

- A global Academy user store.
- Shared Academy credentials.
- Cross-Academy session validation.
- Implicit role or permission synchronization.
- A shared authorization context.

Each IAM module remains responsible for its own configuration, persistence, and security policies.

## 9. Academy User Directory Integration

Academy.Identity is the source of truth for local user accounts.

When Academy user information must be projected into the Control Plane, it publishes integration events through the established reliable integration mechanism.

The central Academy User Directory consumes those events asynchronously.

The projection:

- Uses (AcademyId, AcademyUserId) as its identity.
- Is not an authentication source.
- Is not an authorization source.
- Contains only approved operational and statistical fields.
- Does not contain authentication secrets.

Projection failures must not invalidate Academy-local identity operations.

## 10. Dependency Rules

- Platform.Identity may depend on shared BuildingBlocks.
- Academy.Identity may depend on shared BuildingBlocks.
- Academy.Identity consumes the trusted Academy execution context provided by the application infrastructure.
- Tenancy does not depend on Academy.Identity.
- Business modules must not access IAM persistence directly.
- No module may query another module's internal tables.
- Cross-module communication must use explicit contracts.

## 11. Initial Deployment Model

The initial deployment uses shared application runtime infrastructure.

- Platform.Identity endpoints are composed into the platform administration API host.
- Academy.Identity endpoints are composed into the shared Academy API host.
- Academy identity persistence remains isolated per Academy database.
- Platform identity persistence remains in the Control Plane database.

Separate deployment of these modules is not required initially.

## 12. Implementation Constraints

The initial identity implementation direction is ASP.NET Core Identity.

Platform.Identity and Academy.Identity must have independent Identity configurations and persistence registrations.

The implementation must preserve the data and security boundaries even if both modules run in the same process.
