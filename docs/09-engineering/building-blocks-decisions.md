# BuildingBlocks Engineering Decisions

## 1. Engineering Principles

The BuildingBlocks layer must remain small, understandable, and
focused on reusable technical functionality.

Engineering decisions follow these principles:

1. Solve actual requirements rather than hypothetical future needs.
2. Prefer simple implementations over speculative extensibility.
3. Avoid unnecessary abstractions.
4. Keep module-specific behavior inside its owning module.
5. Reuse existing contracts instead of introducing duplicate contracts.
6. Keep infrastructure responsibilities separate from business rules.
7. Do not add a component merely because another project uses it.

## 2. Persistence Decisions

### Module-owned DbContexts

Each module owns its persistence context and database configuration.

BuildingBlocks must not introduce a global DbContext.

Shared EF Core implementations should accept a module-specific
DbContext when appropriate.

### Unit of Work

The existing IUnitOfWork exposes SaveChangesAsync.

We will not add DbContext access or additional methods without
a concrete requirement.

### Repositories

No generic repository is planned.

A repository abstraction will only be introduced when an actual
persistence requirement demonstrates that it provides value.

## 3. Time and Auditing

Time-dependent infrastructure uses IClock.

Auditing uses the current actor and clock abstractions.

Application logic should avoid directly depending on the system clock
when the current time affects behavior or test results.

## 4. Caching

Redis is dedicated to distributed caching.

It must not be treated as:
- Durable message storage.
- An idempotency database.
- A replacement for module persistence.
- A transaction coordinator.

## 5. Idempotency

Idempotency records are persisted in the database belonging to the
module executing the operation.

The frontend does not manage internal idempotency records.

The backend is responsible for:
- Creating and validating request hashes.
- Acquiring records.
- Detecting duplicates.
- Storing operation results.
- Managing failed records.

Failed records are retained.

A generic store is implemented before any purchase-specific
or subscription-specific workflow is introduced.

### Verification requirements

The implementation must be verified for:
- Simultaneous acquisition attempts.
- Unique constraint handling.
- Request-hash conflicts.
- Completed response retrieval.
- Failed operation handling.
- Expired record behavior.
- Transaction interaction with business changes.

## 6. Messaging Decisions

Inbox and Outbox are postponed.

We will not implement messaging infrastructure until actual
cross-module communication requirements are identified.

Existing integration-event abstractions remain available:

- IIntegrationEventTranslator<TDomainEvent>
- IIntegrationEventHandler<TIntegrationEvent>

Their presence does not require us to build a complete messaging
system immediately.

When messaging becomes necessary, we will first determine:
- Which modules communicate.
- Which events must be published.
- Which transport is required.
- How delivery failures are handled.
- Whether duplicate delivery is possible.
- Where message persistence belongs.

Only then will we decide whether Inbox, Outbox, or both are needed.

## 7. Background Processing

No generic background-job framework is planned.

A hosted service or scheduled process will be introduced only
when a concrete workflow requires it.

## 8. Testing Decisions

Testing should verify actual implementation behavior.

We will distinguish between:
- Unit tests for isolated logic.
- Integration tests for infrastructure dependencies.
- Concurrency tests for database-level guarantees.
- Failure tests for error handling and recovery.

Testing must not assume that an implementation is correct merely
because it compiles.

## 9. Change Policy

Any new shared abstraction must answer these questions:

1. Which actual use case requires it?
2. Which module currently needs it?
3. Is the functionality genuinely reusable?
4. Can the requirement be satisfied with existing contracts?
5. Does the abstraction introduce unnecessary complexity?

If these questions do not justify the abstraction, it should not
be added to BuildingBlocks.
