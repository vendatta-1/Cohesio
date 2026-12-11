# Platform IAM — Integration Contracts

**Document ID:** COH-ARCH-PLATFORM-IAM-INTEGRATION  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the integration boundaries and communication contracts between Platform IAM and other Cohesio modules and services.

It establishes:

- Module ownership.
- Allowed dependencies.
- Synchronous application contracts.
- Asynchronous integration events.
- Customer-data access integration.
- Trusted internal authorization context.
- Tenant and Academy scope validation.
- Provisioning authorization.
- Subscription and Billing integration.
- Audit integration.
- Failure handling.
- Consistency and reliability requirements.

The objective is to ensure Platform IAM can authorize platform operations without taking ownership of another module's business rules or persistence.

## 2. Architectural Context

Cohesio follows a modular-monolith architecture initially.

Each HTTP-enabled module owns its Presentation project.

The main API Host composes module endpoints into one deployable application.

Platform IAM is one module within the Control Plane.

Its dependencies must use published module contracts rather than direct access to another module's internal implementation.

```mermaid
flowchart TB
    API[API Host]
    PI[Platform IAM]
    TEN[Tenancy]
    BILL[Subscription and Billing]
    PROV[Provisioning]
    AUDIT[Security and Audit]
    GATE[Customer Data Access Gateway]
    ACADEMY[Academy Data Plane]

    API --> PI
    PI --> TEN
    PI --> BILL
    PI --> PROV
    PI --> AUDIT
    PI --> GATE
    GATE --> ACADEMY
```

## 3. Integration Principles

1. Every module owns its own business rules and persistence.
2. Platform IAM does not directly query another module's database tables.
3. Platform IAM does not create or modify another module's entities directly.
4. Synchronous contracts are used when an immediate decision or result is necessary.
5. Asynchronous integration events are used for reliable state propagation and notifications.
6. Cross-module operations must be idempotent where retries are possible.
7. Integration failures must not silently produce an authorization allow decision.
8. Customer-data access must use a dedicated controlled boundary.
9. Internal service identity must be authenticated independently of network location.
10. Cross-Academy access is denied unless explicitly authorized.
11. No distributed ACID transaction is assumed.
12. Integration contracts must remain independent of EF Core entities and internal database schemas.

## 4. Dependency Direction

### 4.1 Platform IAM Dependencies

Platform IAM may depend on public contracts provided by:

- Tenancy.
- Subscription and Billing.
- Provisioning.
- Security and Audit infrastructure.
- Notification infrastructure.
- Customer Data Access Gateway.

The dependency must be expressed through application-facing interfaces or documented integration contracts.

### 4.2 Prohibited Dependencies

Platform IAM must not depend directly on:

- Tenancy Infrastructure.
- Subscription and Billing Infrastructure.
- Academy IAM implementation.
- Academy database repositories.
- Another module's Domain entities.
- Another module's EF Core DbContext.

### 4.3 Contract Placement

For the initial modular monolith:

- Contracts consumed by Platform IAM may be exposed through a module's public Application contract.
- Integration event contracts must be stable and independently versionable.
- Transport-specific implementations belong in Infrastructure.
- HTTP endpoints belong to the owning module's Presentation project.

The exact assembly layout must follow the repository's approved module-boundary conventions.

## 5. Tenancy Integration

### 5.1 Ownership

Tenancy owns:

- Tenant identity.
- Academy identity.
- Branch identity.
- Domain registrations.
- Tenant and Academy lifecycle.
- Tenant-to-Academy relationships.

Platform IAM owns:

- Platform authorization decisions.
- Platform role assignments.
- Platform delegations.
- Platform customer-data access grants.

### 5.2 Tenant Resolution Contract

Platform IAM requires an authoritative way to resolve a Tenant.

Logical contract:

`ITenantLookup`

Operations:

- `GetTenantByIdAsync`
- `GetTenantStatusAsync`
- `TenantExistsAsync`

Returned information should include only what Platform IAM requires:

- Tenant identifier.
- Tenant lifecycle status.
- Relevant administrative metadata.

Platform IAM must not retrieve unrelated Tenant business data.

### 5.3 Academy Resolution Contract

Logical contract:

`IAcademyLookup`

Operations:

- `GetAcademyByIdAsync`
- `GetAcademyStatusAsync`
- `GetAcademyTenantAsync`
- `AcademyExistsAsync`

Returned information should include:

- Academy identifier.
- Owning Tenant identifier.
- Academy lifecycle status.
- Data Plane registration status where relevant.

