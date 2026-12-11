# IAM–People Integration Architecture

**Status:** Draft
**Version:** 0.1
**Last Updated:** 2026-12-11

## 1. Purpose

This document defines how Academy IAM and People cooperate while maintaining independent module ownership.

It establishes integration responsibilities, workflows, event contracts, failure handling, and security boundaries.

## 2. Module Ownership

### 2.1 Academy IAM Owns

- Academy authentication accounts.
- Credentials and authentication.
- Account security.
- Account lifecycle.
- Roles.
- Permissions.
- Role assignments.
- Delegation policies.
- Invitations.
- Registration authorization policies.

### 2.2 People Owns

- Person records.
- Personal information.
- StudentProfile.
- InstructorProfile.
- Person–Account association.
- Person and profile lifecycle.

### 2.3 Shared Rules

Neither module may directly access the other's database.

Neither module may modify records owned by the other.

A module may request an operation from another module only through an explicitly defined contract.

## 3. Integration Principles

1. Each module remains authoritative for its own data.
2. Cross-module communication uses explicit contracts.
3. In-process integration is acceptable within the initial modular monolith.
4. Integration events are used for asynchronous notifications and workflows.
5. Event publication must be reliable.
6. Consumers must be idempotent.
7. Cross-module operations must tolerate partial failure.
8. No distributed ACID transaction is assumed.
9. Integration must preserve Academy isolation.
10. Sensitive authentication information must never be included in People integration messages.

## 4. Initial Integration Mechanism

The initial implementation uses:

### 4.1 Module Contracts

Each module exposes narrowly defined application contracts.

Contracts must not expose internal domain entities or database models.

A contract should express a business operation or provide a stable integration message.

### 4.2 In-Process Requests

The modular monolith may invoke another module through an explicit application contract.

This is suitable for operations that require an immediate response.

The caller must not reference the other module's internal repositories, entities, or Infrastructure implementation.

### 4.3 Integration Events

Integration events communicate committed business facts to other modules.

Events must be published only after the owning module has committed its state.

### 4.4 Transactional Outbox

The publishing module records the integration event in its Outbox as part of the same local database transaction as the business change.

A background publisher delivers pending events.

Publication may occur more than once.

Consumers must therefore be idempotent.

### 4.5 Inbox and Idempotency

Consumers maintain message processing records or an equivalent idempotency mechanism.

Repeated delivery of the same message must not repeat its business effect.

The exact persistence implementation will be defined during engineering design.

## 5. Academy Context

Every Academy integration operation must execute within a trusted Academy context.

The Academy context must be established by trusted server-side routing and validated identity information.

A client-supplied Academy identifier is not sufficient evidence of authorization.

Integration messages must include the Academy identity required to route and validate the operation.

Consumers must reject messages that target an invalid or unauthorized Academy context.

## 6. Student Registration Workflow

### 6.1 Responsibilities

Academy IAM:
- Validates registration policy.
- Creates the Academy account.
- Completes required account verification.
- Assigns the Student role.

People:
- Creates or completes the Person.
- Creates or completes StudentProfile.
- Establishes the Person–Account association.

### 6.2 Workflow

1. The registration request reaches the Academy registration endpoint.
2. IAM validates the registration policy.
3. IAM creates the Academy account.
4. IAM completes required verification and assigns the Student role.
5. The user completes the personal information required by People.
6. People creates or completes Person.
7. People creates or completes StudentProfile.
8. People establishes the Person–Account association.
9. The registration workflow is considered complete.

Account creation and profile completion are separate lifecycle stages.

The account may exist before People information is completed.

### 6.3 Failure Handling

If account creation fails, no successful account registration is reported.

If account creation succeeds but Person completion fails:

- The account remains owned by IAM.
- The user may retry profile completion.
- Repeated requests must not create duplicate accounts.
- Repeated People requests must not create duplicate Person records.
- The system must expose a clear incomplete-profile state.

The workflow must not attempt to roll back a successfully created account simply because People profile completion failed.

## 7. Instructor Invitation Workflow

### 7.1 Responsibilities

Academy IAM:
- Validates the inviter's delegation authority.
- Creates and manages the invitation.
- Verifies invitation acceptance.
- Reuses an existing Academy account when applicable.
- Creates a new account when necessary.
- Assigns the Instructor role.

