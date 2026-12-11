# Platform IAM — Testing Strategy

**Document ID:** COH-TEST-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Platform IAM  
**System:** Cohesio

---

## 1. Purpose

This document defines the testing strategy for Platform IAM.

It establishes the test scope, test levels, security scenarios, integration requirements, critical workflows, and quality criteria required to verify that Platform IAM behaves correctly and enforces its security boundaries.

Platform IAM is a security-critical Control Plane module. Its testing strategy must prioritize authorization correctness, privilege-escalation prevention, identity isolation, customer-data protection, and reliable security auditing.

Testing must verify both expected behavior and prohibited behavior.

A successful authentication or authorization test alone is insufficient. The test suite must also demonstrate that unauthorized operations are rejected, invalid scopes cannot be exploited, revoked privileges stop working, and failures do not result in accidental access.

## 2. Testing Objectives

The testing strategy must establish that:

1. Platform Operators authenticate independently of Tenant Administration and Academy users.
2. Operator lifecycle transitions are enforced.
3. Platform roles contain only valid permissions.
4. Role assignments respect scope restrictions.
5. Delegation cannot grant privileges beyond the assigner's authority.
6. Authorization decisions use authoritative server-side state.
7. Tenant and Academy ownership is validated.
8. Customer-data access requires an explicit valid grant.
9. Emergency access is independently controlled.
10. Security events are recorded reliably.
11. Integration events are delivered without duplicate business effects.
12. Cross-module boundaries are respected.
13. API endpoints enforce authentication, authorization, validation, and consistent error behavior.
14. Failure conditions do not silently produce an authorization allow decision.

## 3. Testing Principles

- Test business behavior independently of infrastructure.
- Test authorization rules explicitly, including negative cases.
- Test scope boundaries, not only permission names.
- Test lifecycle transitions and invalid transitions.
- Prefer deterministic tests with controlled time and identifiers.
- Use isolated test databases for persistence and integration tests.
- Do not use production credentials or customer data.
- Never treat a mocked authorization result as proof of real authorization enforcement.
- Verify both the initiating module and receiving module at security boundaries.
- Test event delivery as potentially duplicated and delayed.
- Test revocation and suspension behavior.
- Avoid relying on implementation details when testing public contracts.
- Security-sensitive behavior must have explicit regression tests.

## 4. Test Organization

The initial test projects should follow the module and layer boundaries.

Suggested structure:

```text
tests/
  PlatformIAM/
    Cohesio.PlatformIAM.Domain.Tests/
    Cohesio.PlatformIAM.Application.Tests/
    Cohesio.PlatformIAM.Infrastructure.Tests/
    Cohesio.PlatformIAM.Presentation.Tests/
    Cohesio.PlatformIAM.Integration.Tests/
    Cohesio.PlatformIAM.Architecture.Tests/
    Cohesio.PlatformIAM.Security.Tests/
```

The exact project names may follow the repository's final naming convention.

### 4.1 Domain Tests

Verify aggregates, entities, value objects, lifecycle transitions, and invariants without a database or web host.

### 4.2 Application Tests

Verify command and query behavior, authorization orchestration, validation, and integration-contract usage.

Use controlled test doubles for external module contracts where appropriate.

### 4.3 Infrastructure Tests

Verify Identity integration, EF Core mappings, persistence behavior, transaction boundaries, migrations, Outbox, and Inbox mechanisms.

### 4.4 Presentation Tests

Verify HTTP routing, request validation, authentication requirements, authorization policies, response contracts, and error handling.

### 4.5 Integration Tests

Verify the behavior of multiple real components working together, including persistence, Identity, module contracts, and event delivery.

### 4.6 Architecture Tests

Verify project dependency rules and module boundaries.

### 4.7 Security Tests

Verify explicit attack scenarios and prohibited access paths.

Security tests may span multiple test projects when the behavior requires it.

## 5. Domain Testing

### 5.1 Platform Operator

Test:

