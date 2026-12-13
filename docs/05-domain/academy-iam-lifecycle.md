# Academy IAM — Lifecycle and Identity Workflows

**Document ID:** COH-LC-ACADEMY-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Academy Identity and Access Management  
**System:** Cohesio  
**Data Plane:** Academy Database

---

## 1. Purpose

This document defines lifecycle states, transitions, invariants, and operational workflows for Academy IAM.

It covers:

- Academy account lifecycle.
- Academy membership lifecycle.
- Role lifecycle.
- Role assignment lifecycle.
- Delegation lifecycle.
- Invitation lifecycle.
- Student self-registration.
- Instructor onboarding.
- Person-account association.
- Authentication sessions.
- Security policy lifecycle.
- Academy provisioning integration.
- Failure handling and reconciliation.

## 2. Lifecycle Design Principles

1. Every lifecycle has one authoritative owner.
2. State transitions must be explicit.
3. Invalid transitions must be rejected.
4. Every privileged transition must be authorized.
5. State changes must be auditable.
6. Security restrictions must take effect immediately or within a defined bounded period.
7. Background processing must not be the only mechanism enforcing expiration.
8. Cross-module workflows must be idempotent.
9. Failed external operations must not silently create inconsistent identity state.
10. Historical records must remain available according to retention policy.

## 3. Academy Account Lifecycle

### 3.1 States

| State | Meaning |
|---|---|
| PendingActivation | Account created but activation requirements are incomplete |
| Active | Account is eligible for normal authentication |
| Suspended | Administrator or security process has temporarily disabled access |
| Locked | Authentication lockout due to security policy |
| Deactivated | Account has been administratively or permanently deactivated |

### 3.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> PendingActivation
    PendingActivation --> Active: Activate
    PendingActivation --> Deactivated: Cancel
    Active --> Suspended: Administrative suspension
    Active --> Locked: Security lockout
    Active --> Deactivated: Deactivate
    Suspended --> Active: Reinstate
    Suspended --> Deactivated: Deactivate
    Locked --> Active: Lockout cleared
    Locked --> Suspended: Administrative suspension
    Locked --> Deactivated: Deactivate
    Deactivated --> [*]
```

### 3.3 Transition Rules

| Transition | Actor | Conditions |
|---|---|---|
| Create → PendingActivation | Registration or invitation workflow | Valid Academy context |
| PendingActivation → Active | Account owner or authorized workflow | Required verification complete |
| PendingActivation → Deactivated | Authorized workflow | Invitation cancelled or onboarding abandoned |
| Active → Suspended | Authorized administrator or security process | Suspension reason recorded |
| Active → Locked | Authentication infrastructure | Lockout policy triggered |
| Active → Deactivated | Authorized administrator | Deactivation policy satisfied |
| Suspended → Active | Authorized administrator | Suspension lifted |
| Locked → Active | Authentication infrastructure or authorized recovery | Lockout cleared |
| Locked → Suspended | Authorized administrator | Security investigation |
| Suspended → Deactivated | Authorized administrator | Deactivation policy satisfied |
| Locked → Deactivated | Authorized administrator | Deactivation policy satisfied |

### 3.4 Account Invariants

- PendingActivation accounts cannot perform normal authenticated operations.
- Suspended accounts cannot perform normal Academy operations.
- Locked accounts cannot authenticate through the locked authentication mechanism.
- Deactivated accounts cannot authenticate.
- Account state must be checked independently of token validity.
- Suspension must invalidate or block existing sessions according to security policy.
- Deactivation must revoke applicable sessions and credentials.
- Account suspension does not automatically suspend or delete the Person.
- Account deactivation does not delete academic records.
- Reactivation does not automatically restore revoked role assignments.
- Reactivation does not automatically activate a revoked membership.

### 3.5 Lockout Versus Suspension

Lockout is an authentication security mechanism.

Suspension is an administrative or security lifecycle decision.

Clearing a lockout must not override an administrative suspension.

An account is eligible for normal access only when all required conditions are satisfied.

## 4. Academy Membership Lifecycle

### 4.1 States

- Pending
- Active
- Suspended
- Revoked

### 4.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Activate
    Pending --> Revoked: Revoke
    Active --> Suspended: Suspend
    Active --> Revoked: Revoke
    Suspended --> Active: Reinstate
    Suspended --> Revoked: Revoke
    Revoked --> [*]
```

