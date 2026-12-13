# Academy IAM — Integration Contracts

**Document ID:** COH-ARCH-ACADEMY-IAM-INTEGRATION
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the integration boundaries and contracts between Academy IAM and other Cohesio modules.

It establishes:

- Which module owns each piece of information.
- Which module may request an operation from another module.
- Which operations are synchronous and which are asynchronous.
- How integration failures are handled.
- How events are delivered reliably.
- How identity and authorization information is shared without sharing ownership.

The contracts apply to the initial modular-monolith architecture and should remain suitable for future independent module deployment.

## 2. Integration Principles

All integrations MUST follow these principles:

1. Each module owns its domain state and persistence.
2. Modules MUST NOT access another module's DbContext or internal repositories.
3. Cross-module operations use explicit application contracts or integration messages.
4. Integration contracts expose business intent, not internal implementation details.
5. Events describe facts that have already occurred.
6. Commands request an operation from the module responsible for that operation.
7. Integration consumers MUST be idempotent.
8. Security-sensitive operations MUST fail closed when required authorization or context cannot be established.
9. Cross-module workflows MUST NOT assume distributed ACID transactions.
10. External identifiers MUST be treated as references, not proof of authorization.

## 3. Ownership Reference

| Information | Owner |
|---|---|
| Academy account and credentials | Academy IAM |
| Academy membership | Academy IAM |
| Academy roles and permissions | Academy IAM |
| Role assignments and delegation | Academy IAM |
| Authentication sessions | Academy IAM |
| Academy and Branch identity | Tenancy |
| Academy database registration and routing metadata | Tenancy / Control Plane |
| Person and specialized profiles | People |
| Person-to-account association | People |
| Invitation delivery | Notification |
| Security audit records | Audit |
| Central Academy user directory projection | Control Plane directory |
| Course, enrollment, assessment, and other business resources | Owning business module |

No integration contract transfers ownership of the source information.

## 4. Academy Context and Tenancy Integration

### 4.1 Responsibilities

Tenancy owns Academy and Branch identity, lifecycle, ownership, and database registration metadata.

Academy IAM owns local accounts, memberships, roles, permissions, and authentication.

Academy IAM MUST obtain a trusted Academy execution context before processing Academy-scoped operations.

### 4.2 Trusted Academy Context

The application host resolves the incoming Academy locator through trusted Tenancy infrastructure before invoking Academy IAM.

Conceptual contract:

```csharp
public sealed record AcademyExecutionContext(
    Guid AcademyId,
    Guid TenantId,
    string DatabaseKey,
    AcademyLifecycleStatus AcademyStatus,
    DateTimeOffset ResolvedAt);

public interface IAcademyContextAccessor
{
    AcademyExecutionContext? Current { get; }
}
```

The context MUST be established from trusted server-side resolution.

A client-supplied Academy ID, hostname, route parameter, header, or token claim MUST NOT independently establish the Academy database connection or authorization context.

### 4.3 Context Validation

Before executing an Academy IAM operation, the host and relevant application services MUST ensure:

- The Academy exists.
- The Academy belongs to the expected Tenant.
- The Academy database registration is valid.
- The Academy database is provisioned and available.
- The Academy is in a lifecycle state that permits the requested operation.
- The resolved context cannot be replaced by untrusted request data.

Suspended or unavailable Academies MUST NOT accept ordinary authentication or business operations.

Any explicitly supported recovery or administrative operation must use a separately authorized path.

### 4.4 Branch Validation

Tenancy owns Branch identity and lifecycle.

Academy IAM may accept a Branch ID as a requested role-assignment scope, but MUST validate that:

- The Branch belongs to the current Academy.
- The Branch exists.
- The Branch is eligible for the requested operation.
- The requesting administrator may assign roles at that scope.

Academy IAM MUST NOT create, update, or delete Branch records.

### 4.5 Provisioning Integration

Tenancy owns Academy provisioning and database registration.

Academy IAM owns the initial local administrator account and invitation after the Academy database becomes ready.

The provisioning workflow MUST ensure that:

1. Tenancy creates the Academy registration.
2. The Academy database is provisioned and migrated.
3. The Academy database is marked ready.
4. The initial administrator invitation request is delivered to Academy IAM.
5. Academy IAM creates the invitation in the Academy database.
6. The invitation is delivered through Notification.
7. The provisioning workflow records the outcome.

The initial administrator MUST NOT be represented by a shared Tenant IAM account inside Academy IAM.

### 4.6 Failure Handling

If the Academy database is unavailable, Academy IAM MUST NOT silently fall back to another Academy database or the Control Plane database.

Provisioning failures MUST be retryable and observable.

Repeated provisioning requests MUST be idempotent.

## 5. People Integration

### 5.1 Responsibilities

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- PersonAccountLink.
- Person profile lifecycle.
- Person identity resolution within the Academy.

Academy IAM owns:

- AcademyAccount.
- AcademyMembership.
- Credentials.
- Authentication state.
- Roles and permissions.
- Role assignments.
- Authorization delegation.

An Academy account MUST NOT be treated as a Person record.

A Person MUST NOT be treated as an authentication credential.

### 5.2 Account-to-Person Association

When an account becomes associated with a Person, Academy IAM provides a verified local account reference to People.

Conceptual contract:

```csharp
public sealed record AcademyAccountReference(
    Guid AcademyId,
    Guid AcademyUserId,
    string AccountStatus);

public sealed record AccountAssociationRequested(
    Guid AcademyId,
    Guid AcademyUserId,
    Guid PersonId,
    string CorrelationId);

public interface IPersonAccountAssociation
{
    Task RequestAssociationAsync(
        AccountAssociationRequested request,
        CancellationToken cancellationToken);
}
```

People validates Person ownership and association invariants before creating or activating PersonAccountLink.

The account association MUST:

- Reference an account in the current Academy.
- Reference a Person in the same Academy.
- Be based on verified identity or an authorized workflow.
- Avoid duplicate active associations.
- Be auditable.
- Never copy credentials or authentication secrets into People.

Academy IAM MUST NOT directly create or modify People-owned records.

### 5.3 Student Registration

The student registration workflow is coordinated through explicit application contracts.

1. Academy IAM validates the Academy registration policy.
2. Academy IAM creates or activates the local account.
3. The server-side registration policy grants the Student role where applicable.
4. People creates or resolves the Person record.
5. People creates the StudentProfile when required by the workflow.
6. The account-to-Person association is established.
7. The registration outcome is recorded.

The Student role does not create an enrollment.

Enrollment belongs to the relevant academic business module.

### 5.4 Instructor Invitation

Instructor onboarding is initiated by an authorized Academy administrator.

The workflow MUST:

1. Validate the inviter's permission and delegation.
2. Check for an existing account within the current Academy.
3. Avoid creating a duplicate account when a verified existing account can be reused.
4. Create an invitation with the requested Instructor role assignment.
5. Preserve existing Student role assignments and credentials.
6. Require the invitee to complete the required verification and acceptance steps.
7. Request or update the InstructorProfile through People.
8. Record the final account, profile, and role-assignment outcomes.

InstructorProfile does not automatically assign teaching responsibilities.

Teaching assignments belong to the relevant academic module.

### 5.5 Integration Restrictions

Academy IAM MUST NOT:

- Store StudentProfile or InstructorProfile data.
- Decide enrollment eligibility.
- Create course enrollment records.
- Assign instructors to course offerings.
- Delete academic history when a role or profile is removed.

People MUST NOT:

- Authenticate users.
- Store passwords or authentication secrets.
- Grant Academy roles.
- Make authorization decisions based only on profile existence.

## 6. Notification Integration

### 6.1 Responsibilities

Academy IAM owns the business state of:

- Account invitations.
- Email verification requests.
- Password recovery requests.
- Security notifications initiated by IAM.

Notification owns message delivery and delivery status.

Notification MUST NOT decide whether an invitation is valid or whether an account may access the Academy.

### 6.2 Delivery Contract

Conceptual contract:

```csharp
public sealed record SendAcademyIamNotification(
    Guid AcademyId,
    Guid NotificationId,
    string NotificationType,
    string Recipient,
    string TemplateKey,
    IReadOnlyDictionary<string, string> TemplateData,
    DateTimeOffset ExpiresAt,
    string CorrelationId);

public interface IAcademyIamNotificationSender
{
    Task EnqueueAsync(
        SendAcademyIamNotification notification,
        CancellationToken cancellationToken);
}
```

Sensitive invitation and recovery tokens MUST NOT be written to ordinary logs or exposed in delivery metadata.

Notification templates MUST receive only the data required for delivery.

### 6.3 Delivery Lifecycle

The notification delivery lifecycle is separate from the IAM invitation lifecycle.

For example:

- Notification delivery success does not mean an invitation was accepted.
- Notification delivery failure does not automatically revoke an invitation.
- Invitation expiration remains enforced by Academy IAM.
- Re-delivery MUST NOT create a second invitation.
- A resend operation MUST apply the invitation's current validity and token policy.

### 6.4 Failure Handling

Notification delivery MUST be retryable.

Repeated delivery attempts MUST use a stable notification identifier.

Delivery failure MUST be observable and must not silently change account authorization state.

## 7. Audit Integration

### 7.1 Responsibilities

Academy IAM owns the decision and business outcome of its security operations.

Audit owns durable audit record storage, retrieval, retention enforcement, and audit access controls.

Security-relevant events include:

- Authentication success and failure.
- Account suspension and reactivation.
- Membership changes.
- Role assignment and revocation.
- Delegation creation and changes.
- Invitation creation, acceptance, expiration, and revocation.
- Password and recovery operations.
- MFA enrollment and changes.
- Administrative security policy changes.
- Sensitive authorization denials.
- Privileged account recovery.

### 7.2 Audit Event Contract

Conceptual envelope:

```csharp
public sealed record AcademyIamAuditEvent(
    Guid EventId,
    Guid AcademyId,
    Guid? ActorAccountId,
    string ActorType,
    string Action,
    string TargetType,
    string? TargetId,
    string Outcome,
    DateTimeOffset OccurredAt,
    string CorrelationId,
    string? ReasonCode);
```

Audit events MUST:

- Identify the Academy.
- Identify the actor when available.
- Identify the action and target.
- Record the outcome.
- Include a timestamp and correlation identifier.
- Avoid passwords, tokens, recovery codes, MFA secrets, and unnecessary personal data.

### 7.3 Audit Reliability

Security audit events MUST be persisted through a reliable mechanism.

For state-changing operations, the audit event and the corresponding local state change SHOULD be committed atomically through the Academy database outbox.

A successful security-sensitive operation MUST NOT be reported as fully completed if its required audit record has not been durably accepted.

Audit storage failure MUST be visible and handled according to the operation's security criticality.

## 8. Control Plane AcademyUserDirectory Integration

### 8.1 Responsibilities

The Control Plane owns the AcademyUserDirectory projection.

Academy IAM is the source of truth for local Academy accounts.

The directory exists for approved central operational management, aggregate statistics, and reporting.

It is NOT an authentication or authorization authority.

### 8.2 Projection Contract

Conceptual event:

```csharp
public sealed record AcademyUserDirectoryChanged(
    Guid EventId,
    Guid AcademyId,
    Guid AcademyUserId,
    string AccountStatus,
    DateTimeOffset ChangedAt,
    string ChangeType,
    string CorrelationId);
```

The projection consumer may obtain only explicitly approved directory fields.

The projection MUST use the composite identity:

`(AcademyId, AcademyUserId)`

### 8.3 Prohibited Data

The projection MUST NOT contain:

- Password hashes.
- Password reset tokens.
- MFA secrets.
- Recovery codes.
- Refresh tokens.
- Authentication session secrets.
- Security answers.
- Other authentication credentials or secrets.

### 8.4 Consistency and Failure

Directory synchronization is eventually consistent.

Academy IAM MUST NOT wait for the directory projection before completing ordinary local account operations.

Projection consumers MUST support:

- Idempotent processing.
- Duplicate event detection.
- Retry with bounded backoff.
- Dead-letter handling.
- Reconciliation against Academy-owned source data.
- Monitoring of synchronization lag and failures.

A stale or unavailable directory MUST NOT grant or deny Academy authentication or authorization.