- Operator creation.
- Operator activation.
- Operator suspension.
- Operator reactivation where permitted.
- Operator deactivation.
- Invalid lifecycle transitions.
- Repeated lifecycle commands.
- Required operator identity attributes.
- Invariants preventing invalid operator states.

Important scenarios:

| Scenario | Expected result |
|---|---|
| Create a valid operator | Creation succeeds |
| Activate a pending operator | Activation succeeds |
| Suspend an active operator | Suspension succeeds |
| Suspend an already suspended operator | Defined idempotent or validation behavior |
| Deactivate an operator | Deactivation succeeds |
| Reactivate a deactivated operator without an allowed transition | Rejected |
| Perform a privileged action as a suspended operator | Denied |

### 5.2 Platform Roles

Test:

- Role creation.
- Role metadata changes.
- Permission assignment.
- Permission removal.
- Role activation.
- Role deactivation.
- Duplicate permission assignment.
- Unknown permission identifiers.
- Invalid role state transitions.

Verify that role deactivation prevents its assignments from granting access.

### 5.3 Platform Permissions

Test:

- Permission identifier uniqueness.
- Valid permission registration.
- Permission metadata validation.
- Permission-to-role association.
- Rejection of unknown permissions.
- Protection of reserved or system-managed permissions.

Permission identifiers must be tested as stable contract values, not arbitrary display names.

### 5.4 Role Assignments

Test:

- Assignment creation.
- Assignment activation.
- Assignment suspension.
- Assignment revocation.
- Assignment expiration.
- Effective start and end dates.
- Scope compatibility.
- Duplicate or overlapping assignments according to the selected domain rules.
- Assignment to an inactive operator.
- Assignment to an inactive role.
- Invalid lifecycle transitions.

Test boundary conditions for effective dates, including exact start and expiration instants.

### 5.5 Authorization Delegation

Test:

- Delegation creation.
- Delegation activation.
- Delegation expiration.
- Delegation suspension.
- Delegation revocation.
- Delegated role restrictions.
- Maximum permitted scope.
- Assignable permission restrictions.
- Delegation by an unauthorized operator.
- Attempts to delegate authority beyond the delegator's own authority.

The system must reject privilege escalation even when the requested role and target scope are individually valid.

### 5.6 Customer Data Access Grants

Test:

- Access request creation.
- Purpose validation.
- Requested data-boundary validation.
- Approval.
- Rejection.
- Grant activation.
- Expiration.
- Revocation.
- Repeated approval or revocation.
- Access request by an ineligible operator.
- Access outside the approved boundary.
- Access after expiration.
- Access after revocation.

### 5.7 Emergency Access

Test:

- Emergency request creation.
- Incident reference validation.
- Approval or authorized emergency procedure.
- Activation.
- Expiration.
- Revocation.
- Post-incident review.
- Attempts to use emergency authorization as an ordinary permanent role.
- Attempts to exceed the emergency authorization boundary.

## 6. Authorization Testing

Authorization is the most important test area in Platform IAM.

Tests must evaluate the combination of identity, permission, scope, lifecycle, and target resource.

### 6.1 Authorization Decision Inputs

Test the evaluator against:

- Operator identity.
- Operator lifecycle.
- Authentication state.
- Permission identifier.
- Role lifecycle.
- Role assignment lifecycle.
- Assignment effective period.
- Assignment scope.
- Requested resource scope.
- Tenant and Academy ownership.
- Delegation constraints where relevant.
- Resource-specific policy results.

### 6.2 Permission Tests

Verify:

- An operator with the required permission can perform an allowed operation.
- An operator without the required permission is denied.
- A permission belonging to another authorization context is not accepted.
- A similarly named but unknown permission is denied.
- A deactivated role does not grant permissions.
- A revoked assignment does not grant permissions.
- An expired assignment does not grant permissions.
- A suspended operator cannot use otherwise valid assignments.

### 6.3 Scope Tests

Verify the scope hierarchy and restrictions.

