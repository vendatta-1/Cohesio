# Tenant Administration IAM — Integration Contracts

**Document ID:** COH-ARCH-TENANT-IAM-INTEGRATIONS  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the integration contracts between Tenant Administration IAM and the Cohesio modules and infrastructure that participate in tenant administration.

It establishes:

- Module ownership and integration boundaries.
- Synchronous application contracts.
- Asynchronous integration events.
- Academy administrator provisioning.
- Invitation and notification responsibilities.
- Audit integration.
- Reliability, idempotency, and reconciliation requirements.
- Security and authorization constraints.

The contracts are designed for the initial Modular Monolith while preserving the option to distribute modules or deploy them independently in the future.

---

## 2. Integration Principles

All integrations MUST follow these principles:

1. Each module remains the authoritative owner of its own domain data.
2. Tenant IAM MUST NOT modify another module's owned entities directly.
3. Synchronous calls are used when an immediate authoritative decision is required.
4. Asynchronous messages are used for workflows that can tolerate eventual consistency.
5. Every asynchronous consumer MUST be idempotent.
6. Cross-module workflows MUST NOT assume distributed ACID transactions.
7. Integration failures MUST be observable and recoverable.
8. Authorization MUST be evaluated within the owning security context.
9. External identifiers MUST NOT be treated as proof of authorization.
10. Sensitive authentication material MUST NOT cross module boundaries unnecessarily.

---

## 3. Integration Landscape

Tenant IAM integrates with the following capabilities:

| Integration | Responsibility |
|---|---|
| Platform IAM | Platform-level administrative authorization and controlled support boundaries |
| Tenancy | Tenant and Academy identity, ownership, hierarchy, and lifecycle |
| Subscription and Billing | Commercial status and subscription restrictions |
| Academy IAM | Academy-local administrator invitation and account provisioning |
| Notification | Delivery of tenant invitations and administrative notifications |
| Audit | Durable recording of security-sensitive administrative actions |
| Identity Infrastructure | Tenant Account authentication and credential management |
| Outbox/Inbox | Reliable asynchronous communication |

Tenant IAM owns tenant administrative identities, memberships, role assignments, delegations, and tenant administrator invitations.

It does not own Tenants, Academies, subscriptions, Academy accounts, or notification delivery.

---

## 4. Contract Ownership

### 4.1 Tenant IAM

Tenant IAM owns:

- TenantAccount.
- TenantMembership.
- TenantRole.
- TenantPermission.
- TenantRoleAssignment.
- AuthorizationDelegation.
- TenantAdministratorInvitation.
- AcademyProvisioningRequest.
- Tenant administrative security policies.

Tenant IAM is authoritative for determining whether an authenticated Tenant Account has an active membership and sufficient administrative permissions within a Tenant scope.

### 4.2 Tenancy

Tenancy owns:

- Tenant.
- Academy.
- Branch.
- Tenant–Academy ownership relationship.
- Academy domain registration.
- Tenant and Academy lifecycle.

Tenant IAM MUST query Tenancy to validate tenant and academy relationships.

Tenant IAM MUST NOT create, suspend, reactivate, or delete Tenant or Academy records directly.

### 4.3 Subscription and Billing

Subscription and Billing owns:

- Subscription.
- Subscription lifecycle.
- Subscription periods.
- Commercial entitlements.
- Billing and payment records.

Tenant IAM may consume subscription status and relevant administrative restrictions.

Subscription state MUST NOT automatically change TenantAccount or TenantMembership lifecycle.

### 4.4 Academy IAM

Academy IAM owns:

- Academy-local identity accounts.
- Academy credentials.
- Academy authentication.
- Academy roles and permissions.
- Academy-local administrator invitations.
- Academy-local account lifecycle.

Tenant IAM MUST NOT create Academy identity records or credentials.

### 4.5 Notification

Notification owns message delivery, templates, provider integrations, delivery attempts, and delivery status.

Tenant IAM supplies the business intent and recipient reference. It MUST NOT depend on a successful email delivery as proof that an invitation was accepted.

### 4.6 Audit

Audit infrastructure owns durable audit storage and audit event processing.

Tenant IAM remains responsible for producing complete and meaningful audit events for its operations.

---

## 5. Tenancy Integration

### 5.1 Tenant Lookup

Tenant IAM requires an authoritative Tenant lookup.

Conceptual application contract:

`ITenantDirectory`

Operations:

- `GetTenantAsync(tenantId)`
- `GetTenantStatusAsync(tenantId)`
- `TenantExistsAsync(tenantId)`

The returned information MUST include only what Tenant IAM needs, such as:

