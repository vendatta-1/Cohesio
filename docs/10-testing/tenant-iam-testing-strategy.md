# Tenant Administration IAM — Testing Strategy

**Document ID:** COH-TEST-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**System:** Cohesio Control Plane

---

## 1. Purpose

This document defines the testing strategy for Tenant Administration IAM.

The objective is to verify that Tenant IAM:

- Authenticates Tenant administrators using its independent Identity context.
- Enforces Tenant membership and scoped authorization.
- Prevents cross-Tenant access.
- Enforces role assignment and delegation boundaries.
- Protects invitation and account lifecycle operations.
- Integrates safely with Tenancy, Subscription/Billing, Academy IAM, Notification, and Audit.
- Maintains consistency under retries, concurrency, and partial failures.
- Preserves the separation between Platform IAM, Tenant IAM, and Academy IAM.

Testing is required throughout implementation.

A feature is not complete merely because its endpoint returns a successful response.

## 2. Testing Principles

### 2.1 Test Observable Behavior

Tests should verify externally observable behavior and domain invariants rather than implementation details.

Avoid tests that simply reproduce the implementation logic in assertions.

### 2.2 Test Security Boundaries Explicitly

Authorization is a correctness requirement.

Every protected operation must be tested for:

- Unauthenticated callers.
- Authenticated callers without the permission.
- Callers with the permission at the wrong scope.
- Callers belonging to another Tenant.
- Suspended or revoked memberships.
- Suspended or deactivated accounts.
- Expired assignments and delegations.

### 2.3 Test Failure Paths

Test dependency failures, duplicate messages, retries, stale authorization state, concurrency conflicts, and uncertain outcomes.

A successful happy path is insufficient for IAM functionality.

### 2.4 Use Real Persistence for Persistence Guarantees

Unit tests may use test doubles for isolated domain behavior.

Database-specific guarantees must be tested against the actual relational database provider used by Cohesio.

In-memory database substitutes do not adequately test:

- Unique constraints.
- Transactions.
- Foreign keys.
- Concurrency.
- Filtered indexes.
- Isolation behavior.
- Provider-specific SQL behavior.

### 2.5 Deterministic Tests

Tests must not depend on:

- Real external email delivery.
- Public internet availability.
- Production credentials.
- Real customer data.
- Uncontrolled system time.
- Shared mutable test state.

Use controllable clocks, deterministic identifiers where appropriate, and isolated test data.

## 3. Testing Layers

| Layer | Purpose |
|---|---|
| Domain unit tests | Validate domain invariants and lifecycle |
| Application tests | Validate use cases and orchestration |
| Infrastructure tests | Validate EF Core persistence and integrations |
| API integration tests | Validate HTTP contracts and authorization |
| Security tests | Validate abuse resistance and isolation |
| Contract tests | Validate module integration boundaries |
| Architecture tests | Validate dependency and module ownership rules |
| End-to-end tests | Validate complete administrative workflows |

Each layer has a distinct responsibility.

Do not move all business-rule testing into API tests.

## 4. Test Project Structure

Suggested initial structure:

```text
tests/
  Cohesio.TenantIam.Domain.Tests/
  Cohesio.TenantIam.Application.Tests/
  Cohesio.TenantIam.Infrastructure.Tests/
  Cohesio.TenantIam.Presentation.Tests/
  Cohesio.TenantIam.Integration.Tests/
  Cohesio.Architecture.Tests/
```

Responsibilities:

### 4.1 Domain Tests

Test:

- TenantAccount lifecycle.
- TenantMembership lifecycle.
- Role assignment lifecycle.
- Delegation lifecycle.
- Invitation lifecycle.
- Provisioning request lifecycle.
- Security policy invariants.
- Ownership protection rules.

### 4.2 Application Tests

Test:

- Use-case orchestration.
- Authorization before mutation.
- Tenant and Academy ownership validation.
- Delegation validation.
- Transaction coordination.
- Outbox creation.
- Idempotent command handling.

### 4.3 Infrastructure Tests

Test:

- EF Core mappings.
- Database constraints.
- Queries and indexes where critical.
- Identity persistence separation.
- Transaction behavior.
- Outbox and inbox processing.
- Concurrency behavior.

### 4.4 Presentation Tests

Test:

- HTTP routes.
- Authentication schemes.
- Request validation.
- Response contracts.
- Error mapping.
- Pagination.
- Authorization enforcement.

### 4.5 Integration Tests

Test workflows across actual module boundaries using controlled implementations or running module components.

### 4.6 Architecture Tests

Test dependency restrictions and module ownership.

## 5. Test Environment

The initial integration environment should use:

- The production database provider.
- Isolated database instances or schemas per test run.
- ASP.NET Core test hosting.
- Test authentication handlers where appropriate.
- A controllable clock.
- A deterministic notification adapter.
- Controlled Tenancy and Subscription/Billing contracts.
- Controlled Academy IAM integration.
- Test outbox and inbox workers.

External services must be replaceable through explicit integration contracts.

Tests must not require production infrastructure.

## 6. Domain Testing

### 6.1 TenantAccount

Verify:

- A new account begins in its expected lifecycle state.
- Valid activation succeeds.
- Invalid lifecycle transitions are rejected.
- Suspension prevents normal administrative operations.
- Deactivation preserves historical membership references.
- Account suspension does not automatically delete memberships.
- Reactivation does not silently reactivate revoked memberships.

### 6.2 TenantMembership

Verify:

- Membership belongs to one Tenant and one account.
- Membership activation follows its lifecycle.
- Suspended membership cannot authorize Tenant operations.
- Revoked membership cannot authorize Tenant operations.
- Revoking a membership does not suspend the account.
- Membership in one Tenant does not grant access to another Tenant.
- Duplicate membership creation is prevented.
- Membership state changes preserve historical information.

### 6.3 Role Assignments

Verify:

- Assignment requires a valid membership.
- Assignment requires an active assignable role.
- Effective dates are enforced.
- Expired assignments cannot authorize operations.
- Suspended assignments cannot authorize operations.
- Revoked assignments cannot authorize operations.
- Assignment scope is explicit.
- Tenant scope does not implicitly become global Platform scope.
- Academy scope cannot target an Academy belonging to another Tenant.
- Resource scope is validated by the resource-owning module.
- Assignment history is retained.

### 6.4 Protected Ownership

Verify:

- Ordinary role assignment cannot create Tenant ownership.
- A protected ownership identifier cannot be submitted as a normal assignable role.
- Ordinary administrators cannot bypass ownership protection.
- The last required owner cannot be removed through an ordinary membership operation.
- Ownership recovery requires its dedicated authorized workflow.
- Ownership transfer cannot be performed through ordinary role assignment.

The exact ownership aggregate remains subject to the ownership design decision.

### 6.5 Delegation

Verify:

- Delegation requires an authorized delegator.
- Delegator cannot delegate permissions they do not possess.
- Delegation cannot exceed delegator scope.
- Delegation cannot grant protected ownership.
- Expired delegation cannot authorize new assignments.
- Suspended delegation cannot authorize new assignments.
- Revoked delegation cannot authorize new assignments.
- Delegation requires a valid delegate membership.
- Delegator and delegate must belong to the same Tenant.
- Delegation duration follows policy.
- Existing assignments remain independent after delegation revocation unless another policy explicitly revokes them.

### 6.6 Invitations

Verify:

- Invitation creation requires permission.
- Invitation token is unpredictable.
- Only a token hash or protected representation is persisted.
- Invitation expires at the configured time.
- Revoked invitation cannot be accepted.
- Expired invitation cannot be accepted.
- Accepted invitation cannot be accepted again.
- Acceptance creates exactly one membership.
- Repeated acceptance is safe.
- Email ownership is verified.
- The recipient cannot change the invited Tenant.
- The recipient cannot choose an unauthorized role.
- Initial assignments are revalidated at acceptance time.
- An invitation does not reveal account existence before verification.

### 6.7 Academy Provisioning Requests