| Assignment scope | Requested operation scope | Expected behavior |
|---|---|---|
| Platform | Platform | Allowed if permission and policy permit |
| Tenant A | Tenant A | Allowed if permission and policy permit |
| Tenant A | Tenant B | Denied |
| Academy A | Academy A | Allowed if permission and policy permit |
| Academy A | Academy B | Denied |
| Tenant A | Academy owned by Tenant A | Allowed only when the permission's scope rules permit |
| Tenant A | Academy owned by Tenant B | Denied |
| Resource A | Resource B | Denied |

These scenarios must follow the authorization catalog's declared scope compatibility rules.

A broader-looking scope must never be assumed to imply permission for every operation.

### 6.4 Multiple Assignments

Test:

- Multiple active assignments with different scopes.
- One permission granted through multiple roles.
- Revocation of one assignment while another remains active.
- Expiration of one assignment while another remains valid.
- Conflicting or overlapping assignment conditions.
- Assignment changes during an active session.

Authorization must be evaluated from the combined valid assignments according to the defined policy.

### 6.5 Authorization Freshness

Test:

- Role permission removal.
- Assignment revocation.
- Operator suspension.
- Delegation revocation.
- Grant revocation.
- Scope lifecycle changes.

Verify that cached authorization state cannot continue granting access beyond the documented freshness guarantees.

## 7. Identity and Authentication Testing

### 7.1 Identity Separation

Verify that Platform IAM does not authenticate users from:

- Tenant Administration IAM.
- Academy IAM.
- Other Academy databases.

Test that an Academy user with the same email address as a Platform Operator does not automatically acquire a Platform identity.

### 7.2 Authentication Behavior

Test:

- Valid credentials.
- Invalid credentials.
- Unknown account behavior.
- Locked account.
- Suspended operator.
- Deactivated operator.
- Password recovery.
- Password change.
- Session invalidation.
- Security stamp changes.
- MFA enrollment and verification where implemented.
- MFA recovery where implemented.

### 7.3 Account Enumeration

Public or externally reachable authentication and recovery flows must not disclose unnecessary information about whether an operator account exists.

Test response behavior and timing-sensitive differences where appropriate.

### 7.4 Session Security

Verify:

- Expired sessions are rejected.
- Revoked sessions are rejected according to the selected mechanism.
- Suspended operators cannot continue using existing sessions.
- Authentication state changes are reflected in protected requests.
- Tokens cannot be used outside their intended audience.
- Sensitive session data is not exposed in logs.

## 8. Application Testing

Application tests must verify use cases independently of HTTP and persistence implementations.

Test command and query handlers for:

- Successful execution.
- Invalid input.
- Missing records.
- Invalid lifecycle state.
- Unauthorized actor.
- Invalid scope.
- Failed external contract.
- Duplicate request.
- Concurrent modification.
- Audit requirements.
- Event creation.

### 8.1 Validation

Verify that application validation rejects:

- Missing required identifiers.
- Invalid permission codes.
- Invalid scope types.
- Invalid date ranges.
- Empty purpose descriptions.
- Invalid customer-data boundaries.
- Invalid incident references.
- Inconsistent Tenant and Academy identifiers.

### 8.2 Concurrency

Test concurrent attempts to:

- Revoke the same assignment.
- Change a role while an assignment is being evaluated.
- Approve the same access request.
- Activate and revoke the same grant.
- Consume the same integration event.

Concurrency controls must preserve domain invariants.

## 9. Persistence and Infrastructure Testing

### 9.1 EF Core Mapping

Verify:

- Correct entity relationships.
- Primary and alternate keys.
- Unique constraints.
- Required fields.
- Maximum lengths.
- Enum or state persistence.
- Foreign-key behavior within the module.
- Indexes for authorization queries.
- Date and timestamp precision.
- Concurrency tokens where required.

### 9.2 Database Isolation

Verify that Platform IAM persistence is isolated within the Control Plane data architecture.

Platform IAM must not query Academy operational databases directly.

### 9.3 Transaction Behavior

Verify:

- Domain changes and Outbox records are committed together.
- Failed transactions do not publish uncommitted events.
- Rollbacks leave no partially committed domain state.
- Retried commands do not duplicate business effects where idempotency is required.

