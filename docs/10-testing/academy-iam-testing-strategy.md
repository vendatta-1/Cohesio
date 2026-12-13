# Academy IAM — Testing Strategy

**Document ID:** COH-TEST-ACADEMY-IAM
**Version:** 0.1
**Status:** Initial Draft
**Bounded Context:** Academy IAM
**System:** Cohesio

---

## 1. Purpose

This document defines the testing strategy for Academy IAM.

It establishes the testing approach for:

- Academy-local authentication.
- Account and membership lifecycle.
- Roles and permissions.
- Scoped authorization.
- Delegation.
- Invitations.
- Student self-registration.
- Instructor onboarding.
- People integration.
- Security policies.
- Session management.
- Audit.
- Database isolation.
- Reliable messaging.
- API behavior.
- Operational readiness.

Testing MUST verify both successful operations and unauthorized or invalid operations.

Security-sensitive workflows require negative tests, not only successful-path coverage.

## 2. Testing Principles

1. Security rules MUST be tested at the application and API boundaries.
2. Domain invariants MUST be tested independently of infrastructure.
3. Persistence behavior MUST be tested against the actual relational database provider.
4. Academy isolation MUST be tested explicitly.
5. Integration failure and recovery MUST be tested.
6. Authorization tests MUST cover scope boundaries.
7. Identity lockout and administrative suspension MUST be tested separately.
8. Existing account invitation acceptance MUST preserve credentials.
9. Role assignments MUST be tested independently of account creation.
10. Tests MUST be deterministic and repeatable.
11. Security-sensitive tests MUST include unauthorized scenarios.
12. No test may depend on production data or credentials.

## 3. Test Project Structure

Recommended structure:

```text
tests/
  Modules/
    AcademyIAM/
      AcademyIAM.Domain.Tests/
      AcademyIAM.Application.Tests/
      AcademyIAM.Infrastructure.Tests/
      AcademyIAM.Presentation.Tests/
      AcademyIAM.Integration.Tests/
      AcademyIAM.Architecture.Tests/
      AcademyIAM.Security.Tests/
```

### Domain Tests

Verify domain behavior without database or HTTP dependencies.

### Application Tests

Verify commands, queries, validation, authorization orchestration, and transaction boundaries.

### Infrastructure Tests

Verify Identity integration, EF Core mappings, migrations, persistence, and messaging infrastructure.

### Presentation Tests

Verify HTTP routing, request validation, response contracts, and endpoint authorization.

### Integration Tests

Verify interaction with Tenancy, People, Notification, Audit, and Control Plane projections.

### Architecture Tests

Verify module dependency rules and project boundaries.

### Security Tests

Verify isolation, authentication abuse resistance, privilege escalation protection, and sensitive-data handling.

## 4. Testing Pyramid

The testing strategy uses the following distribution as a planning guideline:

| Test level | Purpose |
|---|---|
| Unit | Domain invariants and application rules |
| Integration | Persistence and module contracts |
| API | HTTP behavior and authorization |
| Security | Adversarial and negative scenarios |
| Operational | Migration, recovery, and observability |

Unit tests SHOULD be numerous and fast.

Integration and security tests MUST cover high-risk behavior even when they require more infrastructure.

The percentages of test types are not release criteria by themselves.

## 5. Domain Testing

### 5.1 Account Lifecycle

Test:

- PendingActivation account activation.
- Active account suspension.
- Suspended account reactivation.
- Active account deactivation.
- Invalid lifecycle transitions.
- Repeated transition commands.
- Status timestamp consistency.
- Account lifecycle independence from Identity lockout.

### 5.2 Membership Lifecycle

Test:

- Membership creation.
- Pending membership activation.
- Active membership suspension.
- Suspended membership reactivation.
- Membership revocation.
- Revoked membership cannot be reactivated.
- Account can remain after membership revocation.
- Account cannot have multiple ordinary memberships in one Academy.

### 5.3 Roles and Permissions

Test:

- Role creation.
- Role deactivation.
- Protected system role modification rejection.
- Permission registration.
- Duplicate permission rejection.
- Role-permission association.
- Inactive permission behavior.
- Unknown permission denial.
- Role catalog invariants.

### 5.4 Role Assignments

Test:

- Academy-scoped assignment.
- Branch-scoped assignment.
- Resource-scoped assignment.
- Invalid scope rejection.
- Assignment expiration.
- Assignment suspension.
- Assignment revocation.
- Revoked assignment terminal behavior.
- Duplicate active assignment prevention.
- Account and membership ownership consistency.