### 4.3 Transition Rules

| Transition | Actor | Conditions |
|---|---|---|
| Create → Pending | Registration or invitation workflow | Valid Academy account |
| Pending → Active | Authorized activation workflow | Verification and onboarding complete |
| Pending → Revoked | Authorized administrator | Invitation or onboarding cancelled |
| Active → Suspended | Authorized administrator | Valid suspension reason |
| Active → Revoked | Authorized administrator | Revocation policy satisfied |
| Suspended → Active | Authorized administrator | Suspension lifted |
| Suspended → Revoked | Authorized administrator | Revocation policy satisfied |

### 4.4 Membership Invariants

- One Academy account has at most one membership in its Academy.
- Pending membership does not authorize normal access.
- Suspended membership prevents normal access.
- Revoked membership permanently ends that membership instance.
- Rejoining after revocation requires a new controlled membership lifecycle.
- Membership revocation does not delete the account.
- Membership revocation does not delete Person or profiles.
- Membership suspension does not automatically erase role assignments.
- Membership activation does not automatically restore revoked assignments.
- Authorization requires an active account and active membership.

## 5. Role Lifecycle

### 5.1 States

- Active
- Inactive

### 5.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Active
    Active --> Inactive: Deactivate
    Inactive --> Active: Reactivate
```

### 5.3 Rules

- Only active roles may receive new assignments.
- Deactivating a role prevents new assignments.
- Existing assignments referencing an inactive role must not authorize operations.
- Reactivating a role does not automatically reactivate revoked assignments.
- Protected system roles require controlled changes.
- Role permission changes must invalidate relevant authorization caches.
- Role deletion must not destroy assignment history.
- Roles with historical assignments should normally be deactivated rather than physically deleted.

## 6. Role Assignment Lifecycle

### 6.1 States

- Pending
- Active
- Suspended
- Revoked
- Expired

### 6.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Approve and activate
    Pending --> Revoked: Reject or cancel
    Active --> Suspended: Suspend
    Active --> Revoked: Revoke
    Active --> Expired: EffectiveUntil reached
    Suspended --> Active: Reinstate
    Suspended --> Revoked: Revoke
    Suspended --> Expired: EffectiveUntil reached
    Expired --> [*]
    Revoked --> [*]
```

### 6.3 Transition Rules

| Transition | Actor | Conditions |
|---|---|---|
| Create → Pending | Authorized administrator | Delegation and scope valid |
| Pending → Active | Authorized administrator or approval workflow | Required approval complete |
| Pending → Revoked | Authorized administrator | Assignment rejected or cancelled |
| Active → Suspended | Authorized administrator | Valid reason |
| Active → Revoked | Authorized administrator | Revocation authorized |
| Active → Expired | Time-based evaluation | EffectiveUntil reached |
| Suspended → Active | Authorized administrator | Suspension lifted and effective period valid |
| Suspended → Revoked | Authorized administrator | Revocation authorized |
| Suspended → Expired | Time-based evaluation | EffectiveUntil reached |

### 6.4 Assignment Invariants

- Every assignment references one account, role, Academy, and scope.
- All referenced Academy-local entities must belong to the same Academy.
- Branch scope must resolve to a Branch in the same Academy.
- Resource scope must be validated by the owning module.
- Expired assignments are denied even if the expiration job has not executed.
- Suspended assignments do not authorize operations.
- Revoked assignments cannot be reactivated.
- A new assignment is required to grant the role again after revocation.
- Assignment history must remain available for audit and analytics.
- A role assignment cannot exceed the assigner's delegation.
- Revoking an assignment invalidates relevant authorization caches and sessions where necessary.

### 6.5 Expiration Enforcement

Expiration is enforced during authorization evaluation.