### 9.4 Migration Testing

Verify:

- Initial schema creation.
- Migration from the previous schema.
- Migration rollback strategy where supported.
- Upgrade of existing Platform IAM data.
- Preservation of role assignments and security audit references.
- Migration behavior against a clean database.

### 9.5 ASP.NET Core Identity

Verify:

- Identity user creation.
- Password hashing configuration.
- Lockout behavior.
- Security stamp updates.
- Authentication persistence.
- User disabling and session invalidation.
- Identity migrations.
- Separation from Platform IAM role and permission persistence.

## 10. API and Presentation Testing

### 10.1 Authentication Enforcement

For every protected endpoint, verify:

- Anonymous requests are rejected.
- Authenticated unauthorized requests are denied.
- Authorized requests follow the intended application workflow.
- Invalid credentials do not reach protected application operations.

### 10.2 Authorization Enforcement

Verify every endpoint against its required permission and scope.

Do not rely solely on unit tests of authorization handlers. Exercise actual HTTP requests through the configured API Host.

### 10.3 Input Validation

Test:

- Missing body.
- Invalid JSON.
- Invalid identifiers.
- Unsupported scope.
- Invalid dates.
- Invalid enum values.
- Oversized input.
- Missing required fields.
- Unexpected fields where strict request contracts are used.

### 10.4 Response Contracts

Verify:

- Correct success status.
- Correct unauthorized response.
- Correct forbidden response.
- Correct validation response.
- Correct not-found behavior.
- Consistent error representation.
- No internal exception details or secrets in public responses.

### 10.5 Resource-Level Authorization

Verify that changing a resource identifier in a request cannot access another Tenant's or Academy's resource.

The server must resolve resource ownership independently.

### 10.6 API Contract Compatibility

Verify that request and response schemas match the documented API contract.

Breaking contract changes must be deliberate and versioned.

## 11. Integration Testing

### 11.1 Tenancy Integration

Test:

- Existing Tenant resolution.
- Unknown Tenant rejection.
- Existing Academy resolution.
- Unknown Academy rejection.
- Academy-to-Tenant ownership validation.
- Suspended Tenant behavior.
- Suspended Academy behavior.
- Archived target behavior.
- Tenant and Academy lifecycle event consumption.
- Authorization cache invalidation.

### 11.2 Subscription and Billing Integration

Test:

- Authorized subscription lookup.
- Unauthorized commercial operation.
- Tenant ownership mismatch.
- Invalid subscription lifecycle command.
- Subscription event consumption.
- Duplicate event delivery.
- Temporary unavailability of Subscription and Billing.

Platform IAM must not change subscription state through direct persistence access.

### 11.3 Provisioning Integration

Test:

- Authorized provisioning request.
- Unauthorized provisioning request.
- Academy ownership mismatch.
- Duplicate provisioning command.
- Provisioning status events.
- Retry authorization.
- Provisioning service unavailability.
- Failed provisioning recovery.

### 11.4 Audit Integration

Test:

- Successful security-event persistence.
- Failed audit persistence.
- Outbox-backed audit delivery.
- Correlation identifier propagation.
- Duplicate audit event handling.
- Sensitive data exclusion.
- Required audit behavior for critical operations.

### 11.5 Notification Integration

Test:

- Operator invitation notification.
- Security alert generation.
- Notification delivery failure.
- Retry behavior.
- Duplicate notification prevention where required.
- Exclusion of passwords, tokens, recovery codes, and MFA secrets.

## 12. Customer Data Access Security Testing

This area requires dedicated end-to-end security coverage.

### 12.1 Grant Validation

Test:

- Active valid grant.
- Missing grant.
- Rejected grant.
- Pending grant.
- Expired grant.
- Revoked grant.
- Grant belonging to another operator.
- Grant for another Tenant.
- Grant for another Academy.

### 12.2 Authorization Context

Test:

- Valid context signature or trusted authentication binding.
- Invalid signature.
- Modified context.
- Expired context.
- Wrong audience.
- Wrong operator.
- Wrong Tenant.
- Wrong Academy.
- Wrong grant.
- Unauthorized operation.
- Resource outside the approved data boundary.
- Replayed context where replay protection is required.

### 12.3 Academy Data Plane Enforcement

Verify that the receiving Academy boundary independently validates:

- Calling service identity.
- Context authenticity.
- Context audience.
- Grant status.
- Target Academy.
- Requested operation.
- Resource ownership.
- Data isolation.

A successful Platform IAM authorization decision must not bypass receiving-module enforcement.

### 12.4 Cross-Academy Isolation

Explicitly test:

1. Grant created for Academy A.
2. Request targets Academy A.
3. Same request is modified to target Academy B.
4. Receiving boundary rejects the modified request.

Also verify that two Academies belonging to the same Tenant remain isolated.

### 12.5 Revocation

Test revocation while:

- No request is running.
- A session is active.
- A previously issued context has not expired.
- A new operation is being initiated.

The implementation must meet its documented revocation freshness guarantees.

### 12.6 Database Access Restrictions

Verify that ordinary Platform IAM customer-data operations cannot:

- Retrieve Academy database credentials.
- Execute arbitrary SQL.
- Select another Academy database.
- Bypass the controlled gateway.
- Access unapproved data resources.

## 13. Emergency Access Security Testing

Test:

- Unauthorized emergency request.
- Missing incident reference.
- Invalid approval.
- Expired emergency authorization.
- Revoked emergency authorization.
- Wrong Academy.
- Wrong operation.
- Access beyond the emergency data boundary.
- Emergency access used as ordinary authorization.
- Missing post-incident review.
- Repeated emergency operation.
- Emergency access audit failure.

Verify that emergency access does not silently become an ordinary permanent role assignment.

## 14. Event and Messaging Testing

### 14.1 Outbox

Test:

- Event stored with domain transaction.
- Transaction rollback.
- Event publication success.
- Temporary publication failure.
- Retry.
- Permanent publication failure.
- Recovery of pending messages.

### 14.2 Inbox and Idempotency

Test:

- First delivery.
- Duplicate delivery.
- Concurrent duplicate delivery.
- Invalid event version.
- Malformed payload.
- Consumer failure.
- Retry after failure.

A repeated event must not repeat an irreversible business operation.

### 14.3 Event Ordering

Where business correctness depends on ordering, test:

- Older event arriving after newer event.
- Repeated lifecycle event.
- Delayed revocation event.
- Out-of-order activation and suspension.
- Reconciliation after missed events.

Consumers must not blindly apply stale state transitions.

## 15. Architecture Testing

Architecture tests must enforce the approved module boundaries.

Verify:

1. Domain has no dependency on Infrastructure.
2. Domain has no dependency on Presentation.
3. Application has no dependency on Presentation.
4. Application does not depend on another module's Infrastructure.
5. Platform IAM does not directly reference Tenancy internal persistence.
6. Platform IAM does not directly reference Subscription and Billing internal persistence.
7. Platform IAM does not directly reference Academy IAM or Academy persistence.
8. Presentation depends on its own Application contracts.
9. API Host composes modules without taking ownership of their business logic.
10. Cross-module communication uses published contracts.

The architecture test suite should detect prohibited project references and dependency cycles.

## 16. Security Regression Scenarios

The following scenarios must remain permanent regression tests.