### 5.5 Delegation

Test:

- Valid delegation creation.
- Delegation scope restriction.
- Grantable role restriction.
- Delegation expiration.
- Delegation suspension.
- Delegation revocation.
- Delegation cannot exceed delegator authority.
- Revoked delegation cannot authorize new assignments.

### 5.6 Invitations

Test:

- Invitation creation.
- Invitation delivery.
- Invitation acceptance.
- Invitation expiration.
- Invitation revocation.
- Invitation resend.
- Single-use token enforcement.
- Existing-account acceptance.
- New-account activation.
- Inviter authority revalidation.
- Requested role and scope validation.

## 6. Application Testing

Application tests MUST verify complete use-case behavior.

### Authentication

- Login validates the Academy-local account.
- Suspended accounts cannot authenticate.
- Deactivated accounts cannot authenticate.
- Locked accounts cannot authenticate.
- Inactive membership blocks protected operations.
- Logout revokes the intended session.
- Refresh follows rotation and replay protection.
- Recovery does not disclose account existence.

### Registration

- Registration policy controls availability.
- Student role is assigned by server-side policy.
- Client role selection is rejected or ignored.
- Duplicate registration does not disclose account existence.
- Person creation is coordinated through People.
- Existing accounts are not duplicated.
- Failed People integration is recoverable.

### Account Administration

- Unauthorized account suspension is rejected.
- Authorized suspension updates account state.
- Reactivation follows policy.
- Deactivation preserves historical records.
- Every privileged state change generates the required audit event.

### Authorization

- Permission resolution uses current assignment state.
- Expired assignments are denied immediately.
- Suspended memberships are denied.
- Revoked assignments are denied.
- Delegation is checked during privileged assignment.
- Resource authorization is delegated to the owning module.
- Missing authorization data fails closed.

## 7. Infrastructure Testing

### 7.1 Identity Persistence

Test:

- Identity user creation and retrieval.
- Password hashing.
- Password verification.
- Password change.
- Security stamp update.
- Email confirmation.
- Lockout persistence.
- Two-factor configuration.
- Normalized username uniqueness.
- Normalized email behavior.

### 7.2 EF Core Persistence

Test:

- Entity mappings.
- Primary keys.
- Foreign keys.
- Unique constraints.
- Concurrency tokens.
- Required fields.
- Enum/status conversions.
- Query filters where applicable.
- Migration creation and execution.
- Transaction boundaries.

Use the actual selected relational database provider for persistence integration tests. An in-memory substitute is not sufficient to validate relational constraints or provider-specific behavior.

### 7.3 Outbox and Inbox

Test:

- Domain changes and outbox insertion commit atomically.
- Failed publication remains retryable.
- Successful publication updates message state.
- Duplicate consumption is ignored safely.
- Consumer failures are recoverable.
- Poison messages can be isolated.
- Reconciliation detects missing projection updates.

### 7.4 Session Persistence

Test:

- Session creation.
- Refresh-token hash persistence.
- Session expiration.
- Session revocation.
- Token rotation.
- Replay detection.
- Account-wide revocation.

Raw tokens MUST NOT appear in persistence records or diagnostic output.

## 8. API Testing

### 8.1 Authentication Endpoints

Test:

- Login success.
- Invalid credentials.
- Lockout.
- Suspended account.
- Deactivated account.
- Logout.
- Refresh.
- MFA challenge.
- MFA verification.
- Password recovery.
- Password reset.
- Email verification.

### 8.2 Registration Endpoints

Test:

- Registration enabled.
- Registration disabled.
- Student role assigned by policy.
- Instructor role cannot be requested publicly.
- Duplicate account behavior.
- Invalid payload.
- Rate limiting.
- Safe response for unknown email.

### 8.3 Invitation Endpoints

Test:

- Create invitation.
- Read invitation.
- Resend invitation.
- Revoke invitation.
- Accept invitation.
- Expired invitation.
- Invalid token.
- Replayed token.
- Existing account acceptance.
- Existing credentials preserved.
- Unauthorized inviter.
- Revoked inviter authority before acceptance.

### 8.4 Administrative Endpoints

Test:

- Account listing.
- Account details.
- Account lifecycle changes.
- Membership lifecycle changes.
- Role catalog.
- Permission catalog.
- Role assignment.
- Role revocation.
- Delegation administration.
- Security policy administration.
- Session administration.
- Audit queries.

### 8.5 API Contract

Test:

