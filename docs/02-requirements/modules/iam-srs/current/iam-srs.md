# Identity and Access Management — Software Requirements Specification

| Field | Value |
|---|---|
| Document ID | COH-SRS-IAM |
| Version | 0.1 |
| Status | Draft |
| Date | 2026-12-11 |
| Module | Identity and Access Management |
| Product | Cohesio |

## 1. Purpose

This document defines the identity and access management requirements for Cohesio.

Cohesio operates as a multi-tenant SaaS platform in which every Academy has an independent identity environment. The platform also maintains a separate identity environment for Cohesio employees and operators.

The objective is to provide independent authentication, authorization, account lifecycle management, and security controls without creating a shared global identity for Academy users.

## 2. Scope

This specification covers:

- Platform identity and access management.
- Academy-local identity and access management.
- Authentication and session management.
- Account lifecycle and recovery.
- Roles and permissions.
- Invitations and account provisioning.
- Multi-factor authentication.
- Privileged platform access.
- Academy user directory projections.
- Identity-related auditing and security events.

This specification does not define the complete authorization model for every business module. Modules will define their own resource-level and business-specific authorization requirements.

## 3. Identity Architecture

Cohesio maintains two separate identity contexts:

### 3.1 Platform Identity Context

The Platform Identity Context serves Cohesio employees and authorized platform operators.

It is owned by the Control Plane and uses the central platform database.

Its responsibilities include:

- Platform operator accounts.
- Platform-level roles and permissions.
- Platform authentication and sessions.
- Privileged access management.
- Platform account lifecycle.
- Platform security auditing.

Platform identities are not Academy identities.

### 3.2 Academy Identity Context

Every Academy has its own independent identity environment.

It is stored in that Academy's dedicated database.

Its responsibilities include:

- Academy-local user accounts.
- Credentials and password management.
- Academy roles and permissions.
- Invitations and account activation.
- Authentication and sessions.
- Account recovery.
- Multi-factor authentication.
- Academy-local security auditing.

An Academy identity must not depend on another Academy's user records.

### 3.3 Identity Isolation

- Each Academy authenticates users exclusively against its own identity store.
- An account existing in Academy A does not establish an account in Academy B.
- The same person may independently register in multiple Academies.
- The same email address may exist in multiple Academy databases.
- Passwords, account status, roles, and permissions are independent between Academies.
- A user must not gain access to another Academy through an account belonging to the first Academy.
- No automatic global identity linking is performed.
- Platform operator accounts are separate from Academy accounts.

## 4. Authentication Requirements

### 4.1 Academy Authentication

- Academy authentication must resolve the Academy context before authenticating the account.
- Authentication must use only the resolved Academy's identity store.
- A login attempt must fail when the account does not exist in that Academy, even if the same email exists in another Academy.
- Authentication must never fall back to another Academy database.
- Academy credentials must remain within the owning Academy database.
- Academy authentication must not use the central user directory as an authentication source.

### 4.2 Platform Authentication

- Platform operators must authenticate through the Platform Identity Context.
- Platform authentication must be isolated from Academy authentication.
- Platform authentication must enforce stronger security controls appropriate to privileged access.
- Platform authentication must not depend on an Academy being available.

## 5. Authorization Requirements

### 5.1 Academy Authorization

- Each Academy owns its roles and permissions.
- Academy administrators manage users and authorization assignments within their Academy, subject to their permissions.
- Roles and permissions must not be shared automatically between Academies.
- Authorization must be evaluated within the resolved Academy context.
- Resource-level authorization must verify ownership and access scope.
- A valid authenticated session alone does not grant access to every resource in an Academy.

### 5.2 Platform Authorization

- Platform roles and permissions are separate from Academy roles and permissions.
- Platform operators receive only the permissions required for their responsibilities.
- Platform administrative privileges must not automatically grant access to private Academy academic records.
- Privileged operations must be auditable.
- Access to Academy operational data by platform personnel must require an explicitly authorized and auditable process.

## 6. Account Lifecycle

Academy account lifecycle operations include:

- Registration, where enabled by Academy policy.
- Invitation and activation.
- Account confirmation.
- Account suspension and reactivation.
- Password changes and resets.
- Account lockout and recovery.
- Account deactivation.
- Account archival or deletion subject to retention requirements.

Platform operator lifecycle is managed independently by authorized platform administrators.

## 7. Academy User Directory Projection

The Control Plane may maintain an Academy User Directory Projection for operational management and aggregate statistics.

Requirements:

- The Academy database remains the source of truth for its users.
- Each projected record is identified by the composite identity `(AcademyId, AcademyUserId)`.
- The projection must not authenticate Academy users.
- The projection must not authorize access to Academy resources.
- Password hashes, MFA secrets, refresh tokens, recovery codes, and other authentication secrets must never be copied into the Control Plane.
- Only fields required for explicitly approved operational and statistical purposes may be synchronized.
- Synchronization must be asynchronous and resilient.
- Projection failures must not invalidate successful Academy-local account operations.
- Consumers must support idempotent processing, retries, and reconciliation.
- The projection must account for eventual consistency.

The exact projected fields, retention rules, and permitted administrative uses require further specification.

## 8. Security and Auditing

- Authentication and authorization failures must be recorded according to security logging policies.
- Sensitive identity operations must produce auditable events.
- Passwords must never be stored in plaintext.
- Authentication secrets must be protected using appropriate security mechanisms.
- Sessions and tokens must be scoped to their identity context.
- Academy sessions must not be accepted by another Academy.
- Platform sessions must not be accepted as Academy sessions.
- Account recovery must verify control of an approved recovery channel.
- Privileged operations must be attributable to an individual platform operator.

## 9. Technology Direction

The initial implementation direction is ASP.NET Core Identity.

Platform IAM and Academy IAM may reuse the same identity technology and shared implementation components, but must use separate identity stores, configurations, security boundaries, and authorization contexts.

Technology selection does not remove the isolation requirements defined in this specification.

## 10. Dependencies

- Tenancy and Academy provisioning.
- Academy database provisioning and registration.
- Domain-based Academy resolution.
- Control Plane database.
- Academy-local database.
- Background processing and integration.
- Security auditing and observability.

## 11. Open Decisions

The following decisions require further analysis before implementation:

- Academy registration policies and supported registration methods.
- Whether Academy administrators can configure password and MFA policies.
- Supported external identity providers and social login.
- Exact role and permission administration model.
- Whether permissions are static, database-managed, or a combination.
- Session lifetime, refresh-token rotation, and revocation policies.
- Email and phone verification requirements.
- Platform operator MFA enforcement and privileged-access workflow.
- Exact fields and retention rules for the central Academy User Directory Projection.
- Account deletion, anonymization, and identity-related retention requirements.
- Cross-Academy identity linking, if ever explicitly introduced.

## 12. Acceptance Principles

The IAM architecture is acceptable only when:

1. Academy identities are independently stored and authenticated.
2. No global Academy-user account is required.
3. The same email can represent independent accounts in different Academies.
4. Academy authorization cannot cross Academy boundaries.
5. Platform operators use a separate identity context.
6. The central user directory is a projection, not an authentication authority.
7. Sensitive identity information is not unnecessarily copied across boundaries.
8. Identity operations are auditable.