| ID | Scenario | Expected result |
|---|---|---|
| SEC-001 | Suspended operator uses an active role assignment | Denied |
| SEC-002 | Operator assigns a role beyond delegation authority | Denied |
| SEC-003 | Tenant A operator accesses Tenant B | Denied |
| SEC-004 | Academy A assignment accesses Academy B | Denied |
| SEC-005 | Revoked assignment is used | Denied |
| SEC-006 | Expired assignment is used | Denied |
| SEC-007 | Inactive role grants permission | Denied |
| SEC-008 | Client supplies a forged scope identifier | Denied |
| SEC-009 | Customer-data access without a grant | Denied |
| SEC-010 | Customer-data grant is expired | Denied |
| SEC-011 | Customer-data grant is revoked | Denied |
| SEC-012 | Customer-data context has wrong audience | Denied |
| SEC-013 | Customer-data context targets another Academy | Denied |
| SEC-014 | Modified authorization context is submitted | Denied |
| SEC-015 | Emergency authorization is expired | Denied |
| SEC-016 | Emergency access exceeds approved boundary | Denied |
| SEC-017 | Audit failure occurs during a critical operation | Required safe failure or durable audit recovery |
| SEC-018 | Duplicate integration event is delivered | No duplicate business effect |
| SEC-019 | Identity session belongs to another identity context | Denied |
| SEC-020 | Tenancy ownership cannot be verified | Denied |

## 17. Test Data Strategy

Test data must be synthetic and isolated.

The test fixtures should support:

- Multiple Platform Operators.
- Multiple Platform Roles.
- Multiple permission sets.
- Multiple Tenant records.
- Multiple Academies under one Tenant.
- Academies under different Tenants.
- Active, suspended, and archived lifecycle states.
- Multiple role assignments with different scopes.
- Active and revoked delegations.
- Customer-data grants with different purposes and boundaries.
- Emergency access scenarios.
- Duplicate and delayed integration events.

A reusable test fixture should not hide important security conditions.

Tests must explicitly show the identity, permission, scope, and target resource involved in each security scenario.

## 18. Time and Determinism

Lifecycle and authorization tests must use controllable time.

Avoid tests that depend on the real current date or sleep-based timing.

Test:

- Assignment start boundary.
- Assignment expiration boundary.
- Delegation expiration boundary.
- Grant expiration boundary.
- Emergency authorization expiration.
- Session expiration.
- Event timestamp handling.

Use a test clock or equivalent abstraction to make time-dependent behavior deterministic.

## 19. Test Execution Strategy

Tests should be organized into execution groups.

| Group | Typical execution |
|---|---|
| Domain tests | Every relevant code change |
| Application tests | Every relevant code change |
| Architecture tests | Every relevant code change |
| Infrastructure tests | Relevant persistence or Identity changes |
| Presentation tests | API and authorization changes |
| Integration tests | Module and infrastructure integration changes |
| Security tests | Security-sensitive changes and release validation |
| End-to-end tests | Critical workflows and release validation |

The continuous integration pipeline should execute the appropriate groups automatically.

Security-critical changes must not bypass the relevant regression tests.

## 20. Quality Gates

Platform IAM must not be considered ready for production use unless:

1. All critical domain invariants are covered.
2. All protected endpoints enforce authentication and authorization.
3. Scope isolation scenarios pass.
4. Delegation privilege-escalation scenarios pass.
5. Operator suspension and revocation are enforced.
6. Customer-data access cannot bypass its grant and gateway boundaries.
7. Emergency access is independently restricted.
8. Critical security operations have reliable audit evidence.
9. Outbox and Inbox behavior is verified.
10. Architecture boundary tests pass.
11. No known critical or high-severity security regression remains unresolved.

Coverage percentages alone are not sufficient evidence of security correctness.

## 21. Explicitly Out-of-Scope Testing

The initial Platform IAM test strategy does not require:

- Multi-region authorization replication testing.
- Large-scale distributed microservice testing.
- Advanced chaos engineering.
- Formal verification of every authorization rule.
- AI-based security anomaly evaluation.
- Penetration testing of infrastructure that does not yet exist.
- Load testing of hypothetical future deployments.

These activities may be introduced when the corresponding architecture and deployment capabilities exist.

## 22. Related Documents

- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/04-architecture-decisions/ADR-0017-platform-iam-identity-and-authorization-boundary.md`
- `docs/04-architecture-decisions/ADR-0018-explicit-customer-data-access.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/07-api/platform-iam-api-contract.md`
- `docs/08-data/platform-iam-data-model.md`
- `docs/09-engineering/platform-iam-implementation-plan.md`

## 23. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM testing strategy |