- Tenant identifier.
- Tenant lifecycle state.
- Tenant display name where required.
- Relevant administrative restrictions.

The contract MUST NOT expose unrelated academic or personal data.

### 5.2 Academy Lookup

Conceptual application contract:

`IAcademyDirectory`

Operations:

- `GetAcademyAsync(academyId)`
- `GetAcademiesForTenantAsync(tenantId, query)`
- `AcademyBelongsToTenantAsync(academyId, tenantId)`
- `GetAcademyAdministrativeStatusAsync(academyId)`

Every Academy-scoped Tenant IAM operation MUST verify that the Academy belongs to the Tenant associated with the active Tenant Membership.

A caller-supplied Academy identifier is only a requested target. It is never sufficient authorization evidence.

### 5.3 Lifecycle Integration

Tenancy publishes relevant lifecycle events:

- `TenantActivated`
- `TenantSuspended`
- `TenantArchived`
- `AcademyActivated`
- `AcademySuspended`
- `AcademyArchived`
- `AcademyOwnershipChanged`

Tenant IAM consumes these events to update or invalidate derived administrative availability information.

Tenant IAM MUST NOT automatically revoke all memberships merely because a Tenant or Academy is temporarily suspended.

Instead, administrative authorization MUST account for authoritative lifecycle restrictions.

Ownership changes MUST trigger re-evaluation of affected administrative relationships and pending provisioning requests.

### 5.4 Failure Policy

If authoritative Tenant or Academy ownership cannot be established:

- Academy-scoped operations MUST fail closed.
- New provisioning requests MUST NOT proceed.
- Existing membership records MUST NOT be treated as proof of current Academy ownership.
- The failure MUST be observable and retryable where appropriate.

---

## 6. Subscription and Billing Integration

### 6.1 Read Contract

Conceptual contract:

`ITenantSubscriptionReader`

Operations:

- `GetCurrentSubscriptionAsync(tenantId)`
- `GetAdministrativeRestrictionsAsync(tenantId)`
- `GetTenantCommercialStatusAsync(tenantId)`

Tenant IAM may use these results to determine whether particular tenant administration operations are commercially restricted.

Examples include:

- Creating additional Academies.
- Requesting additional administrative capabilities.
- Exceeding plan-defined administrative limits.

### 6.2 Ownership Boundary

Subscription and Billing remains authoritative for subscription state and commercial entitlements.

Tenant IAM MUST NOT:

- Change subscription status.
- Modify payment records.
- Calculate billing periods independently.
- Interpret an entitlement as an IAM permission.
- Suspend a Tenant Account solely because a payment failed.

### 6.3 Failure Policy

If commercial information is unavailable:

- Operations that require a confirmed entitlement MUST fail closed.
- Unrelated authentication and authorization operations MAY continue if their security requirements are satisfied.
- Cached commercial information MUST respect an explicit freshness policy.
- A stale cache MUST NOT silently authorize an operation requiring current commercial eligibility.

---

## 7. Academy Administrator Provisioning

### 7.1 Responsibility Boundary

Tenant IAM initiates a request to invite an administrator into an Academy.

Academy IAM is responsible for:

- Validating the invitation request.
- Applying Academy-specific invitation policy.
- Creating the Academy-local invitation.
- Establishing or associating the Academy-local identity account after acceptance.
- Assigning the authorized Academy role.
- Managing Academy-local credentials.

Tenant IAM MUST NOT create an Academy account or assign an Academy role directly.

### 7.2 Provisioning Contract

Conceptual command:

`RequestAcademyAdministratorInvitation`

Required information:

- Provisioning request identifier.
- Tenant identifier.
- Academy identifier.
- Initiating Tenant Account identifier.
- Requested recipient address.
- Requested Academy role identifier.
- Invitation correlation identifier.
- Idempotency key.
- Request timestamp.

The request MUST NOT contain:

- Academy passwords.
- Password hashes.
- MFA secrets.
- Refresh tokens.
- Academy authentication tokens.
- Privileged claims supplied by the caller.

### 7.3 Authorization Before Submission

Before submitting a provisioning request, Tenant IAM MUST:

1. Authenticate the Tenant Account.
2. Resolve the active Tenant Membership.
3. Verify the membership is active.
4. Verify the caller has the required provisioning permission.
5. Verify the requested Academy belongs to the active Tenant.
6. Verify the Academy is eligible for administrative provisioning.
7. Verify the caller may request the selected administrative role.
8. Apply applicable Tenant security policies.
9. Persist the provisioning request and Outbox message atomically.

The target Academy IAM MUST independently validate the requested role and its own invitation policy.

