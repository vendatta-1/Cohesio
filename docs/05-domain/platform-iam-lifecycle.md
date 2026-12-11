# Platform IAM — Lifecycle and State Transitions

**Document ID:** COH-LIFECYCLE-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the lifecycle rules for Platform IAM domain entities.

It establishes:

- Platform Operator account lifecycle.
- Platform Role lifecycle.
- Platform Role Assignment lifecycle.
- Authorization Delegation lifecycle.
- Customer Data Access Grant lifecycle.
- Emergency Access Authorization lifecycle.
- Security-sensitive transitions and their audit requirements.

The lifecycle rules complement the Platform IAM SRS and domain model.

## 2. General Lifecycle Principles

1. Lifecycle transitions must be explicit.
2. Only authorized operations may change lifecycle state.
3. Every security-sensitive transition must be auditable.
4. Historical records must be preserved.
5. Expiration must be enforced independently of client behavior.
6. Revocation must take effect without waiting for expiration.
7. A parent entity's activation must not automatically activate its child assignments or grants.
8. An inactive operator cannot exercise otherwise valid assignments.
9. Authorization must be evaluated using current server-side state.
10. Invalid or ambiguous transitions must be rejected.

## 3. Platform Operator Lifecycle

### 3.1 States

| State | Meaning |
|---|---|
| PendingActivation | Account exists but has not completed authorized activation |
| Active | Operator may authenticate and exercise valid assignments |
| Suspended | Temporary security or administrative restriction |
| Deactivated | Operator account has been permanently disabled for ordinary operation |

### 3.2 State Transitions

```mermaid
stateDiagram-v2
    [*] --> PendingActivation
    PendingActivation --> Active: Activate
    PendingActivation --> Deactivated: Deactivate
    Active --> Suspended: Suspend
    Active --> Deactivated: Deactivate
    Suspended --> Active: Reactivate
    Suspended --> Deactivated: Deactivate
```

### 3.3 Transition Rules

**Create:**

- An authorized platform administrator creates the operator.
- The associated Identity account is provisioned.
- The operator starts in PendingActivation.
- No privileged role assignment becomes effective merely because the account exists.

**Activate:**

- An authorized activation workflow verifies the required identity and security prerequisites.
- The operator becomes Active.
- Authentication may be allowed.
- Existing assignments are evaluated independently.

**Suspend:**

- A security or administrative authority suspends the operator.
- New authenticated sessions are denied.
- Existing sessions and security credentials must be invalidated according to session policy.
- Existing assignments are preserved but cannot be exercised.

**Reactivate:**

- An authorized administrator reviews the reason for suspension.
- The operator becomes Active.
- Assignments are evaluated using their own current status and effective periods.
- Revoked or expired assignments remain ineffective.

**Deactivate:**

- The operator becomes Deactivated.
- Authentication and privileged operations are denied.
- Existing assignments are revoked or rendered permanently ineffective according to the chosen implementation policy.
- Historical assignments and audit records remain available.

### 3.4 Important Rules

- Suspension does not mean deletion.
- Deactivation does not erase identity history.
- Reactivation must never silently restore expired or revoked privileges.
- Identity lifecycle and role assignment lifecycle remain independent.

## 4. Platform Role Lifecycle

### 4.1 States

| State | Meaning |
|---|---|
| Active | Role may be assigned and evaluated |
| Inactive | Role cannot be newly assigned or used for authorization |

### 4.2 State Transitions

```mermaid
stateDiagram-v2
    [*] --> Active
    Active --> Inactive: Deactivate
    Inactive --> Active: Reactivate
```

### 4.3 Rules

1. Role creation produces an Active role.
2. Only authorized administrators may modify role composition.
3. Deactivating a role prevents new assignments.
4. Existing assignments referencing an inactive role must no longer authorize operations.
5. Reactivating a role does not restore revoked or expired assignments.
6. Changes to role permissions must be audited.
7. Changes must not introduce permissions outside the platform permission catalog.
8. System-defined roles require additional protection against accidental modification or deletion.

Role deletion is not part of ordinary lifecycle management. Deactivation preserves historical references.

## 5. Platform Role Assignment Lifecycle

### 5.1 States

