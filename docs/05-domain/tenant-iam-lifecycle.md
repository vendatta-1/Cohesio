# Tenant Administration IAM — Lifecycle and State Transitions

**Document ID:** COH-LIFECYCLE-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines lifecycle states, valid transitions, transition guards, invariants, and failure handling for Tenant Administration IAM.

It covers:

- Tenant Account.
- Tenant Membership.
- Tenant Role.
- Tenant Role Assignment.
- Authorization Delegation.
- Tenant Administrator Invitation.
- Academy Administrator Provisioning Request.
- Tenant Administrative Security Policy.

The lifecycle model is independent of Platform IAM and Academy IAM.

## 2. Lifecycle Principles

1. Every lifecycle transition must be explicit.
2. Every privileged transition must be authorized.
3. Lifecycle state must be evaluated server-side.
4. Account state and membership state are independent.
5. Membership state and role assignment state are independent.
6. Role assignment state and delegation state are independent.
7. Invitation state does not represent account state.
8. Provisioning request state does not represent Academy account state.
9. Revocation must prevent future use of the revoked authorization.
10. Historical transitions must remain auditable.
11. Parent lifecycle changes must not silently erase child lifecycle state.
12. Failed cross-context operations must be recoverable without duplicate side effects.

## 3. Tenant Account Lifecycle

### 3.1 States

| State | Meaning |
|---|---|
| PendingActivation | Account exists but activation requirements are incomplete. |
| Active | Account may authenticate subject to security controls and membership authorization. |
| Suspended | Account authentication is blocked temporarily. |
| Deactivated | Account is permanently disabled for ordinary use. |

### 3.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> PendingActivation
    PendingActivation --> Active: Activate
    PendingActivation --> Deactivated: Cancel
    Active --> Suspended: Suspend
    Suspended --> Active: Reactivate
    Active --> Deactivated: Deactivate
    Suspended --> Deactivated: Deactivate
```

### 3.3 Transition Rules

**Create Account**

- Initial state: PendingActivation.
- Requires a valid registration or accepted invitation.
- Requires an Identity user reference.
- Must not automatically create unrestricted Tenant Memberships.

**Activate Account**

- PendingActivation → Active.
- Requires required verification and activation steps.
- Must record activation timestamp.
- Must emit `TenantAccountActivated`.

**Suspend Account**

- Active → Suspended.
- Requires an authorized security or administrative operation.
- Must revoke or invalidate active sessions.
- Must not delete memberships or role assignment history.
- Must emit `TenantAccountSuspended`.

**Reactivate Account**

- Suspended → Active.
- Requires authorized reactivation.
- Must verify that no mandatory security restriction remains.
- Does not automatically reactivate suspended memberships or role assignments.
- Must emit `TenantAccountActivated` or a dedicated reactivation event.

**Deactivate Account**

- PendingActivation → Deactivated.
- Active → Deactivated.
- Suspended → Deactivated.
- Requires an authorized deactivation or account closure process.
- Must invalidate sessions and block future authentication.
- Must preserve historical memberships and administrative records.

### 3.4 Forbidden Transitions

- Deactivated → Active through ordinary reactivation.
- Deactivated → PendingActivation.
- Suspended → Active when a mandatory security restriction remains unresolved.

Account recreation or recovery after deactivation must use a separately authorized process and must not reuse the old account identifier.

## 4. Tenant Membership Lifecycle

### 4.1 States

| State | Meaning |
|---|---|
| Pending | Membership has been initiated but is not active. |
| Active | Membership grants eligibility for authorization evaluation. |
| Suspended | Membership is temporarily blocked. |
| Revoked | Membership has been permanently withdrawn. |

### 4.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Activate
    Pending --> Revoked: Revoke
    Active --> Suspended: Suspend
    Suspended --> Active: Reactivate
    Active --> Revoked: Revoke
    Suspended --> Revoked: Revoke
```

### 4.3 Transition Rules

**Create Membership**