## 9. Tenant IAM Integration

### 9.1 Responsibilities

Tenant IAM manages customer-side Tenant administrators and requests initial Academy administrator provisioning.

Academy IAM manages the actual Academy-local invitation, account, membership, and role assignment.

The two contexts MUST NOT share an Identity database, password store, or authentication session.

### 9.2 Initial Academy Administrator Workflow

The workflow is:

1. Tenant IAM authorizes a Tenant administrator to request Academy administrator provisioning.
2. Tenant IAM sends an explicit provisioning request to the orchestration layer.
3. Tenancy confirms that the Academy exists and its database is ready.
4. The orchestration layer routes the request to the correct Academy IAM instance.
5. Academy IAM validates the request's trusted origin and provisioning authorization.
6. Academy IAM creates an Academy-local administrator invitation.
7. Notification delivers the invitation.
8. The invitee accepts the invitation and establishes or verifies Academy credentials.
9. Academy IAM creates or activates the Academy account and membership.
10. Academy IAM creates the authorized Academy role assignment.
11. The final outcome is returned or published for the Control Plane workflow to record.

### 9.3 Security Constraints

- Tenant IAM MUST NOT create Academy Identity records directly.
- Tenant IAM MUST NOT assign Academy roles directly.
- Academy IAM MUST NOT trust a client-supplied Tenant administrator identity.
- Provisioning requests MUST be authenticated between trusted server-side components.
- Requested roles MUST be constrained to the permitted initial provisioning roles.
- Academy IAM MUST validate the Academy target and provisioning request identifier.
- Repeated requests MUST NOT create duplicate invitations or assignments.
- Academy IAM MUST retain its own audit trail.

A Tenant administrator's authority to request initial provisioning does not imply unrestricted authority within the Academy.

## 10. Business Module Authorization Integration

### 10.1 Responsibilities

Academy IAM provides authenticated principal identity and evaluates Academy IAM-owned permissions and scoped role assignments.

Business modules own:

- Their resource records.
- Resource ownership.
- Resource lifecycle.
- Business-specific authorization policies.
- Domain-specific access restrictions.

### 10.2 Authorization Contract

Conceptual request:

```csharp
public sealed record AcademyAuthorizationRequest(
    Guid AcademyId,
    Guid AccountId,
    string Permission,
    string ResourceType,
    string? ResourceId,
    Guid? BranchId);

public sealed record AcademyAuthorizationDecision(
    bool IsAllowed,
    string DecisionCode,
    DateTimeOffset EvaluatedAt);
```

The authorization pipeline MUST:

1. Establish the trusted Academy context.
2. Authenticate the account in that Academy.
3. Verify account and membership state.
4. Resolve active role assignments and delegation constraints.
5. Evaluate the requested permission and scope.
6. Invoke the owning module's resource policy when resource-specific rules apply.
7. Deny access when required information cannot be established.

### 10.3 Resource Ownership

A permission such as `courses.update` does not automatically authorize updates to every Course.

The Courses module determines whether the requested Course belongs to the current Academy and whether additional business restrictions apply.

Similarly:

- Enrollment authorization belongs to the Enrollment module.
- Assessment and grading authorization belong to their owning modules.
- Teaching assignment authorization belongs to the Teaching module.
- Consortium and JointProgram access belongs to the relevant collaboration and program modules.

### 10.4 No Authorization by Identifier

Possession of an Account ID, Academy ID, Branch ID, Course ID, or other resource identifier does not grant access.

Business modules MUST validate resource ownership and contextual constraints.

Cross-Academy access is denied unless a separately defined and explicitly authorized integration permits it.

## 11. Integration Messaging Model

### 11.1 Commands and Events

Commands request an operation from the owning module.

Examples:

- `CreateAcademyAdministratorInvitation`
- `RequestPersonAccountAssociation`
- `SendAcademyIamNotification`

Events communicate facts.

Examples:

- `AcademyAccountCreated`
- `AcademyAccountSuspended`
- `AcademyRoleAssigned`
- `AcademyInvitationAccepted`
- `AcademyInvitationExpired`
- `AcademyUserDirectoryChanged`