### 5.4 Scope Validation

Before accepting a Tenant- or Academy-scoped assignment:

1. Resolve the target identifier through Tenancy.
2. Confirm that the target exists.
3. Confirm the target lifecycle permits the requested operation.
4. Confirm the Academy belongs to the expected Tenant when both are supplied.
5. Validate the requested scope type.
6. Persist the assignment only after validation succeeds.

The same ownership checks must be applied when an authorization decision depends on current Tenant or Academy state.

### 5.5 Lifecycle Events

Tenancy may publish:

- `TenantCreated`
- `TenantSuspended`
- `TenantReactivated`
- `TenantArchived`
- `AcademyCreated`
- `AcademySuspended`
- `AcademyReactivated`
- `AcademyArchived`

Platform IAM may consume these events to:

- Invalidate affected authorization caches.
- Mark affected administrative operations unavailable.
- Flag active customer-data grants for reevaluation.
- Produce security-relevant audit records where appropriate.

Tenancy remains the source of truth for lifecycle state.

Platform IAM must not independently reactivate a suspended Tenant or Academy.

### 5.6 Failure Behavior

If Tenant or Academy ownership cannot be verified, the affected protected operation must be denied.

A cached lookup may be used only under a documented freshness policy that preserves the required security guarantees.

## 6. Subscription and Billing Integration

### 6.1 Ownership

Subscription and Billing owns:

- Plans and plan versions.
- Tenant subscriptions.
- Subscription lifecycle.
- Billing records.
- Payments.
- Refunds.
- Commercial entitlements.

Platform IAM owns authorization to perform administrative operations involving those resources.

### 6.2 Administrative Operations

Platform IAM must authorize the operator before invoking the owning module's contract.

Logical contract:

`ISubscriptionAdministration`

Possible operations:

- `GetSubscriptionAsync`
- `ChangeSubscriptionStatusAsync`
- `RequestBillingAdjustmentAsync`
- `RequestRefundAsync`
- `ApproveRefundAsync`

These are logical integration operations, not permission to bypass Subscription and Billing business validation.

### 6.3 Authorization Sequence

1. Authenticate Platform Operator.
2. Evaluate required Platform permission.
3. Validate Tenant scope.
4. Resolve subscription through Subscription and Billing.
5. Validate subscription ownership.
6. Invoke the requested operation through the owning module.
7. Record the administrative outcome.
8. Publish relevant integration events through the owning module.

### 6.4 Events

Subscription and Billing may publish:

- `SubscriptionCreated`
- `SubscriptionActivated`
- `SubscriptionPastDue`
- `SubscriptionSuspended`
- `SubscriptionExpired`
- `SubscriptionCancelled`
- `RefundRequested`
- `RefundApproved`
- `RefundRejected`

Platform IAM may consume these events for audit, notifications, and administrative visibility.

Platform IAM must not become the source of truth for subscription status.

## 7. Provisioning Integration

### 7.1 Ownership

Provisioning owns infrastructure operations such as:

- Academy database provisioning.
- Database readiness.
- Infrastructure resource allocation.
- Provisioning retries.
- Provisioning recovery.
- Provisioning operation status.

Platform IAM owns authorization to initiate or administer privileged provisioning operations.

### 7.2 Provisioning Contract

Logical contract:

`IProvisioningAdministration`

Operations:

- `GetProvisioningOperationAsync`
- `StartProvisioningAsync`
- `RetryProvisioningAsync`
- `RequestProvisioningRecoveryAsync`

The Provisioning module validates:

- Target Academy.
- Provisioning lifecycle.
- Infrastructure constraints.
- Idempotency.
- Allowed operation transitions.

### 7.3 Authorization Sequence

1. Authenticate operator.
2. Evaluate the corresponding provisioning permission.
3. Resolve Academy and Tenant ownership through Tenancy.
4. Verify scope compatibility.
5. Invoke the Provisioning contract.
6. Record the operation identifier and result.
7. Track completion through provisioning events.

### 7.4 Events

Provisioning may publish:

- `ProvisioningRequested`
- `ProvisioningStarted`
- `ProvisioningCompleted`
- `ProvisioningFailed`
- `ProvisioningRetryScheduled`
- `ProvisioningRecovered`

Platform IAM may consume these events for administrative views and audit correlation.

### 7.5 Failure Handling

A provisioning failure must not result in an unauthorized retry.

Every retry must be separately authorized or covered by an explicit, still-valid operation authorization policy.