- Initial state: Pending.
- Requires an existing Tenant Account or an invitation acceptance workflow capable of establishing one.
- Requires a valid Tenant reference.
- Requires authorized membership creation.
- Must not automatically grant every Tenant permission.

**Activate Membership**

- Pending → Active.
- Requires account state Active.
- Requires successful invitation acceptance or approved administrative activation.
- Requires applicable Tenant lifecycle eligibility.
- Must emit `TenantMembershipActivated`.

**Suspend Membership**

- Active → Suspended.
- Requires authorized administrative or security action.
- Must immediately make the membership ineligible for authorization.
- Must not suspend other memberships belonging to the same Tenant Account.
- Must preserve role assignments and audit history.

**Reactivate Membership**

- Suspended → Active.
- Requires authorized reactivation.
- Requires Tenant Account Active.
- Requires Tenant eligibility.
- Does not automatically reactivate suspended or expired role assignments.

**Revoke Membership**

- Pending → Revoked.
- Active → Revoked.
- Suspended → Revoked.
- Requires an authorized revocation operation.
- Must invalidate authorization associated with the membership.
- Must revoke or invalidate outstanding invitations associated with the membership where applicable.
- Must preserve historical assignments and events.

### 4.4 Final Administrative Authority Protection

The system must prevent ordinary operations from removing the final required Tenant ownership or administrative authority.

Before revocation or suspension, the system must evaluate whether another valid administrative authority remains.

If no valid authority remains:

- Reject the ordinary operation, or
- Require an approved ownership transfer or recovery workflow.

A Tenant Account having several memberships does not mean another Tenant's administrators can replace the missing authority.

## 5. Tenant Role Lifecycle

### 5.1 States

| State | Meaning |
|---|---|
| Active | Role may receive new assignments and participate in authorization. |
| Inactive | Role is unavailable for new assignments and authorization. |

### 5.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Active
    Active --> Inactive: Deactivate
    Inactive --> Active: Reactivate
```

### 5.3 Transition Rules

**Create Role**

- Initial state: Active.
- Requires permission to manage Tenant roles.
- Role origin must be SystemDefined or TenantDefined.
- TenantDefined roles must belong to exactly one Tenant.
- All permission identifiers must exist in the platform permission catalog.

**Deactivate Role**

- Active → Inactive.
- Requires role management authority.
- Prevents new assignments.
- Existing assignments become ineligible for authorization while the role is inactive.
- Existing assignments are retained for history.
- Must invalidate affected authorization caches.

**Reactivate Role**

- Inactive → Active.
- Requires role management authority.
- Requires validation of current role permissions and applicable policy.
- Does not automatically reactivate expired, suspended, or revoked assignments.

### 5.4 Role Modification Rules

Role permission changes must:

- Be authorized.
- Be validated against protected permission policies.
- Be audited.
- Increment role version or equivalent concurrency metadata.
- Trigger authorization cache invalidation.
- Take effect according to the defined authorization consistency policy.

Protected SystemDefined roles cannot be modified by ordinary Tenant administrators.

## 6. Tenant Role Assignment Lifecycle

### 6.1 States

| State | Meaning |
|---|---|
| Pending | Assignment has been created but is not yet effective. |
| Active | Assignment is currently eligible for authorization. |
| Suspended | Assignment is temporarily disabled. |
| Revoked | Assignment has been permanently withdrawn. |
| Expired | Assignment has passed its effective-until timestamp. |

### 6.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Activate
    Pending --> Revoked: Revoke
    Active --> Suspended: Suspend
    Suspended --> Active: Reactivate
    Active --> Revoked: Revoke
    Suspended --> Revoked: Revoke
    Active --> Expired: EffectiveUntil reached
    Pending --> Expired: Expiration reached
    Suspended --> Expired: Expiration reached
```

### 6.3 Transition Rules

**Create Assignment**

- Initial state: Pending when activation is not immediate, otherwise Active after validation.
- Requires an active or eligible membership.
- Requires a valid role.
- Requires an explicit scope.
- Requires scope ownership validation.
- Requires sufficient delegation authority.
- Requires valid effective dates.
- Must record the assigning membership.