Tenant IAM authorization does not replace Academy IAM authorization.

### 7.4 Asynchronous Workflow

The initial workflow is:

1. Tenant administrator submits a provisioning request.
2. Tenant IAM validates the request.
3. Tenant IAM creates an `AcademyProvisioningRequest`.
4. Tenant IAM writes an Outbox message in the same local transaction.
5. The integration dispatcher delivers the request.
6. Academy IAM receives the request through its Inbox.
7. Academy IAM validates the target Academy, requested role, and invitation policy.
8. Academy IAM creates its own local invitation.
9. Academy IAM returns an acceptance or rejection result.
10. Tenant IAM updates its provisioning request.
11. Tenant IAM records the resulting audit event.
12. Notification infrastructure delivers the Academy invitation through the Academy IAM-owned invitation workflow.

The exact transport may initially be an in-process integration dispatcher. The contract MUST remain independent of the transport.

### 7.5 Provisioning Events

Tenant IAM publishes:

- `AcademyAdministratorInvitationRequested`

Academy IAM publishes:

- `AcademyAdministratorInvitationRequestAccepted`
- `AcademyAdministratorInvitationRequestRejected`
- `AcademyAdministratorInvitationCreated`
- `AcademyAdministratorInvitationCreationFailed`

The events MUST include correlation identifiers and the relevant Academy and Tenant identifiers.

Events MUST NOT include invitation secrets or authentication credentials.

### 7.6 Provisioning Result

Tenant IAM stores the result for administrative visibility.

The result may include:

- Provisioning request identifier.
- Academy identifier.
- Academy IAM invitation reference.
- Result status.
- Rejection reason category.
- Completion timestamp.

The Academy invitation reference is an integration reference, not an Academy authentication credential.

### 7.7 Unknown Outcomes

If the request is delivered but the response is lost, Tenant IAM MUST NOT blindly create a new provisioning request.

It MUST:

1. Retain the original request identifier.
2. Retry using the same idempotency key.
3. Query or reconcile the original request outcome when supported.
4. Avoid creating duplicate Academy invitations.
5. Mark unresolved requests for operational investigation when automated reconciliation is exhausted.

---

## 8. Tenant Administrator Invitation Integration

### 8.1 Ownership

Tenant IAM owns Tenant Administrator Invitations.

Notification infrastructure owns delivery.

An invitation MUST be persisted before a delivery attempt is scheduled.

### 8.2 Invitation Delivery

Conceptual notification contract:

`SendTenantAdministratorInvitation`

Required information:

- Invitation identifier.
- Recipient address.
- Template identifier.
- Tenant display information.
- Expiration timestamp.
- Secure invitation acceptance URL or reference.
- Correlation identifier.

The raw invitation token MUST NOT be written to logs or audit events.

Where a raw token is required to construct the delivery message, it MUST be protected in memory and excluded from ordinary persisted integration records.

### 8.3 Invitation Acceptance

Invitation acceptance MUST be handled by Tenant IAM.

The acceptance workflow MUST:

1. Validate the invitation reference.
2. Validate the invitation token securely.
3. Verify expiration and revocation state.
4. Verify the recipient identity according to the configured verification policy.
5. Prevent replay and duplicate acceptance.
6. Create or associate the Tenant Account through the Tenant Identity boundary.
7. Create the Tenant Membership.
8. Record the acceptance and security audit events.

An invitation MUST NOT directly grant access to an Academy.

### 8.4 Delivery Failure

Notification delivery failure MUST NOT automatically revoke an invitation.

Tenant IAM may retry delivery, allow an authorized resend, or expire/revoke the invitation according to policy.

Resending MUST NOT create multiple independent invitations unless explicitly requested by an authorized operation.

---

## 9. Identity Infrastructure Integration

### 9.1 Identity Ownership

Tenant IAM uses a dedicated ASP.NET Core Identity population for Tenant Accounts.

The Tenant Identity population MUST remain separate from:

- Platform Operator Identity.
- Academy-local Identity populations.

Separate identity configuration and persistence boundaries MUST be maintained.

### 9.2 Conceptual Contract

`ITenantIdentityService`

Operations:

- `CreateTenantAccountAsync(...)`
- `FindAccountByVerifiedIdentifierAsync(...)`
- `VerifyAccountAsync(...)`
- `GetAccountAuthenticationStateAsync(...)`
- `SuspendAccountAsync(...)`
- `DeactivateAccountAsync(...)`

These operations are internal application/infrastructure contracts. They are not public endpoints.

### 9.3 Credential Restrictions

Tenant IAM domain entities MUST NOT contain:

- Password hashes.
- Authentication cookies.
- Access tokens.
- Refresh tokens.
- MFA secrets.
- Recovery codes.

Credential lifecycle and secure authentication mechanisms remain within the Identity infrastructure boundary.

### 9.4 Account and Membership Independence

A Tenant Account may have multiple Tenant Memberships if the approved account model permits it.

Authentication establishes the Tenant Account identity.

Authorization additionally requires:

- An explicitly selected Tenant context.
- An active membership in that Tenant.
- Sufficient role assignments.
- Valid scope and lifecycle state.

Authentication alone MUST NOT imply Tenant access.

The initial multi-Tenant account model remains subject to the open product decision recorded in the Tenant IAM SRS.

---

## 10. Audit Integration

### 10.1 Contract

Conceptual contract:

`ITenantSecurityAuditWriter`

Operation:

- `WriteAsync(TenantSecurityAuditEvent)`

Audit events MUST capture security-sensitive actions, including:

- Tenant Account creation and activation.
- Membership creation, suspension, and revocation.
- Role assignment and revocation.
- Delegation creation and changes.
- Administrator invitation creation, acceptance, resend, and revocation.
- Academy provisioning requests and results.
- Security policy changes.
- Authentication security events where available.
- Administrative access denials for sensitive operations.

### 10.2 Minimum Audit Information

Each event SHOULD contain:

- Event identifier.
- Tenant identifier, when applicable.
- Actor account identifier, when known.
- Action identifier.
- Target type and identifier.
- Scope.
- Outcome.
- Timestamp.
- Correlation identifier.
- Source context.
- Relevant reason or approval reference.

### 10.3 Sensitive Information

Audit events MUST NOT contain:

- Passwords or password hashes.
- Raw invitation tokens.
- MFA secrets.
- Recovery codes.
- Authentication cookies.
- Refresh tokens.
- Unnecessary personal information.

Audit persistence MUST be durable and protected against unauthorized modification.

---

## 11. Integration Event Envelope

All asynchronous integration events SHOULD use a common envelope:

- `EventId`
- `EventType`
- `EventVersion`
- `OccurredAtUtc`
- `ProducerModule`
- `CorrelationId`
- `CausationId`
- `TenantId`, when applicable
- `AcademyId`, when applicable
- `Payload`

Event contracts MUST be versioned.

Consumers MUST tolerate duplicate delivery and MUST reject unsupported event versions safely.

Events MUST contain only the minimum data required by their consumers.

---

## 12. Reliability and Consistency

### 12.1 Outbox

Tenant IAM MUST persist state changes and their corresponding Outbox messages within the same local transaction.

The Outbox dispatcher MUST support:

- Retry with backoff.
- Delivery tracking.
- Duplicate-safe dispatch.
- Poison-message handling.
- Operational monitoring.

### 12.2 Inbox

Consumers MUST persist received event identifiers or equivalent deduplication keys.

Processing the same event more than once MUST NOT produce duplicate business effects.

### 12.3 Idempotency

Idempotency is required for:

- Tenant invitation acceptance.
- Tenant administrator invitation delivery requests.
- Academy provisioning requests.
- Academy provisioning responses.
- Role assignment commands where duplicate submission could create duplicate assignments.
- Lifecycle event consumption.

Idempotency keys MUST be scoped to the operation and initiating context.

### 12.4 Eventual Consistency

The system accepts eventual consistency for:

- Academy provisioning status.
- Notification delivery status.
- Derived administrative availability information.
- Audit projections and reporting.

Authorization decisions MUST use sufficiently current authoritative information.

### 12.5 Reconciliation

Background reconciliation MUST detect:

- Provisioning requests without confirmed outcomes.
- Outbox messages that exceed retry thresholds.
- Inbox processing failures.
- Invitation delivery inconsistencies.
- Stale derived lifecycle information.
- Duplicate or inconsistent integration records.

Reconciliation MUST be safe to repeat.

---

## 13. Authorization and Trust Boundaries

1. Tenant IAM trusts only authenticated Tenant Account identities established by its own Identity boundary.
2. Tenant Membership and role assignments are authoritative only within Tenant IAM.
3. Academy ownership is validated through Tenancy.
4. Commercial restrictions are validated through Subscription and Billing.
5. Academy role assignment is validated by Academy IAM.
6. Platform operators do not automatically inherit Tenant administrative permissions.
7. Tenant administrators do not automatically gain Platform IAM privileges.
8. Tenant administrators do not automatically gain Academy IAM privileges.
9. Tenant IAM MUST NOT trust role names or scope identifiers supplied by clients.
10. Internal integration messages MUST be authenticated and protected against tampering.
11. Academy provisioning requests MUST be authorized, correlated, and idempotent.
12. Cross-Tenant access MUST be denied unless an explicit supported business relationship and authorization policy permits it.