Verify:

- Provisioning request requires authorization.
- Request references the correct Tenant.
- Subscription entitlements are checked through the owning contract.
- Request creation is idempotent.
- Repeated requests with the same key do not create duplicate Academies.
- A failed request preserves safe failure information.
- Unknown outcomes trigger reconciliation.
- Tenant IAM never creates Academy database records directly.

## 7. Application Testing

Application tests must verify use-case orchestration.

### 7.1 Authorization Ordering

For every privileged command:

1. Authenticate the caller.
2. Resolve Tenant context.
3. Validate membership lifecycle.
4. Validate permission and scope.
5. Validate delegation where applicable.
6. Validate resource ownership and lifecycle.
7. Execute the operation.
8. Persist audit and required integration messages.

Tests must prove that unauthorized requests do not mutate business state.

### 7.2 Tenant Context Resolution

Test:

- Missing Tenant context on a Tenant-scoped endpoint.
- Malformed Tenant identifier.
- Unknown Tenant.
- Caller without membership.
- Caller with inactive membership.
- Caller with suspended membership.
- Caller with revoked membership.
- Account suspended after a previously successful login.
- Caller with memberships in multiple Tenants, if that provisional capability is retained.
- Tenant context changed between requests.

### 7.3 Academy Scope Validation

Test:

- Academy belongs to requested Tenant.
- Academy belongs to another Tenant.
- Academy does not exist.
- Academy is suspended.
- Academy is inactive.
- Tenancy integration is unavailable.
- Ownership cannot be established.

When authoritative ownership cannot be established, protected operations fail closed.

### 7.4 Authorization Cache

Test:

- Cached permission lookup.
- Role assignment change invalidates relevant authorization state.
- Membership revocation invalidates relevant authorization state.
- Account suspension invalidates relevant authorization state.
- Delegation revocation invalidates relevant authorization state.
- Cache expiration restores authoritative lookup.
- Cache failure does not grant access.
- Stale authorization state never remains valid beyond the documented maximum staleness bound.

## 8. API Integration Testing

### 8.1 Authentication

Verify:

- Tenant IAM authentication succeeds for valid Tenant IAM credentials.
- Invalid credentials fail.
- Platform IAM tokens are rejected by Tenant IAM endpoints.
- Academy IAM tokens are rejected by Tenant IAM endpoints.
- Expired credentials fail.
- Suspended accounts cannot continue normal privileged operations.
- Authentication responses do not reveal unnecessary account information.

### 8.2 Endpoint Authorization

For every endpoint, test:

- Unauthenticated caller.
- Authenticated caller without permission.
- Caller with correct permission and scope.
- Caller with permission at incorrect scope.
- Caller from another Tenant.
- Suspended membership.
- Revoked membership.
- Expired role assignment.
- Revoked role assignment.

Use a shared endpoint authorization test suite where appropriate.

### 8.3 HTTP Contracts

Verify:

- Correct route and HTTP method.
- Request validation.
- Response status codes.
- Response DTO shape.
- Stable error codes.
- Problem Details format.
- Pagination defaults and maximums.
- Sorting and filtering validation.
- Correlation identifiers.
- ETag or concurrency behavior where implemented.
- No internal exception details leak through responses.

### 8.4 Information Disclosure

Verify:

- Invitation endpoints do not disclose whether an account exists.
- Unauthorized callers cannot enumerate Tenant memberships.
- Academy details are not disclosed across Tenant boundaries.
- Audit results do not expose another Tenant's records.
- Identity secrets are never returned.

## 9. Infrastructure and Persistence Testing

### 9.1 Identity Persistence Separation

Verify:

- Tenant IAM uses its own Identity configuration.
- Tenant IAM Identity tables are separate from Platform IAM tables.
- Tenant IAM Identity records cannot be read through Platform IAM repositories.
- Academy IAM credentials are not stored in Control Plane Tenant IAM tables.
- TenantAccount maps to exactly one Tenant IAM Identity user.
- Identity deletion behavior does not silently cascade-delete required domain history.