**Activate Assignment**

- Pending → Active.
- Requires the membership to be Active.
- Requires the account to be Active.
- Requires the role to be Active.
- Requires the scope to remain valid.
- Requires effective-from time to have been reached.
- Must emit an activation event.

**Suspend Assignment**

- Active → Suspended.
- Requires authorized administrative or security action.
- Must immediately remove its authorization contribution.
- Must preserve assignment history.

**Reactivate Assignment**

- Suspended → Active.
- Requires authorized reactivation.
- Requires account, membership, role, and scope to remain eligible.
- Requires the effective period to remain valid.
- Does not permit reactivation after expiration.

**Revoke Assignment**

- Pending → Revoked.
- Active → Revoked.
- Suspended → Revoked.
- Requires authorized revocation.
- Must prevent future authorization through that assignment.
- Must preserve its original role, scope, and assignment history.

**Expire Assignment**

- Pending → Expired.
- Active → Expired.
- Suspended → Expired.
- Occurs when the effective-until timestamp is reached.
- Expiration must be enforced during authorization evaluation even if background processing is delayed.

### 6.4 Authorization Eligibility

A role assignment contributes permissions only when all required conditions are true:

1. Tenant Account is Active.
2. Tenant Membership is Active.
3. Tenant Role is Active.
4. Role Assignment is Active.
5. Effective-from has been reached.
6. Effective-until has not been reached.
7. Scope is valid.
8. Tenant and Academy lifecycle restrictions permit the operation.
9. Applicable permission and business policy checks succeed.

A valid role assignment alone is never sufficient to authorize a request.

## 7. Authorization Delegation Lifecycle

### 7.1 States

| State | Meaning |
|---|---|
| Pending | Delegation has been created but awaits activation or approval. |
| Active | Delegated authority may be exercised. |
| Suspended | Delegation is temporarily blocked. |
| Revoked | Delegation has been permanently withdrawn. |
| Expired | Delegation has reached its effective-until timestamp. |

### 7.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Active: Activate
    Pending --> Revoked: Revoke
    Active --> Suspended: Suspend
    Suspended --> Active: Reactivate
    Active --> Revoked: Revoke
    Suspended --> Revoked: Revoke
    Active --> Expired: Expiration reached
    Pending --> Expired: Expiration reached
    Suspended --> Expired: Expiration reached
```

### 7.3 Transition Rules

**Create Delegation**

- Requires an Active granting membership.
- Requires authority to delegate.
- Must define permitted roles and scope constraints.
- Must not grant authority exceeding the grantor's own delegation limits.
- May require approval according to Tenant policy.

**Activate Delegation**

- Requires the grantor and recipient to remain eligible.
- Requires the delegated role and scope restrictions to remain valid.
- Requires approval if configured.

**Suspend Delegation**

- Immediately blocks new operations relying on the delegation.
- Does not automatically revoke role assignments previously granted through it.
- Existing assignments must be evaluated independently.

**Reactivate Delegation**

- Requires revalidation of the grantor's authority.
- Requires the original delegation limits to remain valid.
- Does not restore expired or revoked assignments.

**Revoke Delegation**

- Permanently prevents future use of the delegation.
- Preserves its historical record.
- Does not automatically revoke existing assignments unless a separately defined revocation policy requires it.

**Expire Delegation**

- Occurs when its effective-until timestamp is reached.
- Prevents new operations relying on the delegation.

### 7.4 Delegation Chain

Delegation must not become an unrestricted chain of privilege escalation.

The system must ensure:

- A delegator cannot delegate permissions they do not hold authority to delegate.
- Delegated scope cannot exceed the grantor's permitted scope.
- Delegated roles must be explicitly permitted.
- A delegation cannot outlive a required parent authority without an explicitly approved policy.
- Revocation and expiration are enforced at authorization time.

## 8. Tenant Administrator Invitation Lifecycle

### 8.1 States

| State | Meaning |
|---|---|
| Pending | Invitation has been created but not yet delivered or accepted. |
| Sent | Invitation delivery has been initiated. |
| Accepted | Intended recipient successfully accepted the invitation. |
| Expired | Invitation validity period has ended. |
| Revoked | Invitation has been withdrawn. |
| DeliveryFailed | Invitation delivery failed and requires retry or intervention. |

### 8.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Sent: Dispatch
    Pending --> Revoked: Revoke
    Sent --> Accepted: Accept
    Sent --> Expired: Expiration reached
    Sent --> Revoked: Revoke
    Sent --> DeliveryFailed: Delivery failure
    DeliveryFailed --> Sent: Retry succeeds
    DeliveryFailed --> Expired: Expiration reached
    DeliveryFailed --> Revoked: Revoke
```

