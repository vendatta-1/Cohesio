# Testing Infrastructure and Quality Standard

**Status:** Accepted baseline

## 1. Purpose

Define the test framework, test layers, infrastructure and minimum quality expectations for Cohesio.

Testing is part of implementation, not a deferred cleanup activity.

## 2. Test framework

Use:
- xUnit v3.
- Microsoft.AspNetCore.Mvc.Testing for API integration tests.
- Testcontainers PostgreSQL for relational integration tests.
- Appropriate test doubles for external boundaries.
- Architecture tests for module and dependency rules.

## 3. Test project organization

Tests should be organized by module and test purpose.

Examples:
- `Cohesio.Catalog.UnitTests`
- `Cohesio.Catalog.IntegrationTests`
- `Cohesio.Catalog.ArchitectureTests`
- `Cohesio.Api.IntegrationTests`

Exact project names may follow the final solution structure, but tests must remain discoverable and independently runnable.

## 4. Unit tests

Unit tests should cover:
- Domain invariants.
- Aggregate lifecycle transitions.
- Value objects.
- Strongly typed IDs.
- Result behavior.
- Application decision logic.
- Authorization policy logic where isolated.
- Validation rules.

Unit tests should not require a live database.

## 5. Persistence integration tests

Use real PostgreSQL through Testcontainers.

Test:
- EF Core mappings.
- Migrations.
- PostgreSQL constraints.
- Partial unique indexes.
- Strongly typed ID conversions.
- Transactions.
- Rollback behavior.
- Concurrency.
- Audit interceptors.
- Outbox atomicity.
- Query projections.

EF Core InMemory is not a substitute for relational integration tests.

SQLite may be used for narrowly scoped tests only when its behavioral differences do not invalidate the test.

## 6. API integration tests

Use the ASP.NET Core test host to verify:
- Routing.
- Authentication.
- Authorization.
- Validation.
- Result-to-HTTP mapping.
- Exception handling.
- Rate limiting.
- API response contracts.
- Correlation and trace propagation.

Tests requiring actual PostgreSQL behavior must use PostgreSQL.

## 7. Security tests

Required coverage:
- Cross-Academy isolation.
- Cross-Tenant isolation.
- Platform/Tenant/Academy identity-context separation.
- Missing and invalid authentication.
- Expired and revoked tokens.
- Incorrect issuer and audience.
- Authorization scope enforcement.
- Delegation restrictions.
- External provider callback validation.
- Duplicate external identity rejection.
- Account linking and unlinking.
- MFA and recovery.
- Rate-limit rejection.
- Sensitive operation audit events.

## 8. Domain event and transaction tests

Test:
- Domain events are collected by aggregates.
- Events are dispatched in deterministic order.
- Handler failures roll back the transaction.
- Integration events are persisted atomically with aggregate changes.
- No external side effect occurs inside the local transaction.
- Recursive event dispatch has safeguards.
- Duplicate delivery is safe.
- Outbox and Inbox processing is idempotent.

## 9. Background worker tests

Test:
- Worker startup and shutdown.
- Cancellation.
- Safe concurrent message claiming.
- Retry scheduling.
- Maximum-attempt behavior.
- Dead-letter handling.
- Reconciliation.
- Recovery after process interruption.
- Poison-message handling.

Do not rely only on tests that invoke private worker methods. Include integration tests of the actual processing boundary.

## 10. Architecture tests

Enforce:
- Domain does not reference Infrastructure, Presentation or external frameworks.
- BuildingBlocks do not reference business modules.
- Modules do not access other modules' internal persistence.
- Presentation depends on Application contracts.
- API Host composes modules without owning module business rules.
- No forbidden project references.
- No accidental cyclic dependencies.

## 11. External service tests

Use test doubles or a local mock server for external HTTP services.

Never make ordinary unit tests depend on live Google or GitHub availability.

Provider integration tests should verify our callback handling and configuration without requiring real user credentials.

## 12. Test data

Test data must be:
- Deterministic.
- Isolated per test or test collection.
- Safe to run in parallel where possible.
- Free of production personal data and credentials.

Use explicit test builders and factories. Avoid giant shared fixtures with hidden state.

## 13. Coverage

Coverage is a diagnostic, not the sole quality measure.

Prioritize:
- Security-sensitive paths.
- Domain invariants.
- Financial and subscription transitions.
- Tenant and Academy isolation.
- Concurrency.
- Outbox and Inbox processing.
- Lifecycle transitions.

Do not write meaningless tests solely to increase a percentage.

## 14. Test execution

The repository must document commands for:
- Unit tests.
- Integration tests.
- Architecture tests.
- Full test suite.
- Coverage collection.

CI must run the required test categories.

## 15. Quality requirements

A change is not complete when it only compiles.

It must include tests appropriate to its behavior and risk.

Bug fixes should normally include a regression test.

## 16. Related standards

- Domain Events and Dispatch Standard
- Unit of Work and Transaction Management Standard
- Outbox and Inbox Implementation Standard
- API Authentication and Security Standard
- CI/CD Build and Quality Gates Standard