### 9.2 Relational Constraints

Test:

- Unique Identity user association.
- Unique Tenant membership per account.
- Unique role code.
- Unique permission code.
- Unique role-permission mapping.
- Valid membership references.
- Valid role assignment references.
- Valid delegation references.
- Unique invitation token hash.
- Unique idempotency key.
- Unique inbox message identity.
- One active security policy per Tenant.

### 9.3 Transaction Boundaries

Verify:

- Membership creation and audit record commit together.
- Role assignment and audit record commit together.
- Provisioning request and outbox message commit together.
- Invitation acceptance and membership creation commit atomically.
- Failed local transactions do not leave partial state.
- Cross-module operations do not depend on distributed ACID transactions.

### 9.4 Concurrency

Test:

- Two simultaneous invitation acceptances.
- Two simultaneous membership creation attempts.
- Concurrent role assignment and revocation.
- Concurrent delegation revocation and assignment creation.
- Concurrent updates to security policy.
- Concurrent processing of the same idempotency key.
- Concurrent processing of the same inbox message.

The result must preserve domain invariants.

## 10. Security Testing

### 10.1 Cross-Tenant Isolation

Test that Tenant A cannot:

- Read Tenant B memberships.
- Modify Tenant B memberships.
- Assign roles to Tenant B memberships.
- Revoke Tenant B role assignments.
- Read Tenant B delegations.
- Read Tenant B invitations.
- Read Tenant B audit records.
- View Tenant B provisioning requests.
- Invite administrators into Tenant B.
- Provision Academies under Tenant B.

Test direct identifier substitution in route parameters, request bodies, query parameters, and headers.

### 10.2 Broken Object Level Authorization

For every endpoint accepting a resource identifier:

- Supply an identifier owned by the caller's Tenant.
- Supply an identifier owned by another Tenant.
- Supply a random identifier.
- Supply a valid identifier after its resource has been revoked or deactivated.

Verify no unauthorized read or mutation occurs.

### 10.3 Privilege Escalation

Test:

- Self-assignment of a more privileged role.
- Assignment of a role outside delegator authority.
- Assignment to another Tenant's membership.
- Academy scope escalation.
- Resource scope substitution.
- Protected ownership role injection.
- Manipulated permission claims.
- Modified JWT role claims.
- Direct invocation of privileged endpoints.

### 10.4 Invitation Attacks

Test:

- Token guessing resistance.
- Token replay.
- Expired token.
- Revoked token.
- Token reuse after acceptance.
- Email substitution.
- Tenant substitution.
- Role substitution.
- Concurrent acceptance.
- Token leakage through logs or telemetry.
- Excessive invitation attempts.

### 10.5 Authentication and Session Security

Test:

- Password policy.
- Lockout behavior.
- MFA enforcement when configured.
- Session expiry.
- Session revocation.
- Refresh-token rotation and reuse detection if applicable.
- Security stamp invalidation.
- Account suspension after authentication.
- Cross-context token rejection.

### 10.6 Audit Integrity

Test:

- Privileged actions create audit records.
- Unauthorized attempts produce required security telemetry.
- Audit records cannot be modified through ordinary application APIs.
- Audit metadata excludes secrets.
- Correlation identifiers link relevant operations.
- Audit access remains Tenant-scoped.

### 10.7 Abuse and Rate Limiting

Test rate limits for:

- Authentication attempts.
- Invitation creation.
- Invitation acceptance.
- Session operations.
- Audit exports.
- Expensive administrative queries.

Verify rate limiting does not create an account-enumeration side channel.

## 11. Integration Contract Testing

### 11.1 Tenancy

Verify:

- Tenant existence lookup.
- Tenant lifecycle lookup.
- Academy ownership validation.
- Academy lifecycle validation.
- Provisioning request submission.
- Provisioning result handling.
- Duplicate request handling.
- Dependency outage behavior.

### 11.2 Subscription/Billing

Verify:

- Subscription summary retrieval.
- Entitlement validation.
- Subscription unavailable.
- PastDue state behavior.
- Grace period behavior.
- Expired subscription behavior.
- Entitlement change during provisioning.