### 8.3 Transition Rules

**Create Invitation**

- Requires an Active inviter membership.
- Requires explicit invitation permission.
- Requires delegation authority for all proposed initial assignments.
- Requires a valid Tenant.
- Must generate a cryptographically secure token.
- Must persist only the token hash.
- Must define expiration.
- Must emit an invitation-created event.

**Dispatch Invitation**

- Pending → Sent.
- Delivery must use an approved communication mechanism.
- Delivery attempts must be tracked.
- The raw token must not appear in logs.

**Accept Invitation**

- Sent → Accepted.
- Requires a valid token.
- Requires token expiration not to have passed.
- Requires token verification.
- Must be processed idempotently.
- Must create or associate the intended Tenant Account.
- Must establish the Tenant Membership.
- Must apply validated initial role assignments.
- Must not create an Academy account.

**Delivery Failure**

- Sent → DeliveryFailed.
- Must preserve the invitation.
- Must allow controlled retry.
- Must not create duplicate invitations or memberships.

**Retry Delivery**

- DeliveryFailed → Sent.
- Requires the invitation to remain valid.
- Must use the same logical invitation.
- Must not generate an additional active invitation unintentionally.

**Expire Invitation**

- Sent → Expired.
- Pending → Expired.
- DeliveryFailed → Expired.
- Prevents future acceptance.

**Revoke Invitation**

- Pending → Revoked.
- Sent → Revoked.
- DeliveryFailed → Revoked.
- Immediately prevents future acceptance.

### 8.4 Acceptance Concurrency

If two acceptance requests arrive concurrently:

- Only one may successfully consume the invitation.
- The other must receive a safe already-consumed result.
- Membership creation must not be duplicated.
- Initial role assignments must not be duplicated.
- The acceptance operation must be atomic within the Control Plane database boundary.

## 9. Academy Administrator Provisioning Request Lifecycle

### 9.1 States

| State | Meaning |
|---|---|
| Pending | Request created but not submitted. |
| Submitted | Request dispatched to target Academy IAM. |
| Accepted | Academy IAM accepted the provisioning request. |
| Rejected | Academy IAM rejected the request. |
| Failed | Request failed due to a processing or integration error. |
| Expired | Request exceeded its allowed processing lifetime. |
| Cancelled | Request was cancelled before completion. |

### 9.2 State Diagram

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Submitted: Dispatch
    Pending --> Cancelled: Cancel
    Submitted --> Accepted: Academy IAM accepts
    Submitted --> Rejected: Academy IAM rejects
    Submitted --> Failed: Integration failure
    Submitted --> Expired: Processing timeout
    Submitted --> Cancelled: Cancel if still cancellable
    Failed --> Submitted: Retry after reconciliation
    Failed --> Expired: Expiration reached
    Failed --> Cancelled: Cancel