- Correct HTTP status codes.
- Correct response schemas.
- Validation error structure.
- Problem-details format.
- Pagination boundaries.
- Maximum page size.
- Concurrency conflict responses.
- Idempotency behavior.
- OpenAPI contract generation.

## 9. Security Testing

Security tests are release-critical.

### 9.1 Authentication Abuse

Test:

- Brute-force login attempts.
- Rate-limit enforcement.
- Account enumeration.
- Password reset abuse.
- Email verification replay.
- Invitation token replay.
- Refresh-token replay.
- Session fixation resistance.
- Invalid token signatures.
- Expired tokens.

### 9.2 Privilege Escalation

Test:

- Student cannot grant Instructor role.
- Instructor cannot grant administrative roles without delegation.
- Branch administrator cannot assign roles outside permitted Branch scope.
- Administrator cannot grant a role beyond delegated authority.
- Revoked delegation cannot authorize a new assignment.
- Client cannot modify protected role identifiers to bypass validation.
- Protected ownership cannot be acquired through ordinary role assignment.
- Role changes do not bypass audit.

### 9.3 Scope Bypass

Test:

- Branch A assignment does not grant access to Branch B.
- Academy scope does not become Platform scope.
- Resource scope cannot be forged through request payload.
- Cross-Academy resource IDs are rejected.
- Missing scope metadata results in denial.
- Expired scope assignments are denied.
- Parent scope behavior follows the approved authorization model.

### 9.4 Data Exposure

Test:

- Password hashes are never returned.
- Refresh tokens are never exposed in logs.
- MFA secrets are never returned after enrollment.
- Recovery codes are shown only through the approved one-time process.
- Invitation token hashes are not exposed.
- Security policy responses exclude secrets.
- Account queries return only authorized fields.
- Audit queries enforce access permissions.

### 9.5 Cross-Academy Isolation

Test:

- Account in Academy A cannot authenticate against Academy B.
- Identical emails may exist independently in separate Academies.
- Academy A cannot read Academy B account records.
- Academy A cannot revoke Academy B sessions.
- Academy A cannot resolve Academy B role assignments.
- Request parameters cannot select another Academy database.
- Background messages cannot execute against the wrong Academy.
- Academy database restore cannot silently attach data to another Academy.

## 10. People Integration Testing

Test:

- Account creation can coordinate Person creation.
- Existing Person association is reused only after verification.
- Duplicate Person association is rejected.
- PersonAccountLink remains People-owned.
- StudentProfile is not automatically created unless required by the People workflow.
- InstructorProfile is not automatically created merely because an Instructor role is assigned.
- Removing an IAM role does not delete People profiles.
- Account deactivation does not delete Person.
- Failed People integration is retried.
- Reconciliation repairs incomplete integration state.

## 11. Tenancy Integration Testing

Test:

- Verified Academy domain resolves correctly.
- Unknown domain is rejected.
- Academy database registration is required.
- Suspended Academy blocks prohibited operations.
- Inactive Academy blocks protected operations.
- Branch identifiers belong to the resolved Academy.
- Academy context cannot be overridden by client input.
- Database routing remains consistent throughout a request.

## 12. Notification Integration Testing

Test:

- Invitation delivery request is created.
- Email verification delivery request is created.
- Recovery delivery request is created.
- Delivery failure does not falsely mark an invitation as accepted.
- Retry does not create duplicate invitation state.
- Delivery status is observable.
- Notification payload excludes unnecessary secrets and personal information.

## 13. Audit Testing

Test:

- Successful privileged changes generate audit records.
- Failed privileged attempts generate required security events.
- Actor identity is recorded correctly.
- Target identity is recorded correctly.
- Correlation IDs are preserved.
- Audit metadata excludes secrets.
- Ordinary application operations cannot modify historical audit records.
- Audit access is permission-protected.
- Audit access itself generates an audit record.

## 14. Concurrency and Reliability Testing

Test:

- Two administrators cannot create duplicate active assignments concurrently.
- Invitation acceptance cannot succeed twice.
- Concurrent role revocation and authorization evaluation fail safely.
- Concurrent account suspension and login cannot leave an active authenticated session contrary to policy.
- Outbox publication retries safely.
- Duplicate events do not duplicate state.
- Database transaction failure does not leave partial local IAM state.
- Background expiry processing is not required for immediate denial.
- Reconciliation detects incomplete cross-module workflows.

## 15. Architecture Testing

Automated architecture tests MUST enforce:

- Domain does not reference Infrastructure.
- Domain does not reference Presentation.
- Application does not reference Presentation.
- Presentation does not access Infrastructure persistence directly.
- Academy IAM does not access People DbContext.
- Academy IAM does not access Tenancy DbContext.
- Academy IAM does not access another Academy's persistence.
- Cross-module communication uses explicit contracts.
- API Host composes modules without becoming a business-logic owner.

## 16. Test Data Strategy

Use deterministic test fixtures.

Required test identities:

- Academy Owner.
- Academy Admin.
- Branch Admin.
- Instructor.
- Student.
- Account without active membership.
- Suspended account.
- Locked account.
- Deactivated account.
- Expired role assignment.
- Revoked role assignment.
- Delegated administrator.
- Administrator with insufficient delegation.

Required Academy fixtures:

- Academy A.
- Academy B.
- Two Branches in Academy A.
- At least one Branch in Academy B.
- Matching email addresses across separate Academies.

Test data MUST be isolated between test runs.

No production personal information may be used.

## 17. Test Environment Strategy

### Unit Environment

- No database required.
- Deterministic clock.
- Controlled identifiers.
- Fake external contracts where appropriate.

### Integration Environment

- Real relational database provider.
- Isolated test database.
- Real EF Core migrations.
- Controlled message transport or deterministic test harness.
- Mocked external delivery provider where necessary.

### API Environment

- Hosted API test server.
- Real authentication middleware.
- Real authorization pipeline.
- Isolated Academy database.
- Deterministic test identities.

### Security Environment

- Multiple Academy databases.
- Separate authenticated contexts.
- Controlled concurrent requests.
- Invalid and malicious request payloads.
- Token replay scenarios.

## 18. Continuous Integration

The CI pipeline SHOULD execute:

1. Restore dependencies.
2. Build the solution.
3. Run formatting and static analysis.
4. Run architecture tests.
5. Run domain unit tests.
6. Run application unit tests.
7. Start required integration infrastructure.
8. Run persistence integration tests.
9. Run API integration tests.
10. Run security tests.
11. Publish test reports.
12. Publish coverage reports.

Security-critical tests MUST NOT be silently skipped in release builds.

## 19. Coverage Expectations

Coverage is measured as a diagnostic metric, not a substitute for behavioral tests.

Recommended initial targets:

| Area | Target |
|---|---:|
| Domain rules | 90% |
| Application use cases | 85% |
| Authorization decisions | 95% |
| Security-critical workflows | 95% |
| Infrastructure mappings | Meaningful scenario coverage |
| API endpoints | All supported endpoints exercised |
| Isolation controls | All critical isolation scenarios exercised |

Coverage thresholds MUST NOT encourage meaningless tests or replace explicit security scenarios.

## 20. Release Gates

Academy IAM MUST NOT be considered ready for its initial release until:

- All required projects build successfully.
- Domain and application tests pass.
- Persistence integration tests pass.
- API integration tests pass.
- Academy isolation tests pass.
- Authorization and delegation security tests pass.
- Invitation and registration tests pass.
- Existing-account credential preservation is verified.
- Outbox and inbox reliability tests pass.
- Required migrations execute successfully against a clean Academy database.
- Architecture boundary tests pass.
- No unresolved critical or high-severity security defect remains.
- Operational logging and failure monitoring are available.

## 21. Failure Severity

| Severity | Description | Release impact |
|---|---|---|
| Critical | Cross-Academy data exposure or authentication bypass | Release blocked |
| High | Privilege escalation or unauthorized administrative operation | Release blocked |
| Medium | Important workflow failure with limited security impact | Requires resolution or explicit risk acceptance |
| Low | Non-critical usability or diagnostic defect | May be scheduled |

Risk acceptance MUST be documented and approved by the responsible engineering authority.

## 22. Test Maintenance

- Tests MUST evolve with domain and security changes.
- Permission catalog changes require authorization regression tests.
- Database migrations require migration tests.
- API changes require contract tests.
- New Academy integration events require idempotency tests.
- Security incidents SHOULD produce regression tests.
- Flaky tests MUST be investigated rather than repeatedly ignored.

## 23. Final Position

Academy IAM testing is a security and correctness requirement, not a final development phase.

The test suite MUST prove that Academy accounts remain isolated, permissions remain scoped, delegation cannot be bypassed, invitations cannot be replayed, and integrations recover safely from failure.

The initial release gate requires successful domain, application, persistence, API, security, integration, and architecture testing.

---

**End of Document**