Events MUST represent completed facts, not intended future operations.

### 11.2 Event Envelope

Integration events SHOULD use a shared envelope:

```csharp
public sealed record IntegrationEventEnvelope<T>(
    Guid EventId,
    string EventType,
    int SchemaVersion,
    DateTimeOffset OccurredAt,
    string Producer,
    string CorrelationId,
    string? CausationId,
    T Payload);
```

The envelope MUST support:

- Stable event identity.
- Event type and schema version.
- Producer identification.
- Occurrence timestamp.
- Correlation and causation tracking.
- Versioned payload contracts.

Consumers MUST tolerate duplicate delivery.

### 11.3 Transactional Outbox

When Academy IAM changes local state and publishes an integration event, it SHOULD write both the state change and outbox record in the same Academy database transaction.

The outbox dispatcher publishes pending events asynchronously.

The dispatcher MUST:

- Retry transient failures.
- Preserve event identity across retries.
- Avoid deleting events before confirmed publication.
- Record attempts and failure details.
- Support dead-letter or operational recovery.
- Avoid blocking unrelated local IAM operations indefinitely.

### 11.4 Inbox and Idempotency

Consumers SHOULD maintain an inbox or equivalent processed-message record.

The consumer MUST ensure that processing the same event more than once does not produce duplicate business effects.

For command handling, use a stable idempotency key scoped to the operation and its target.

### 11.5 Ordering

Consumers MUST NOT assume global event ordering.

Where ordering matters, use aggregate identity and aggregate version or sequence.

A stale event MUST NOT overwrite newer authoritative state.

### 11.6 No Distributed Transactions

Cross-module workflows MUST use explicit states, durable messages, retries, and reconciliation.

They MUST NOT depend on one transaction spanning:

- Control Plane database.
- Academy database.
- Notification persistence.
- Audit persistence.
- Other Academy databases.

A workflow may be temporarily incomplete. Its state and recovery path MUST remain observable.

## 12. Dependency Direction and Composition

The modular-monolith dependency graph MUST avoid circular project references.

The intended direction is:

- Academy IAM Application depends on its own Domain.
- Academy IAM Infrastructure implements its own persistence and external integration adapters.
- Academy IAM Presentation exposes Academy IAM endpoints.
- Other modules consume public application or integration contracts, not Academy IAM internals.
- API Host and composition infrastructure coordinate module registration and trusted context resolution.

The following potential cycle MUST be avoided:

- Academy IAM needs Tenancy to resolve trusted Academy context.
- Tenancy provisioning needs Academy IAM to create an initial administrator invitation.

Resolve this through orchestration contracts owned by the host or a dedicated application-level workflow.

Tenancy MUST NOT reference Academy IAM Infrastructure or its DbContext.

Academy IAM MUST NOT reference Tenancy Infrastructure or its DbContext.

The API Host may compose both modules and invoke their public contracts.

## 13. Integration Failure Matrix

| Integration | Failure | Required behavior |
|---|---|---|
| Tenancy context | Academy unresolved | Deny Academy operation |
| Tenancy context | Database not ready | Do not authenticate or process ordinary operations |
| People | Association unavailable | Preserve account; retry association |
| Notification | Delivery failure | Preserve invitation state; retry delivery |
| Audit | Durable write failure | Apply security-critical operation policy; never silently discard |
| Directory projection | Consumer unavailable | Continue local IAM operation; retry projection |
| Tenant provisioning | Academy IAM unavailable | Keep workflow pending and retry |
| Business authorization | Resource policy unavailable | Deny protected operation |
| Outbox dispatcher | Broker unavailable | Retain pending events and retry |
| Consumer | Duplicate event | Return idempotent outcome |
| Consumer | Unknown schema version | Quarantine or dead-letter; do not guess payload meaning |

## 14. Security Requirements

1. Service-to-service calls MUST authenticate their trusted caller.
2. Academy context MUST be resolved server-side.
3. Tenant and Academy identifiers MUST be validated against trusted relationships.
4. No integration may transfer credentials or authentication secrets unnecessarily.
5. Privileged provisioning operations MUST be authorized and audited.
6. Cross-Academy data access MUST be denied by default.
7. Event payloads MUST follow data minimization.
8. Correlation identifiers MUST NOT be treated as authorization credentials.
9. Integration failures MUST NOT result in permissive authorization.
10. Secrets MUST NOT appear in logs, traces, event payloads, or audit metadata.