Subscription status must not directly mutate Tenant IAM account or membership lifecycle.

### 11.3 Academy IAM

Verify:

- Administrator invitation request contract.
- Target Academy validation.
- Academy role policy validation.
- Duplicate request handling.
- Rejected invitation request.
- Delayed response.
- Unknown outcome reconciliation.
- Academy IAM unavailability.

Tenant IAM must never create Academy credentials.

### 11.4 Notification

Verify:

- Invitation notification request.
- Delivery success.
- Delivery failure.
- Retry behavior.
- Duplicate delivery prevention where supported.
- No raw token in logs or unrelated events.

### 11.5 Audit

Verify:

- Audit record creation.
- Required fields.
- Failure handling.
- Durable recording of privileged operations.
- No sensitive payload leakage.

## 12. Outbox and Inbox Testing

### 12.1 Outbox

Verify:

- Message is committed with the local business transaction.
- Failed transaction does not publish a message.
- Successful transaction eventually publishes.
- Publisher retry works.
- Duplicate publication is safely handled by consumers.
- Poison messages enter the configured failure handling process.
- Reconciliation identifies stuck messages.

### 12.2 Inbox

Verify:

- First delivery is processed.
- Duplicate delivery is ignored or safely acknowledged.
- Invalid messages are rejected.
- Message authenticity is validated.
- Handler failure can be retried.
- Permanent failure is observable.
- Reconciliation identifies missing or inconsistent results.

## 13. End-to-End Scenarios

The following scenarios validate complete workflows across the relevant modules.

### Scenario A — Initial Tenant Administrator

1. A Tenant administrator invitation is created.
2. Notification delivery is requested.
3. Recipient verifies email ownership.
4. Tenant IAM Identity account is created or associated.
5. TenantMembership is created.
6. Authorized initial role assignments are created.
7. Invitation becomes accepted.
8. Audit records are available.
9. The administrator authenticates and accesses authorized Tenant operations.

Expected: one account association, one membership, correct role assignments, no duplicate acceptance.

### Scenario B — Invite an Additional Tenant Administrator

1. Existing administrator authenticates.
2. Tenant context is resolved.
3. Delegation authority is checked.
4. Invitation is created.
5. Recipient accepts.
6. Membership and authorized role assignments are created.

Expected: the inviter cannot grant more authority than permitted.

### Scenario C — Administrator Becomes Suspended

1. Membership is active.
2. A privileged operation succeeds.
3. Membership is suspended.
4. The same operation is attempted again.

Expected: the second operation fails even if an earlier token or cached authorization result exists.

### Scenario D — Academy Provisioning

1. Tenant administrator requests Academy creation.
2. Tenant authorization is evaluated.
3. Subscription entitlement is checked.
4. Provisioning request and outbox message are persisted.
5. Tenancy processes the request.
6. Result is returned asynchronously.
7. Tenant IAM updates the request.
8. The administrator retrieves the result.

Expected: retries do not create duplicate Academies.

### Scenario E — Academy Administrator Invitation

1. Tenant administrator selects an Academy.
2. Academy ownership is validated.
3. Tenant permission is checked.
4. Request is sent to Academy IAM.
5. Academy IAM validates the requested role.
6. Academy IAM owns invitation and account creation.
7. Tenant IAM records the result.

Expected: Tenant IAM never receives or stores Academy credentials.

### Scenario F — Cross-Tenant Attack

1. Administrator authenticates in Tenant A.
2. Administrator substitutes Tenant B identifiers.
3. Administrator attempts to read and mutate Tenant B resources.

Expected: all operations are denied or return a non-disclosing not-found response.

### Scenario G — Delegation Revocation

1. Administrator creates a delegation.
2. Delegate assigns an allowed role.
3. Delegation is revoked.
4. Delegate attempts another assignment.
5. Previously created assignment remains governed by its own lifecycle.

Expected: revoked delegation cannot authorize new operations.

## 14. Architecture Testing