| State | Meaning |
|---|---|
| Pending | Assignment has been created but is not yet effective |
| Active | Assignment is eligible for authorization |
| Suspended | Assignment is temporarily disabled |
| Revoked | Assignment has been permanently withdrawn |
| Expired | Assignment has passed its effective end |

### 5.2 State Transitions

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Activate
    Pending --> Revoked: Revoke
    Active --> Suspended: Suspend
    Active --> Revoked: Revoke
    Active --> Expired: Expire
    Suspended --> Active: Reactivate
    Suspended --> Revoked: Revoke
    Suspended --> Expired: Expire
```

### 5.3 Rules

**Create:**

- The assigning operator must have the required delegation authority.
- The target operator must exist.
- The role must be active.
- The target scope must exist and be valid.
- The assignment must respect any required approval workflow.
- The assignment records its creator and effective period.

**Activate:**

- Required approvals must be completed.
- The effective start time must have been reached.
- The target operator must be eligible.
- The role and scope must remain valid.

**Suspend:**

- An authorized operator may suspend the assignment.
- The assignment becomes ineffective immediately.
- Its history remains preserved.

**Reactivate:**

- An authorized operator may reactivate a suspended assignment.
- The original effective period remains authoritative unless an explicit amendment workflow is used.
- A revoked or expired assignment cannot be reactivated.

**Revoke:**

- Revocation permanently ends the assignment.
- It cannot be reversed.
- A new assignment is required if the privilege is needed again.

**Expire:**

- Expiration occurs when EffectiveUntil is reached.
- Expired assignments cannot authorize operations.
- Expiration must not depend on a scheduled background job running on time; authorization checks must enforce the effective period.

### 5.4 Effective Authorization

An assignment is eligible only when all of the following are true:

- Assignment status is Active.
- Current time is within its effective period.
- Operator status is Active.
- Role status is Active.
- Permission belongs to the role.
- Requested operation matches the permission.
- Requested resource is within the assignment scope.
- Applicable business policies allow the operation.

An Active assignment alone does not guarantee authorization.

## 6. Authorization Delegation Lifecycle

### 6.1 States

| State | Meaning |
|---|---|
| Pending | Delegation awaiting activation or approval |
| Active | Delegate may assign only the permitted roles and scopes |
| Suspended | Delegated authority is temporarily disabled |
| Revoked | Delegated authority has been permanently withdrawn |
| Expired | Delegation validity period has ended |

### 6.2 State Transitions

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Activate
    Pending --> Revoked: Revoke
    Active --> Suspended: Suspend
    Active --> Revoked: Revoke
    Active --> Expired: Expire
    Suspended --> Active: Reactivate
    Suspended --> Revoked: Revoke
    Suspended --> Expired: Expire
```

### 6.3 Rules

1. The delegator must have the authority being delegated.
2. The delegation cannot exceed the delegator's role or scope authority.
3. Delegation must identify the allowed role and scope boundary.
4. Delegation must have a defined effective period.
5. Revocation immediately prevents future assignments through that delegation.
6. Existing assignments created through a delegation require independent review or revocation.
7. Revoking a delegation does not silently erase historical assignments.
8. An assignment created under a delegation must preserve the delegation reference for audit.
9. A delegation cannot authorize the delegate to further delegate unless explicitly permitted.
10. Expired delegation cannot be used to create new assignments.

### 6.4 Delegation and Existing Assignments

Revoking delegation and revoking assignments are separate operations.

The initial policy is:

- Revoking delegation prevents future use.
- Existing assignments remain independently evaluated.
- A security policy may revoke related assignments when required.
- Such revocation must be an explicit operation with its own audit record.

This avoids silently changing unrelated assignments while preserving the ability to respond to privilege escalation.

## 7. Customer Data Access Grant Lifecycle

### 7.1 States

| State | Meaning |
|---|---|
| Requested | Operator has submitted an access request |
| PendingApproval | Request is awaiting required approval |
| Approved | Approval is complete but access is not yet active |
| Active | Access is currently authorized within the grant boundary |
| Expired | Access period has ended |
| Revoked | Access has been withdrawn |
| Rejected | Request has been denied |

### 7.2 State Transitions