Background jobs are responsible for:

- Updating persisted assignment state.
- Publishing expiration events.
- Invalidating caches.
- Maintaining audit and reporting data.

A delayed background job must never extend an assignment's effective authority.

## 7. Authorization Delegation Lifecycle

### 7.1 States

- Pending
- Active
- Suspended
- Revoked
- Expired

### 7.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Approve
    Pending --> Revoked: Reject
    Active --> Suspended: Suspend
    Active --> Revoked: Revoke
    Active --> Expired: EffectiveUntil reached
    Suspended --> Active: Reinstate
    Suspended --> Revoked: Revoke
    Suspended --> Expired: EffectiveUntil reached
    Revoked --> [*]
    Expired --> [*]
```

### 7.3 Delegation Invariants

- Delegation must be Academy-local.
- Delegator must possess the authority being delegated.
- Delegation cannot exceed the delegator's role or scope.
- Delegation cannot grant protected ownership authority.
- Delegation must define allowed roles and scope restrictions.
- Expired or revoked delegation cannot authorize new assignments.
- Existing assignments remain governed by their own lifecycle.
- Revocation does not automatically revoke assignments created previously.
- All delegation transitions are audited.

## 8. Invitation Lifecycle

### 8.1 States

- Pending
- Sent
- Accepted
- Expired
- Revoked
- DeliveryFailed

### 8.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Sent: Notification accepted
    Pending --> Revoked: Cancel
    Sent --> Accepted: Valid acceptance
    Sent --> Expired: Expiration reached
    Sent --> Revoked: Revoke
    Sent --> DeliveryFailed: Delivery failure
    DeliveryFailed --> Sent: Retry delivery
    DeliveryFailed --> Revoked: Cancel
    Expired --> [*]
    Revoked --> [*]
    Accepted --> [*]
```

### 8.3 Invitation Creation

1. Administrator requests an invitation.
2. Academy context is validated.
3. Inviter authorization and delegation are validated.
4. Requested role and scope are validated.
5. The system checks for an existing account within the same Academy.
6. A secure invitation token is generated.
7. Only the token hash is persisted.
8. An invitation event is recorded.
9. Notification delivery is requested through the Notification contract.
10. The invitation becomes Sent after the delivery request is accepted according to the integration contract.

Notification acceptance does not necessarily mean the recipient opened or received the email.

### 8.4 Invitation Acceptance

1. Recipient opens the invitation.
2. The system resolves the invitation using the token hash.
3. Token validity, expiration, revocation, and Academy context are checked.
4. Recipient identity is verified.
5. Existing account resolution is performed inside the same Academy.
6. A new account is created only when appropriate.
7. Membership is activated according to policy.
8. Requested roles and scopes are revalidated.
9. Authorized role assignments are created.
10. People integration is invoked when a Person association or profile workflow is required.
11. Invitation is marked Accepted.
12. An audit event is recorded.
13. Relevant notifications are emitted.

### 8.5 Invitation Invariants

- Raw invitation tokens are never persisted.
- Tokens are single-use.
- Acceptance must be idempotent.
- Expired or revoked invitations cannot be accepted.
- Inviter authority is checked at creation and acceptance.
- Requested privileges are revalidated at acceptance.
- A stale invitation must not grant privileges after the inviter's authority has been revoked.
- Invitation acceptance cannot grant protected ownership authority.
- Existing accounts must not be duplicated.
- Existing verified account credentials must not be overwritten by invitation acceptance.
- Invitation acceptance does not imply teaching assignment or course enrollment.
- A delivery failure does not automatically revoke the invitation.
- Retry must not generate unintended duplicate accounts or role assignments.

### 8.6 Existing Account and New Account Cases

**New account**

- Recipient completes the required account activation process.
- Credentials are established through Academy Identity.
- Membership and authorized roles are established.
- People association is coordinated separately.

**Existing account in the same Academy**

- Recipient authenticates or completes the required verification challenge.
- Existing credentials remain unchanged.
- Invitation is associated with the existing account.
- Only authorized roles are assigned.
- Existing Student assignments are preserved unless explicitly revoked through a separate authorized operation.