Architecture tests must verify:

- Tenant IAM Domain has no ASP.NET Core dependencies.
- Tenant IAM Domain does not reference Infrastructure or Presentation.
- Application depends on Domain abstractions.
- Presentation does not access Infrastructure DbContexts directly.
- Tenant IAM does not reference Platform IAM persistence internals.
- Tenant IAM does not reference Academy IAM persistence internals.
- Tenant IAM does not access Tenancy DbContexts directly.
- Tenant IAM does not access Subscription/Billing repositories directly.
- Cross-module communication uses explicit contracts.
- API Host composes modules without owning their endpoint logic.
- No module references another module's internal implementation.

Architecture tests should be automated and executed in CI.

## 15. Test Data and Isolation

Each test must establish its own required data.

Recommended fixtures:

- Tenant A and Tenant B.
- Account A and Account B.
- Active, suspended, and revoked memberships.
- Tenant administrator role.
- Tenant billing administrator role.
- Tenant auditor role.
- Valid and invalid role assignments.
- Active, suspended, expired, and revoked delegations.
- Pending, accepted, expired, and revoked invitations.
- Academy records belonging to different Tenants.
- Subscription states covering permitted and restricted operations.

Do not share mutable database state across parallel tests unless isolation is guaranteed.

Use unique test identifiers and clean up only test-owned resources.

## 16. Test Execution Strategy

### 16.1 During Development

Run focused tests for the affected layer.

Examples:

- Domain lifecycle changes → Domain tests.
- Authorization use case changes → Application tests.
- EF Core mapping changes → Infrastructure tests.
- Endpoint changes → Presentation tests.
- Integration message changes → Contract and integration tests.

### 16.2 Before Completing a Feature

Run:

- Relevant unit tests.
- Relevant persistence tests.
- Relevant API authorization tests.
- Relevant integration tests.
- Relevant architecture tests.

### 16.3 Before Milestone Completion

Run the complete Tenant IAM test suite.

Required categories:

- Domain.
- Application.
- Infrastructure.
- Presentation.
- Security.
- Integration.
- Architecture.
- End-to-end critical workflows.

### 16.4 CI

The CI pipeline must:

1. Restore dependencies.
2. Build the solution.
3. Run unit tests.
4. Run integration tests using the required database service.
5. Run architecture tests.
6. Publish test results.
7. Fail on unsuccessful required tests.

Security-sensitive tests must not be silently excluded from the pipeline.

## 17. Coverage Expectations

Coverage is a diagnostic measure, not proof of correctness.

Prioritize coverage of:

- Authorization decisions.
- Membership lifecycle.
- Role assignment invariants.
- Delegation boundaries.
- Invitation acceptance.
- Protected ownership rules.
- Tenant isolation.
- Idempotency.
- Outbox/inbox processing.
- Security-sensitive failure paths.

Do not optimize for a global percentage at the expense of meaningful assertions.

Critical security and domain rules require explicit tests even when line coverage is already high.

## 18. Definition of Done

Tenant IAM implementation is not complete until:

- Required domain tests pass.
- Required application tests pass.
- Persistence constraints are verified against the real database provider.
- Protected API endpoints have authorization tests.
- Cross-Tenant isolation tests pass.
- Invitation security tests pass.
- Delegation and role escalation tests pass.
- Concurrency tests cover critical operations.
- Outbox and inbox reliability tests pass.
- Integration contracts are verified.
- Architecture tests pass.
- Critical end-to-end workflows pass.
- No known critical security failure remains unresolved.
- Test results are available in CI.

## 19. Open Decisions

The following testing decisions depend on implementation choices:

1. Exact database provider and test container strategy.
2. Authentication model and session test implementation.
3. Required MFA test coverage.
4. Security scanning tools and CI integration.
5. Performance and load-test thresholds.
6. Audit retention verification.
7. Whether external penetration testing is required before production.
8. Whether dedicated multi-Tenant membership behavior remains in scope.

These choices do not justify postponing the functional and security tests already defined here.

---

**End of Document**