```

### 9.3 Transition Rules

**Create Request**

- Requires an Active Tenant Account.
- Requires an Active Tenant Membership.
- Requires Academy provisioning permission.
- Requires Academy scope authorization.
- Requires target Academy ownership validation.
- Requires a valid requested Academy role.
- Must create an idempotency identity.
- Must record the initiator and correlation identifiers.

**Submit Request**

- Pending → Submitted.
- Uses the integration contract owned by Academy IAM.
- Must use reliable message delivery.
- Must not assume successful delivery means successful account creation.

**Accept Request**

- Submitted → Accepted.
- Occurs only after an authoritative response from Academy IAM.
- Records the external request reference.
- Does not imply that the Academy account is already activated.
- Does not grant Academy permissions inside Tenant IAM.

**Reject Request**

- Submitted → Rejected.
- Occurs when Academy IAM explicitly rejects the request.
- Must record a safe failure classification.
- Must not expose unnecessary internal Academy security details.

**Fail Request**

- Submitted → Failed.
- Occurs after an integration or processing failure.
- Must preserve correlation and idempotency identifiers.
- Must distinguish known failure from unknown remote outcome.

**Retry Request**

- Failed → Submitted.
- Requires reconciliation when the previous remote outcome is unknown.
- Must reuse the same logical idempotency identity.
- Must not produce duplicate Academy invitations.

**Expire Request**

- Pending → Expired.
- Submitted → Expired.
- Failed → Expired.
- Expiration does not automatically cancel an already accepted Academy invitation.

**Cancel Request**

- Pending → Cancelled.
- Submitted → Cancelled only if the target Academy IAM confirms cancellation or the request is otherwise known to be cancellable.
- A locally cancelled request must not be interpreted as proof that an already accepted Academy invitation was revoked.

### 9.4 Remote Outcome Reconciliation

If Control Plane loses communication after sending a provisioning request:

1. Preserve the request in its current recoverable state.
2. Query Academy IAM using the external request reference or idempotency identity.
3. Determine whether the target accepted, rejected, or did not process the request.
4. Update the local request according to the authoritative outcome.
5. Retry only when duplicate side effects are prevented.

A timeout is not proof of failure.

## 10. Tenant Security Policy Lifecycle

### 10.1 States

| State | Meaning |
|---|---|
| Active | Policy version is currently enforced. |
| Superseded | A newer policy version has replaced it. |

### 10.2 Transition Rules

**Create Policy**

- Requires an authorized initial configuration or platform provisioning operation.
- Must validate all values against platform constraints.
- Must establish a version.

**Update Policy**

- Requires security administration permission.
- Must validate the complete proposed configuration.
- Must record the actor and reason.
- Must create a new policy version.
- Must not silently weaken mandatory platform security controls.

**Supersede Policy**

- Occurs when a new valid policy version becomes active.
- The previous version remains available for audit and historical interpretation.

## 11. Cross-Entity Lifecycle Rules

### 11.1 Account Suspension

When a Tenant Account is suspended:

- Authentication is blocked.
- Active sessions are invalidated.
- Its memberships remain recorded.
- Its role assignments remain recorded.
- No operation relying on the account may be authorized.
- Its invitations and provisioning requests are not automatically treated as accepted or cancelled.
- Reauthorization is required after reactivation.

### 11.2 Membership Suspension

When a Tenant Membership is suspended:

- Only that Tenant context is blocked.
- Other memberships belonging to the same Tenant Account remain independently evaluated.
- Role assignments remain recorded.
- No role assignment under the suspended membership can authorize operations.

### 11.3 Membership Revocation

When a Tenant Membership is revoked:

- All assignments under that membership become ineligible for authorization.
- Delegations granted through that membership cannot authorize new operations.
- Outstanding invitations initiated by the membership must be evaluated under the invitation policy.
- Historical records remain available according to retention rules.

### 11.4 Role Deactivation

When a Tenant Role is deactivated:

- New assignments are blocked.
- Existing assignments remain recorded.
- Existing assignments referencing the inactive role become ineligible for authorization.
- Authorization caches are invalidated.

### 11.5 Tenant Suspension

When Tenancy reports that a Tenant is suspended:

- Tenant administrative operations are restricted according to platform policy.
- Ordinary Tenant administration is denied.
- Explicit recovery, billing, and support-related operations may remain available through separately defined permissions and policies.
- Tenant IAM does not change the Tenant lifecycle itself.

### 11.6 Academy Suspension

When Tenancy reports that an Academy is suspended or inactive:

- Academy-scoped administrative operations are restricted.
- The Tenant Membership remains unchanged.
- Tenant-scoped operations remain independently evaluated.
- Existing provisioning requests must follow the applicable provisioning policy.

### 11.7 Subscription Status Changes

Subscription and Billing owns subscription state.

A subscription becoming PastDue, Suspended, Expired, or Active does not directly change Tenant Account or Membership lifecycle.

Tenant IAM must evaluate applicable commercial restrictions through authoritative policy and integration contracts.

### 11.8 Delegation Revocation

Revoking a delegation:

- Prevents new assignments through that delegation.
- Preserves assignments already created.
- Does not automatically revoke those assignments unless a separate policy explicitly requires it.
- Requires all subsequent assignment changes to be independently authorized.

## 12. Audit Requirements

Every lifecycle transition must produce an auditable record containing, where applicable:

- Actor identity.
- Tenant context.
- Membership context.
- Target entity.
- Previous state.
- New state.
- Operation.
- Timestamp.
- Correlation identifier.
- Reason or administrative justification.
- Outcome.
- Approval reference when applicable.

Audit records must not contain:

- Passwords.
- Password hashes.
- Raw invitation tokens.
- MFA secrets.
- Recovery codes.
- Session secrets.
- Academy credentials.
- Unnecessary sensitive personal information.

## 13. Concurrency and Transaction Rules

1. Aggregate state transitions must use optimistic concurrency or equivalent protection.
2. Invitation acceptance must be atomic within the Control Plane database.
3. Duplicate invitation acceptance must not create duplicate memberships.
4. Role assignment changes must prevent conflicting concurrent operations.
5. Membership revocation must invalidate authorization state.
6. Role permission changes must invalidate affected authorization caches.
7. Academy provisioning must use Outbox/Inbox integration.
8. Duplicate messages must be safe to process.
9. Unknown remote outcomes must be reconciled before retry.
10. No distributed ACID transaction is assumed across Control Plane and Academy databases.

## 14. Failure Handling

### 14.1 Authorization Service Unavailable

- Privileged operations fail closed.
- Cached authorization may only be used under an explicitly approved consistency policy.
- No client-side authorization result may replace server-side evaluation.

### 14.2 Invitation Delivery Failure

- Invitation remains recoverable.
- Delivery can be retried within its validity period.
- Duplicate active invitations must be controlled.

### 14.3 Academy IAM Unavailable

- Provisioning request remains recoverable.
- The system records integration failure or unknown outcome.
- Retry uses the same idempotency identity.
- No local Academy identity is fabricated.

### 14.4 Audit Infrastructure Unavailable

Security-critical operations must follow an explicit audit durability policy.

Where durable audit is mandatory, the business operation and its audit/outbox record must be committed atomically within the relevant database boundary.

## 15. Testing Scenarios

The lifecycle implementation must eventually test:

- Every valid transition.
- Every forbidden transition.
- Account and membership independence.
- Multiple Tenant Membership isolation.
- Final administrative authority protection.
- Delegation limits.
- Assignment scope ownership.
- Expiration enforcement without background jobs.
- Invitation replay and concurrent acceptance.
- Provisioning duplicate messages.
- Unknown remote outcome reconciliation.
- Tenant and Academy suspension restrictions.
- Role deactivation and cache invalidation.
- Audit generation for privileged transitions.
- Authorization failure when authoritative state is unavailable.

## 16. Related Documents

- `docs/02-requirements/modules/tenant-iam-srs/current/tenant-iam-srs.md`
- `docs/05-domain/tenant-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/05-domain/tenancy-domain-model.md`
- `docs/05-domain/tenancy-lifecycle-and-domain-management.md`
- `docs/03-architecture/authorization-model.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/06-security/platform-iam-security-model.md`