People:
- Creates or completes Person.
- Creates or completes InstructorProfile.
- Associates the account with Person.

### 7.2 Workflow

1. An authorized administrator requests an Instructor invitation.
2. IAM validates delegation authority.
3. IAM creates an Academy-scoped invitation.
4. The recipient opens the invitation.
5. IAM verifies the invitation and recipient.
6. If an existing account is verified, IAM reuses it.
7. Otherwise, IAM creates the account after the required registration steps.
8. IAM assigns the Instructor role.
9. The recipient completes required personal information.
10. People reuses or creates the Person record.
11. People creates or completes InstructorProfile.
12. People establishes or confirms the Person–Account association.

### 7.3 Existing Student

If the recipient already has a Student account:

- IAM reuses that account.
- IAM adds an Instructor assignment.
- The Student assignment remains unchanged.
- People reuses the existing Person.
- People creates or completes InstructorProfile.
- Existing StudentProfile remains intact.

No duplicate account or Person is created.

## 8. Account Lifecycle Integration

IAM is authoritative for account lifecycle.

People receives only the lifecycle information it requires.

Candidate integration events:

- AcademyAccountCreated
- AcademyAccountSuspended
- AcademyAccountReactivated
- AcademyAccountDeactivated
- AcademyAccountPermanentlyRemoved

The permanent removal event must be introduced only after retention and privacy policies are approved.

Account suspension and reactivation do not require deleting or recreating Person records.

People may maintain operational projections of account state if a business requirement justifies them, but IAM remains authoritative.

## 9. People Integration Events

People may publish:

- PersonCreated
- PersonUpdated
- PersonArchived
- PersonRestored
- PersonAccountAssociated
- PersonAccountDetached
- StudentProfileCreated
- StudentProfileUpdated
- InstructorProfileCreated
- InstructorProfileUpdated

Events must represent committed changes.

Events must have stable identifiers and versioned contracts.

## 10. Event Contract Requirements

Every integration event should include:

- EventId
- EventType
- EventVersion
- OccurredAt
- AcademyId
- CorrelationId
- CausationId where applicable
- ProducerModule
- Relevant business identifiers

Event payloads must contain only the information necessary for the consumer.

Events must not contain:

- Passwords.
- Password hashes.
- MFA secrets.
- Recovery codes.
- Refresh tokens.
- Authentication cookies.
- Unnecessary personal information.

Event schemas must be versioned.

Breaking changes must not silently invalidate existing consumers.

## 11. Reliability and Recovery

The integration design must support:

- Transactional Outbox.
- Idempotent consumers.
- Retry with controlled backoff.
- Dead-letter handling for repeatedly failing messages.
- Operational monitoring.
- Correlation across workflows.
- Reconciliation of incomplete operations.

An integration event must not be considered successfully processed merely because it was received.

The consumer must record successful processing after its local operation commits.

## 12. Consistency Model

Cross-module workflows are eventually consistent.

The design must not assume a transaction spanning IAM and People.

Examples:

- An account may exist before Person completion.
- A Person may exist before account association.
- An account suspension may be reflected in People after event processing.
- Profile completion may occur after role assignment.

The user experience must distinguish pending or incomplete workflows where relevant.

## 13. Authorization and Security

- IAM authenticates and authorizes account operations.
- People authorizes Person and profile operations.
- Cross-module contracts must not bypass authorization.
- System-initiated operations must carry trusted actor and correlation context.
- User-initiated operations must retain the authenticated actor identity.
- Administrative association operations must enforce delegation and audit requirements.
- Academy context must be validated on every operation.

## 14. Implementation Boundaries

The initial implementation remains a modular monolith.

The API Host composes module endpoints.

Modules communicate through explicit contracts and integration events.

A separate distributed message broker is not mandatory for the initial implementation.

The Outbox publisher and consumers may initially run as hosted background services.

The integration contracts must remain suitable for a future broker or separately deployed worker.

## 15. Open Questions

- Exact integration contract interfaces.
- Event schema and serialization format.
- Outbox and Inbox persistence details.
- Retry and dead-letter operational policies.
- Workflow timeout and expiration behavior.
- Registration recovery experience.
- Invitation expiration and resend policies.
- Reconciliation scheduling.
- Account permanent deletion and privacy erasure.

These details will be addressed during application and infrastructure design.