**Account in another Academy**

- It is not treated as an existing local account.
- No cross-Academy identity association occurs.
- The recipient completes the local Academy account process.

## 9. Student Self-Registration Workflow

### 9.1 Preconditions

- Academy context is trusted.
- Academy is operational.
- Student self-registration is enabled.
- Registration policy permits the requested operation.
- Required anti-abuse and verification controls are satisfied.

### 9.2 Workflow

1. User submits registration details.
2. System validates Academy registration policy.
3. System performs privacy-preserving duplicate handling.
4. System creates a PendingActivation account.
5. System creates a Pending membership.
6. System initiates email verification if required.
7. User completes verification.
8. Account becomes Active.
9. Membership becomes Active.
10. Academy IAM applies the server-controlled Student role assignment.
11. People integration creates or associates the Person.
12. StudentProfile creation is initiated according to People workflow and registration policy.
13. Audit and integration events are recorded.

### 9.3 Rules

- Student role assignment is never client-controlled.
- Student registration cannot grant Instructor or Administrator roles.
- A duplicate registration must not create a second account.
- Public responses must not disclose account existence.
- Failed People integration must not silently create a false Person association.
- The workflow must support safe retries.
- Enrollment is not created by account registration.

## 10. Instructor Onboarding Workflow

### 10.1 Preconditions

- Academy is operational.
- Inviter is authorized to invite instructors.
- Inviter has authority over the requested scope.
- Instructor onboarding is permitted by Academy policy.

### 10.2 Workflow

1. Administrator enters the instructor's invitation details.
2. Academy IAM validates the inviter's authority.
3. System creates an Instructor invitation.
4. Notification is requested.
5. Recipient accepts the invitation.
6. Recipient proves control of the invitation destination.
7. System resolves whether an account already exists in this Academy.
8. If no account exists, a new Academy account is created.
9. If an account exists, the existing account is reused.
10. Account and membership eligibility are validated.
11. Instructor role assignment is created.
12. People creates or updates InstructorProfile.
13. PersonAccountLink is created or verified through People.
14. Existing Student role assignments are preserved.
15. Audit and integration events are recorded.

### 10.3 Rules

- Instructor privileges cannot be self-assigned.
- Existing credentials are not replaced.
- Student role is not automatically revoked.
- InstructorProfile does not create a teaching assignment.
- Invitation scope cannot exceed inviter authority.
- A Branch Administrator cannot invite an Instructor outside authorized Branch scope.
- Repeated acceptance cannot create duplicate accounts, memberships, profiles, or assignments.

## 11. Person-Account Association Lifecycle

People owns PersonAccountLink. This section defines the integration lifecycle.

### 11.1 States

- PendingVerification
- Active
- Detached

### 11.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> PendingVerification
    PendingVerification --> Active: Verify and associate
    PendingVerification --> Detached: Cancel
    Active --> Detached: Authorized detachment
    Detached --> PendingVerification: Reassociation request