## 8. Security and Audit Integration

### 8.1 Ownership

Platform IAM owns the authorization decision and relevant domain transitions.

The Security and Audit infrastructure owns the shared audit persistence and delivery mechanism where one is established.

### 8.2 Audit Contract

Logical contract:

`ISecurityAuditWriter`

Operation:

`WriteSecurityEventAsync`

The event should include:

- Event identifier.
- Event type.
- Actor identity.
- Action.
- Target resource.
- Scope.
- Outcome.
- Reason code.
- Timestamp.
- Correlation identifier.
- Source module.

### 8.3 Required Audit Events

Platform IAM must record security-relevant operations including:

- Authentication success and failure.
- MFA enrollment and recovery.
- Operator lifecycle changes.
- Role and permission changes.
- Role assignment creation and revocation.
- Delegation changes.
- Customer-data access requests and decisions.
- Customer-data access usage.
- Emergency access activation and revocation.
- Privileged security configuration changes.

### 8.4 Audit Failure Policy

Critical privileged operations must not silently complete without their required audit evidence.

The application must define which operations require audit persistence in the same local transaction and which may use a reliable outbox.

The chosen implementation must not create a distributed transaction dependency.

## 9. Customer-Data Access Integration

### 9.1 Ownership

Platform IAM owns:

- CustomerDataAccessRequest.
- CustomerDataAccessGrant.
- Grant lifecycle.
- Approval and revocation.
- Operator authorization to request and use grants.

The Academy Data Plane owns customer academic data.

The controlled gateway enforces the boundary between them.

### 9.2 Access Gateway Contract

Logical contract:

`ICustomerDataAccessGateway`

Possible operation:

`ExecuteAuthorizedOperationAsync`

The request must contain a trusted authorization context and a narrowly defined operation.

The gateway must not expose arbitrary database queries.

### 9.3 Access Context

The trusted context must contain:

| Attribute | Purpose |
|---|---|
| `ContextId` | Unique authorization context |
| `OperatorId` | Original Platform Operator |
| `GrantId` | Active customer-data grant |
| `TenantId` | Target Tenant |
| `AcademyId` | Target Academy |
| `Purpose` | Approved business purpose |
| `AllowedOperations` | Explicit allowed operations |
| `DataBoundary` | Permitted resources |
| `IssuedAt` | Issuance timestamp |
| `ExpiresAt` | Expiration timestamp |
| `CorrelationId` | Distributed request identifier |
| `Audience` | Intended receiving service |

The context must be cryptographically protected or otherwise bound to a trusted internal authentication mechanism.

The receiving service must validate the context independently.

### 9.4 Access Validation

The gateway and receiving Academy boundary must verify:

1. Calling service identity.
2. Context authenticity.
3. Context expiration.
4. Context audience.
5. Operator identity.
6. Grant identity and active state.
7. Target Tenant.
8. Target Academy.
9. Approved data boundary.
10. Requested operation.
11. Replay protection where required.

Any mismatch results in denial.

### 9.5 Grant Revocation

Grant revocation must prevent subsequent operations.

The implementation must define how active contexts are invalidated or checked against current grant state.

Long-lived authorization contexts are prohibited.

### 9.6 Data Isolation

The gateway must not permit a grant for Academy A to access Academy B.

Tenant membership or common Tenant ownership does not create cross-Academy data access.

### 9.7 Academy-Side Responsibility

The receiving Academy boundary remains responsible for enforcing its own data access and isolation rules.

A trusted internal Platform authorization context does not remove the need for Academy-side resource validation.

## 10. Emergency Access Integration

### 10.1 Ownership

Platform IAM owns emergency access request and authorization lifecycle.

The controlled gateway enforces the resulting emergency access boundary.

### 10.2 Emergency Context

An emergency authorization context must identify:

- Emergency authorization identifier.
- Incident reference.
- Requesting operator.
- Approving authority or approved exception procedure.
- Target Tenant and Academy.
- Allowed operations.
- Data boundary.
- Expiration.
- Correlation identifier.

### 10.3 Enforcement

Emergency access must be validated separately from ordinary customer-data grants.

It must not be interpreted as a permanent Platform role.

Every emergency operation must be auditable.

## 11. Notification Integration

### 11.1 Ownership

The Notification module or configured delivery provider owns message delivery.

Platform IAM owns notification intent and business triggers.

### 11.2 Notification Events

Potential notifications include:

- Platform Operator invitation.
- Operator activation.
- Operator suspension.
- High-risk role assignment.
- Customer-data access approval.
- Customer-data access revocation.
- Emergency access activation.
- Security incident notification.

### 11.3 Security Requirements

Notifications must not contain:

- Passwords.
- MFA secrets.
- Recovery codes.
- Access tokens.
- Full customer records.
- Unnecessary sensitive incident information.

Delivery failure must not silently undo an already committed authorization transition.

Retry and notification status belong to the notification infrastructure.

## 12. Identity Integration

### 12.1 Ownership

ASP.NET Core Identity manages Platform authentication credentials.

Platform IAM manages the business identity and authorization lifecycle.

### 12.2 Identity Operations

Platform IAM may invoke supported Identity operations for:

- Creating an operator's authentication account.
- Locking or disabling authentication.
- Initiating password recovery.
- Managing authentication-related lifecycle.
- Invalidating security stamps or sessions through the configured authentication mechanism.

Platform IAM must not manipulate Identity persistence tables directly.

### 12.3 Lifecycle Consistency

When a Platform Operator is suspended or deactivated:

1. Platform IAM changes the operator lifecycle.
2. Authentication access is disabled or blocked.
3. Active sessions are invalidated.
4. Relevant security events are recorded.
5. Relevant role assignments are prevented from authorizing operations.
6. Notifications may be scheduled.

These operations must be designed for retries and partial failure.

If authentication invalidation fails, Platform IAM must not treat the suspension as fully enforced for security-sensitive operations.

## 13. Integration Event Catalog

Initial events owned by Platform IAM:

| Event | Trigger |
|---|---|
| `PlatformOperatorCreated` | Operator record created |
| `PlatformOperatorActivated` | Operator activated |
| `PlatformOperatorSuspended` | Operator suspended |
| `PlatformOperatorDeactivated` | Operator deactivated |
| `PlatformRoleCreated` | Platform role created |
| `PlatformRoleUpdated` | Role composition or metadata changed |
| `PlatformRoleDeactivated` | Role deactivated |
| `PlatformRoleAssignmentCreated` | Assignment created |
| `PlatformRoleAssignmentRevoked` | Assignment revoked |
| `AuthorizationDelegationCreated` | Delegation created |
| `AuthorizationDelegationRevoked` | Delegation revoked |
| `CustomerDataAccessRequested` | Customer-data access requested |
| `CustomerDataAccessApproved` | Access request approved |
| `CustomerDataAccessRejected` | Access request rejected |
| `CustomerDataAccessGrantRevoked` | Grant revoked |
| `EmergencyAccessRequested` | Emergency access requested |
| `EmergencyAccessActivated` | Emergency access activated |
| `EmergencyAccessRevoked` | Emergency access revoked |
| `EmergencyAccessReviewed` | Emergency access reviewed |

Events must represent committed domain state transitions.

They must not be published before the corresponding transaction commits.

## 14. Integration Event Envelope

Events should use a consistent envelope.

Example:

```json
{
  "eventId": "event-id",
  "eventType": "PlatformRoleAssignmentCreated",
  "eventVersion": 1,
  "occurredAt": "2026-12-11T10:30:00Z",
  "producer": "PlatformIAM",
  "correlationId": "correlation-id",
  "causationId": "causation-id",
  "data": {
    "assignmentId": "assignment-id",
    "operatorId": "operator-id",
    "roleId": "role-id",
    "scopeType": "Tenant",
    "scopeId": "tenant-id"
  }
}
```

Event requirements:

- Stable event identity.
- Explicit event version.
- UTC timestamp.
- Producer identity.
- Correlation identifier.
- Causation identifier where available.
- Minimal payload.
- No credentials or authentication secrets.

Events must not expose unnecessary customer information.

## 15. Reliability and Delivery

### 15.1 Outbox

Platform IAM uses an Outbox pattern for reliable publication of its integration events.

The domain state change and outbox record must be persisted in one local transaction.

### 15.2 Inbox

Consumers should use an Inbox or equivalent idempotency mechanism to prevent duplicate processing.

### 15.3 Retry

Transient failures may be retried using bounded retry policies.

Retries must not create duplicate business effects.

### 15.4 Dead-Letter Handling

Messages that repeatedly fail must be moved to a controlled failure or dead-letter workflow.

Failed messages must be observable and recoverable.

### 15.5 Reconciliation

Where important integration state is projected into another module, reconciliation must detect missed or inconsistent updates.

Reconciliation must not bypass source-module ownership.