---

## 14. Failure Handling

| Failure | Required behavior |
|---|---|
| Tenancy lookup unavailable | Fail closed for operations requiring Tenant or Academy validation |
| Subscription lookup unavailable | Block operations requiring confirmed commercial eligibility |
| Academy IAM unavailable | Keep provisioning request pending and retry |
| Academy IAM rejects request | Record rejection without creating an Academy account |
| Provisioning response lost | Reconcile using original request identifier |
| Notification provider unavailable | Retry delivery without duplicating the invitation |
| Audit writer unavailable | Do not silently discard mandatory security audit events |
| Outbox dispatcher unavailable | Retain messages for later delivery |
| Duplicate event | Deduplicate through Inbox/idempotency |
| Unknown event version | Reject safely and raise an operational signal |
| Authorization state unavailable | Fail closed for protected operations |

Security-critical operations MUST NOT report success when the required durable state or mandatory audit guarantee has not been satisfied.

---

## 15. Observability

All cross-module workflows SHOULD expose:

- Correlation identifier.
- Workflow or request identifier.
- Producer and consumer module.
- Processing status.
- Retry count.
- Last failure category.
- Time since creation.
- Reconciliation status.

Logs MUST avoid secrets and unnecessary personal information.

Metrics SHOULD include:

- Outbox backlog.
- Inbox processing failures.
- Provisioning completion and failure rates.
- Invitation delivery failures.
- Provisioning request age.
- Reconciliation backlog.
- Authorization dependency failures.

---

## 16. Initial Modular Monolith Implementation

The initial implementation SHOULD use module-owned application interfaces and integration contracts.

Where modules execute in the same process:

- Application-layer contracts MUST remain explicit.
- Direct access to another module's repositories or DbContext is prohibited.
- Cross-module calls MUST use public application contracts.
- Integration events MUST preserve the same semantics expected from asynchronous delivery.
- Outbox and Inbox abstractions MUST be retained for workflows requiring reliable delivery.

An in-process implementation MUST NOT introduce assumptions that prevent later transport replacement.

No separate microservice deployment is required by this document.

---

## 17. Future Evolution

The following capabilities are intentionally outside the initial implementation:

- Dedicated Tenant IAM service deployment.
- External identity federation.
- Enterprise SSO integrations.
- Cross-Tenant administrator federation.
- Advanced approval workflows.
- Branch-scoped Tenant IAM authorization.
- Independent provisioning orchestration service.
- Cross-region identity replication.

Any future capability MUST preserve the identity and authorization boundaries established here.

---

## 18. Related Documents

- Tenant Administration IAM SRS.
- Tenant IAM Domain Model.
- Tenant IAM Lifecycle.
- Tenant IAM Architecture.
- Platform IAM Architecture.
- Platform IAM Integration Contracts.
- Tenancy Domain Model.
- Tenancy Lifecycle and Domain Management.
- Subscription and Billing Domain Model.
- Subscription and Tenancy Integration.
- Academy IAM architecture and authorization model.
- Documentation Governance.

---

## 19. Open Decisions

The following decisions remain open:

1. Whether a Tenant Account may belong to multiple Tenants.
2. Whether Tenant ownership is represented by a protected ownership record or a dedicated role.
3. Whether initial Academy administrator provisioning requires dual approval.
4. Whether Academy IAM must expose a provisioning status query contract.
5. Whether Tenant administrator invitations require MFA before acceptance.
6. Audit retention and archival policy.
7. Exact authorization cache freshness and invalidation guarantees.
8. Notification delivery and resend limits.
9. Whether provisioning requests may target custom Academy roles or only predefined roles.

These decisions MUST be resolved before the affected capabilities are implemented.

---

## 20. Acceptance Criteria

This integration design is considered complete when:

- Module ownership is explicit.
- Tenant IAM cannot modify Tenancy-owned entities directly.
- Subscription and Billing remains authoritative for commercial state.
- Academy IAM remains authoritative for Academy accounts and credentials.
- Academy administrator provisioning has an explicit asynchronous contract.
- Tenant administrator invitation ownership is explicit.
- Identity populations remain separate.
- Audit integration is defined.
- Outbox, Inbox, idempotency, and reconciliation are specified.
- Security and failure behavior are defined.
- The contracts can be implemented in the Modular Monolith without creating direct cross-module persistence dependencies.