```

### 11.3 Rules

- One Person can be linked to at most one Academy account.
- One Academy account can be linked to at most one Person.
- Matching email alone is insufficient proof of ownership.
- Verified authenticated account identity is the preferred basis for association.
- Manual duplicate resolution requires explicit authorization and audit.
- Detachment does not delete Person or Academy account.
- Reassociation must revalidate uniqueness and verification.
- No automatic Person merge is allowed.
- Historical academic records remain associated with their original domain identifiers.

## 12. Academy Security Policy Lifecycle

### 12.1 States

- Active
- Superseded

### 12.2 Rules

- Every operational Academy must have an effective security policy.
- A new policy supersedes the previous policy through an explicit transition.
- Platform security minimums cannot be weakened.
- Changes to authentication or session policy must be audited.
- Policy changes may require session invalidation or step-up authentication.
- Policy updates must be concurrency-safe.

## 13. Authentication Session Lifecycle

### 13.1 States

- Active
- Expired
- Revoked

### 13.2 Rules

- A session belongs to one Academy account.
- A session is valid only within its originating Academy.
- Session expiration must be enforced independently of background cleanup.
- Account suspension or deactivation revokes applicable sessions.
- Membership suspension or revocation prevents session use for normal operations.
- Security-sensitive changes may invalidate all sessions.
- Session revocation must take effect within the defined security consistency boundary.
- Expired and revoked sessions cannot be renewed.

## 14. Academy Provisioning and Initial Owner Workflow

Academy creation and lifecycle belong to Tenancy.

Academy IAM participates in the initialization workflow.

### 14.1 Provisioning Sequence

1. Tenancy creates the Academy registration.
2. Academy database is provisioned.
3. Academy database migrations are applied.
4. Academy IAM Identity persistence is initialized.
5. System permissions and protected roles are seeded.
6. Academy security policy is initialized.
7. An initial Academy Owner invitation is created through the controlled provisioning process.
8. Invitation delivery is requested.
9. Initial owner completes verification and activation.
10. Academy IAM creates the local account and protected ownership relationship.
11. Academy IAM reports readiness to the provisioning coordinator.
12. Academy becomes operational only when required provisioning conditions are satisfied.

### 14.2 Initial Owner Rules

- Initial owner establishment is a privileged bootstrap operation.
- It must not be exposed as an ordinary role-assignment endpoint.
- The bootstrap operation must be idempotent.
- A provisioning retry must not create multiple initial owners unintentionally.
- The initial owner must be auditable.
- The initial owner must complete required verification.
- Owner recovery must not rely solely on an inaccessible existing owner account.

### 14.3 Failure Handling

If database provisioning succeeds but IAM initialization fails:

- Academy must remain unavailable for normal operations.
- Provisioning state must indicate failure or pending recovery.
- The system must retry safely.
- No partial state may be represented as operational readiness.

If owner invitation delivery fails:

- Invitation state must remain recoverable.
- Delivery may be retried.
- Provisioning must expose the unresolved owner onboarding state.
- The system must not silently assign ownership to an arbitrary administrator.

## 15. Cross-Lifecycle Rules

| Event | Required Behavior |
|---|---|
| Account suspended | Block normal authentication and access; invalidate sessions |
| Account locked | Enforce lockout without overriding administrative suspension |
| Account deactivated | Revoke sessions; preserve Person and academic history |
| Membership suspended | Block normal Academy access |
| Membership revoked | End membership access; preserve account and history |
| Role revoked | Remove the role's authority; preserve other roles |
| Role deactivated | Existing assignments referencing it cannot authorize |
| Assignment expired | Deny immediately based on time |
| Delegation revoked | Prevent new delegated operations |
| Invitation revoked | Prevent acceptance |
| Person detached | Preserve account and Person independently |
| Academy suspended | Deny normal Academy operations through trusted Academy lifecycle enforcement |
| Academy reactivated | Do not automatically restore revoked account or membership state |

## 16. Concurrency and Idempotency

The following operations require explicit concurrency protection:

- Account creation.
- Account activation.
- Membership creation.
- Invitation acceptance.
- Role assignment.
- Last-owner protection.
- Delegation creation and revocation.
- Person-account association.
- Session revocation.
- Security policy updates.
- Initial Academy Owner bootstrap.

### 16.1 Invitation Acceptance

Acceptance must use an atomic state transition or equivalent concurrency control.

Only one successful acceptance may consume an invitation.

Retries after successful acceptance must return a consistent result without duplicating effects.

### 16.2 Role Assignment

The system must prevent concurrent requests from bypassing:

- Delegation limits.
- Scope restrictions.
- Protected ownership constraints.
- Duplicate assignment rules.

### 16.3 Idempotency

Externally retried commands must support idempotency keys where appropriate.

The same command must not create duplicate accounts, memberships, invitations, assignments, or Person associations.

## 17. Outbox, Inbox, and Reconciliation

Cross-module operations may involve:

- People.
- Notification.
- Audit.
- Tenancy.
- Control Plane directory projection.

The system must use reliable integration patterns.

### Outbox

- Persist domain changes and outgoing messages atomically where possible.
- Publish messages asynchronously.
- Retry transient failures.
- Record permanent failures for investigation.

### Inbox

- Detect duplicate message delivery.
- Process messages idempotently.
- Reject invalid Academy context.
- Preserve processing outcomes.

### Reconciliation

Periodic reconciliation should detect:

- Invitations stuck in delivery states.
- Account activation inconsistencies.
- Missing Person associations.
- Unpublished outbox messages.
- Unprocessed inbox messages.
- Stale Control Plane directory projections.
- Incomplete Academy provisioning.
- Expired assignments not yet reflected in persisted state.

Reconciliation must not bypass domain authorization rules.

## 18. Audit Requirements

The system must record:

- Account creation and activation.
- Account suspension and deactivation.
- Authentication success and failure.
- Membership transitions.
- Role creation and modification.
- Role assignment and revocation.
- Delegation changes.
- Invitation creation, acceptance, expiration, and revocation.
- Person association and detachment requests.
- Session revocation.
- Security policy changes.
- Ownership and recovery operations.
- Privileged authorization denials where security-relevant.

Audit records should include:

- Academy identifier.
- Actor identifier where known.
- Target identifier.
- Action.
- Previous and resulting state where appropriate.
- Timestamp.
- Correlation identifier.
- Reason or administrative justification where required.

Audit data must not contain passwords, raw tokens, MFA secrets, or recovery codes.

## 19. Required Lifecycle Tests

### Account

- Pending account cannot authenticate normally.
- Activation requires required verification.
- Suspended account cannot access the Academy.
- Locked account remains blocked until lockout is cleared.
- Clearing lockout does not bypass suspension.
- Deactivation revokes sessions.
- Reactivation does not restore revoked roles.

### Membership

- Pending membership cannot authorize.
- Suspended membership blocks normal access.
- Revoked membership cannot be reactivated.
- Account remains after membership revocation.
- Duplicate membership creation is prevented.

### Roles and Assignments

- Inactive role cannot authorize.
- Suspended assignment cannot authorize.
- Expired assignment is denied before background cleanup.
- Revoked assignment cannot be reactivated.
- Branch assignment cannot authorize another Branch.
- Resource scope requires owner-module validation.
- Delegation cannot exceed the delegator's authority.
- Concurrent role assignments cannot bypass protected ownership rules.

### Invitations

- Invalid token is rejected.
- Expired token is rejected.
- Revoked token is rejected.
- Token replay does not duplicate effects.
- Existing local account is reused.
- Existing credentials are preserved.
- Another Academy's account is not reused.
- Revoked inviter authority is revalidated at acceptance.
- Delivery retry does not duplicate invitation or account state.

### Student Registration

- Disabled registration is rejected.
- Student role is assigned by server policy.
- Client cannot request Instructor role.
- Duplicate registration does not create another account.
- Public responses do not disclose account existence.
- Failed People integration is recoverable.

### Instructor Onboarding

- Unauthorized invitation is rejected.
- Branch Administrator cannot invite outside authorized scope.
- Existing Student account is reused after verification.
- Existing Student role remains assigned.
- Instructor role is added independently.
- Instructor profile workflow is idempotent.
- No teaching assignment is created implicitly.

### Academy Isolation

- Account from Academy A cannot authenticate into Academy B.
- Token from Academy A cannot authorize Academy B operations.
- Role assignment from Academy A cannot authorize Academy B.
- Branch identifiers from another Academy are rejected.
- Academy suspension blocks normal IAM operations.

## 20. Open Decisions

1. Protected ownership representation.
2. Initial owner bootstrap principal.
3. Exact membership revocation and rejoining policy.
4. MFA requirements and recovery workflow.
5. Invitation expiration duration.
6. Whether selected invitations require additional approval.
7. Account retention and privacy erasure.
8. Last-owner recovery process.
9. Maximum session duration and revocation consistency.
10. Exact authorization cache invalidation guarantees.

These decisions must be recorded before implementation makes them permanent.

---

**End of Document**