## 16. Synchronous and Asynchronous Communication

| Interaction | Preferred communication |
|---|---|
| Resolve Tenant ownership | Synchronous contract |
| Resolve Academy ownership | Synchronous contract |
| Evaluate Platform authorization | Synchronous application operation |
| Validate customer-data grant before access | Synchronous trusted validation |
| Start provisioning | Synchronous command or accepted operation |
| Provisioning completion | Asynchronous event |
| Subscription status change | Asynchronous event |
| Operator lifecycle notification | Asynchronous event |
| Role assignment audit publication | Outbox-backed event |
| Customer-data grant revocation notification | Outbox-backed event |
| Security alert delivery | Asynchronous notification |
| Audit persistence required for critical action | Defined transactional or reliable outbox policy |

The choice depends on whether the caller needs an immediate authoritative decision or eventual notification.

## 17. Failure and Resilience Policies

### 17.1 Tenancy Unavailable

If target ownership cannot be established, deny the affected protected operation.

### 17.2 Identity Unavailable

If authentication state cannot be verified, deny protected access.

### 17.3 Audit Unavailable

Critical operations must not silently complete without required audit evidence.

Use a transactional outbox where appropriate.

### 17.4 Provisioning Unavailable

Do not report successful provisioning execution when the owning module has not accepted the command.

### 17.5 Academy Gateway Unavailable

Customer-data operations must fail safely.

A gateway outage must not result in direct database access as a fallback.

### 17.6 Event Delivery Failure

Committed local state remains authoritative.

The outbox retries publication until successful or moved into controlled failure handling.

### 17.7 Partial Lifecycle Failure

Cross-module lifecycle operations must be modeled as workflows with observable states and recovery procedures.

Do not assume all modules transition atomically.

## 18. Observability and Correlation

Cross-module operations should carry:

- Correlation ID.
- Causation ID.
- Actor identifier where appropriate.
- Source module.
- Target module.
- Operation identifier.
- Outcome.
- Timestamp.

Sensitive values must not be copied into logs.

Operational tracing must make it possible to follow an authorized operation from the Platform API through the owning module and any asynchronous processing.

## 19. Security Requirements

1. Internal module contracts must not bypass authorization.
2. Service-to-service calls must authenticate the calling service.
3. Trusted authorization contexts must be protected against forgery and replay.
4. Tenant and Academy identifiers must be validated against Tenancy.
5. Customer-data grants must be validated at the access boundary.
6. Emergency access must use a separate authorization context.
7. Cross-Academy access must be denied by default.
8. Events must not contain secrets.
9. Event consumers must be idempotent.
10. Outbox and Inbox processing must be observable.
11. Direct cross-module database access is prohibited.
12. Internal network location alone must not establish trust.
13. Integration failure must not create an authorization allow decision.
14. Revoked authorization must be enforced within the defined freshness guarantees.

## 20. Initial Implementation Boundaries

The first implementation should establish:

1. Tenancy lookup contracts.
2. Platform IAM to Identity integration.
3. Security audit writer contract.
4. Platform IAM Outbox.
5. Integration event envelope.
6. Provisioning authorization contract.
7. Subscription and Billing administrative contract.
8. Customer-data access gateway contract.
9. Internal trusted service identity.
10. Academy-side authorization-context validation.

Customer-data access execution should not be enabled until both the gateway and receiving Academy boundary enforce the approved authorization context.

## 21. Open Decisions

1. Final public contract assembly strategy.
2. Whether internal synchronous contracts use direct in-process interfaces exclusively in the initial modular monolith.
3. Event transport technology.
4. Shared Outbox and Inbox implementation.
5. Service-to-service authentication mechanism.
6. Cryptographic format and signing-key management for customer-data authorization context.
7. Maximum grant-validation cache lifetime.
8. Exact customer-data gateway deployment boundary.
9. Academy-side enforcement protocol.
10. Audit transaction strategy for critical operations.
11. Notification provider and delivery architecture.
12. Event schema compatibility and versioning policy.
13. Dead-letter retention and replay policy.
14. Reconciliation ownership for each integration.

These decisions must be finalized before enabling the corresponding production integrations.

## 22. Related Documents

- `docs/03-architecture/architecture-overview.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/03-architecture/authorization-model.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/07-api/platform-iam-api-contract.md`
- `docs/08-data/platform-iam-data-model.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
- `docs/04-architecture-decisions/ADR-0018-explicit-customer-data-access.md`

## 23. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM integration contracts |