## 15. Observability Requirements

Integration workflows MUST expose:

- Correlation ID.
- Causation ID where applicable.
- Academy ID.
- Tenant ID where applicable.
- Producer and consumer.
- Event or command type.
- Processing outcome.
- Retry count.
- Failure category.
- Processing latency.
- Pending outbox and inbox counts.

Operational telemetry MUST avoid unnecessary personal data and secrets.

## 16. Integration Testing Requirements

The implementation MUST include tests for:

### 16.1 Tenancy Integration

- Unknown Academy context is rejected.
- Academy database routing cannot be overridden by request input.
- Suspended Academy rejects ordinary IAM operations.
- Branch scope must belong to the current Academy.
- Unready Academy database prevents provisioning completion.

### 16.2 People Integration

- Account association references a Person in the same Academy.
- Duplicate active PersonAccountLink is rejected.
- Existing verified account is reused during instructor onboarding.
- Adding Instructor does not remove Student role.
- People integration failure does not delete or corrupt the Academy account.

### 16.3 Notification Integration

- Invitation creation and notification delivery are separate outcomes.
- Delivery retries do not create duplicate invitations.
- Expired invitations cannot be accepted after successful delivery.
- Notification failure remains observable.

### 16.4 Audit Integration

- Required audit events are written for privileged operations.
- Audit payloads do not contain credentials or secrets.
- Audit persistence failure follows the defined security-critical failure policy.

### 16.5 Directory Projection

- Projection uses `(AcademyId, AcademyUserId)` identity.
- Duplicate events do not duplicate directory records.
- Out-of-order events do not overwrite newer state.
- Projection failure does not affect local authentication.
- Reconciliation repairs missing projection records.

### 16.6 Tenant Provisioning

- Tenant IAM cannot write directly to Academy Identity persistence.
- Only authorized provisioning requests create invitations.
- Provisioning requests are idempotent.
- An invitation is created only after the target Academy database is ready.
- Provisioning failure remains recoverable.

### 16.7 Business Authorization

- A permission without resource ownership does not grant access.
- Cross-Academy resource access is denied.
- Resource policy failure denies the protected operation.
- A valid scoped role assignment is evaluated against the requested scope.

### 16.8 Messaging Reliability

- Outbox records survive publication failures.
- Duplicate event delivery has no duplicate effect.
- Unknown schema versions are quarantined.
- Correlation and causation identifiers survive message propagation.
- Retry exhaustion produces an observable operational state.

## 17. Acceptance Criteria

This integration model is accepted when:

1. Every integration has a clear source-of-truth owner.
2. Academy IAM has no direct persistence dependency on another module.
3. Trusted Academy context is resolved before Academy operations.
4. People and Academy IAM ownership boundaries are enforced.
5. Notification delivery cannot independently change IAM authorization state.
6. Security audit events are durable and privacy-minimized.
7. The central user directory remains a projection only.
8. Tenant IAM cannot directly create Academy accounts or assign Academy roles.
9. Business modules retain resource-specific authorization ownership.
10. Cross-module messaging supports idempotency and recovery.
11. The dependency graph contains no circular module references.
12. Integration tests cover failure, duplication, isolation, and authorization boundaries.

## 18. Open Decisions

The following implementation details remain subject to later engineering decisions:

- Exact integration transport abstraction for the modular monolith.
- Whether selected workflows use synchronous application contracts, asynchronous messages, or both.
- Shared event schema package and versioning policy.
- Outbox dispatcher scheduling and operational controls.
- Audit durability and availability targets.
- Exact directory projection field allowlist.
- Service-to-service authentication mechanism for future independent deployments.
- Academy context cache invalidation strategy.
- Provisioning workflow timeout and manual recovery policy.
- Event retention and dead-letter retention periods.

These decisions MUST NOT weaken the ownership, isolation, authorization, or reliability requirements established in this document.

---

**End of Document**