```mermaid
stateDiagram-v2
    [*] --> Requested
    Requested --> PendingApproval
    Requested --> Rejected
    PendingApproval --> Approved
    PendingApproval --> Rejected
    Approved --> Active: Effective time reached
    Approved --> Revoked: Revoke
    Active --> Expired: Expire
    Active --> Revoked: Revoke
```

### 7.3 Request Rules

A request must contain:

- Requesting operator.
- Target Tenant.
- Target Academy.
- Resource boundary.
- Requested operations.
- Business justification.
- Required duration.
- Relevant support case or incident reference where applicable.

The system must validate that the Academy belongs to the specified Tenant.

The requested resource boundary must be as narrow as reasonably possible.

### 7.4 Approval Rules

1. The requester must possess the request permission.
2. The approver must possess the approval permission.
3. The approver must have authority over the requested target and access category.
4. The requester must not approve their own request under the ordinary approval workflow.
5. Approval must not broaden the requested resource boundary without an explicit amended request.
6. Approval must record the approver and decision timestamp.
7. A rejected request cannot be activated.
8. A request must not become active merely because approval was recorded if its effective time has not arrived.

### 7.5 Activation Rules

Before activation, the system must verify:

- The requesting operator is Active.
- The grant is Approved.
- The current time is within the grant period.
- The grant has not been revoked.
- The target Tenant and Academy are eligible for the requested operation.
- The grant's resource boundary and operation list are valid.
- The access-enforcement mechanism is available.

If any required condition fails, access must be denied.

### 7.6 Expiration and Revocation

- Expiration is mandatory.
- Expiration must be enforced at the point of use.
- Revocation takes effect immediately.
- An expired or revoked grant cannot be reactivated.
- A new request is required for additional access.
- Historical grant records remain preserved.

### 7.7 Access Recording

Each access operation performed under a grant must produce an auditable record containing, where applicable:

- Grant identifier.
- Operator identifier.
- Target Tenant and Academy.
- Resource accessed.
- Operation performed.
- Timestamp.
- Outcome.
- Correlation or request identifier.

Sensitive customer content and credentials must not be copied into audit records.

## 8. Emergency Access Lifecycle

### 8.1 States

| State | Meaning |
|---|---|
| Requested | Emergency access has been requested |
| PendingApproval | Awaiting approval where normal emergency approval is available |
| Approved | Emergency authorization approved |
| Active | Emergency access is currently usable |
| Expired | Emergency access period has ended |
| Revoked | Emergency access has been withdrawn |
| Rejected | Emergency request denied |
| ReviewPending | Access ended and requires post-event review |
| Reviewed | Post-event review completed |

### 8.2 State Transitions

```mermaid
stateDiagram-v2
    [*] --> Requested
    Requested --> PendingApproval
    Requested --> Approved: Authorized emergency procedure
    Requested --> Rejected
    PendingApproval --> Approved
    PendingApproval --> Rejected
    Approved --> Active
    Active --> Expired
    Active --> Revoked
    Expired --> ReviewPending
    Revoked --> ReviewPending
    ReviewPending --> Reviewed
```

### 8.3 Request Rules

An emergency request must include:

- Requesting operator.
- Target Tenant and Academy.
- Incident reference.
- Emergency justification.
- Minimum resource boundary.
- Required operations.
- Requested duration.

### 8.4 Activation Rules

1. The operator must authenticate successfully.
2. The operator must be eligible for emergency access.
3. The emergency procedure must authorize the activation.
4. The target must be valid.
5. The resource boundary must be explicit.
6. The expiration must be mandatory.
7. Activation must generate an immediate security event.

### 8.5 Emergency Constraints

- Emergency access must not create permanent Platform Role Assignments.
- Emergency access must not bypass authentication.
- Emergency access must not bypass audit recording.
- Emergency access must not authorize unrelated resources.
- Emergency access must not continue beyond its expiration.
- Revocation must be supported immediately.
- The access must be reviewed after termination.

### 8.6 Post-Event Review

A review must establish:

- Why emergency access was necessary.
- Whether the requested scope was appropriate.
- What operations were performed.
- Whether the access was used within policy.
- Whether any security incident occurred.
- Whether corrective action is necessary.

The reviewer must not be the requesting operator whenever an independent reviewer is available and required by policy.

## 9. Cross-Entity Lifecycle Rules

### 9.1 Operator Suspension

When an operator is suspended:

- Authentication is denied.
- Existing sessions are invalidated according to security policy.
- Role assignments remain historically intact but cannot be exercised.
- Delegations issued by that operator must be reviewed.
- Active customer-data grants requested by that operator must be reviewed and may be revoked.
- Active emergency authorizations requested by that operator must be terminated unless an authorized incident procedure explicitly transfers responsibility.

### 9.2 Operator Deactivation

When an operator is deactivated:

- Authentication is permanently disabled for ordinary use.
- Existing role assignments become ineffective.
- Delegations issued by the operator must be reviewed and normally revoked.
- Active access grants requested by the operator must be revoked or transferred through an explicit authorized process.
- Historical activity remains auditable.

### 9.3 Role Deactivation

When a role is deactivated:

- New assignments using that role are prohibited.
- Existing assignments referencing that role become ineffective.
- Reactivation does not override revoked or expired assignments.
- Role permission history must remain available.

### 9.4 Tenant or Academy Lifecycle Changes

When a Tenant or Academy becomes suspended, archived, or otherwise unavailable:

- Platform operations must respect Tenancy lifecycle rules.
- Existing scoped assignments do not override target lifecycle restrictions.
- Customer data access must be re-evaluated.
- Access to a suspended Academy must not be inferred from a previously valid grant.
- Any exceptional operational recovery must use an explicitly authorized operational workflow.

### 9.5 Grant and Assignment Independence

- A Platform Role Assignment does not create a Customer Data Access Grant.
- A Customer Data Access Grant does not create a Platform Role Assignment.
- Emergency authorization does not create either a permanent role assignment or ordinary access grant.
- Each authorization mechanism has its own lifecycle and audit trail.

## 10. Concurrency and Reliability

Security-sensitive lifecycle transitions must be safe under concurrent requests.

Examples:

- Two administrators attempting to revoke the same grant.
- A grant expiring while an access request is being processed.
- An operator being suspended while a privileged operation is in progress.
- Two administrators modifying the same role composition.
- Delegation being revoked while a new assignment is being created.

The implementation must use appropriate concurrency control, transaction boundaries, idempotency, and server-side state validation.

An operation must not succeed using stale authorization state when a relevant revocation or suspension has already taken effect.

For operations that cross module or database boundaries, the system must use reliable integration patterns rather than assuming a distributed ACID transaction.

## 11. Audit Requirements

The following transitions require audit records:

- Operator creation, activation, suspension, reactivation, and deactivation.
- Role creation, modification, and deactivation.
- Role assignment creation, activation, suspension, revocation, and expiration.
- Delegation creation, activation, suspension, revocation, and expiration.
- Customer Data Access Grant request, approval, rejection, activation, use, revocation, and expiration.
- Emergency access request, approval, activation, use, revocation, expiration, and review.
- Failed privileged operations and relevant authorization denials.

Audit records must identify the actor, target, operation, timestamp, outcome, and correlation context where applicable.

Audit records must not store passwords, MFA secrets, tokens, or unnecessary customer content.

## 12. Implementation Notes

1. Lifecycle transitions should be modeled as explicit application commands.
2. Domain invariants must be enforced in domain and application layers.
3. Time-based expiration must be checked during authorization, not only through background processing.
4. Background workers may update expired states for reporting and lifecycle visibility.
5. Security-sensitive transitions should use optimistic concurrency or equivalent protection.
6. Integration events should be published reliably through an outbox where cross-module synchronization is required.
7. Audit persistence must be reliable and protected independently of ordinary operator privileges.
8. Authorization caches must have revocation-aware invalidation or short, explicitly defined validity windows.

## 13. Open Decisions

1. Exact privileged session timeout and reauthentication requirements.
2. Whether approved customer-data grants activate automatically at EffectiveFrom or require a separate activation step.
3. Exact approval policy for read-only versus write access.
4. Whether customer approval is mandatory for selected access categories.
5. Emergency approval behavior when the approval service is unavailable.
6. Exact concurrency strategy for high-risk operations.
7. Whether operator deactivation automatically revokes all assignments or permanently disables them while preserving historical state.
8. Exact post-event review deadline and escalation policy.
9. Whether emergency access may include export operations and under what controls.

## 14. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM lifecycle model |
