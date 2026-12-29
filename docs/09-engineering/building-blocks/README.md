# Cohesio BuildingBlocks

**Document ID:** COH-ENG-BUILDINGBLOCKS-README
**Version:** 1.3
**Status:** Under Review
**System:** Cohesio
**Changelog:** [changelog.md](changelog.md)

---

## 1. Purpose

BuildingBlocks provides the shared technical and domain foundations used by Cohesio modules.

Its purpose is to prevent unnecessary duplication of common functionality while maintaining clear architectural boundaries between modules.

BuildingBlocks contains reusable abstractions and implementations that are genuinely shared across multiple modules.

It must not become a place for storing arbitrary code simply because multiple projects need access to it.

---

## 2. Architectural Position

Cohesio follows:

- Modular Monolith architecture.
- Clean Architecture.
- Domain-Driven Design.
- Vertical Slice Architecture.
- CQRS.
- Explicit module boundaries.
- Transactional Outbox and Inbox patterns.

BuildingBlocks supports these architectural decisions without owning any business capability.

Business rules belong to their respective modules.

BuildingBlocks provides reusable mechanisms that modules can use to implement those rules.

---

## 3. Project Structure

BuildingBlocks consists of four independent projects.

\`\`\`text
src/
└── BuildingBlocks/
    ├── Cohesio.BuildingBlocks.Domain/
    ├── Cohesio.BuildingBlocks.Application/
    ├── Cohesio.BuildingBlocks.Infrastructure/
    └── Cohesio.BuildingBlocks.Presentation/
\`\`\`

### 3.1 Domain

Contains framework-independent domain primitives.

Responsibilities:

- Entity identity and equality.
- Strongly typed identifiers.
- Base entity abstractions.
- Aggregate root abstractions.
- Value object foundations.
- Domain event foundations.
- Domain-specific base exceptions.
- Reusable domain specifications and policies where justified.

The Domain project must not depend on:

- Entity Framework Core.
- ASP.NET Core.
- ASP.NET Identity.
- Database providers.
- Message brokers.
- Infrastructure implementations.
- Application-layer abstractions.

### 3.2 Application

Contains reusable application abstractions and execution mechanisms.

Responsibilities:

- Result and error contracts.
- Paged result contracts.
- Command and query abstractions.
- Messaging abstractions.
- Persistence abstractions.
- Current actor abstractions.
- Current user and authorization abstractions.
- Time abstractions.
- Validation behaviors.
- Authorization behaviors.
- Logging and performance behaviors.
- Idempotency abstractions.
- Transaction coordination abstractions.

Application must not depend on concrete Infrastructure implementations.

### 3.3 Infrastructure

Contains reusable technical implementations.

Responsibilities:

- Persistence support.
- Auditing infrastructure.
- EF Core interceptors.
- Transaction implementation support.
- Domain event dispatch coordination.
- Outbox persistence and dispatch.
- Inbox processing.
- Message serialization.
- Background processing.
- System time implementation.
- Infrastructure exception handling.

Infrastructure implements abstractions defined by Application and supports domain requirements without moving infrastructure concerns into Domain.

### 3.4 Presentation

Contains reusable HTTP presentation mechanisms.

Responsibilities:

- Standard API response contracts.
- API error contracts.
- Result-to-HTTP mapping.
- Global exception handling.
- Problem Details integration.
- OpenAPI conventions.
- Presentation extensions.

Presentation must not contain business rules or access module-owned databases directly.

---

## 4. Dependency Direction

The intended dependency direction is:

\`\`\`text
                 Presentation
                      |
                      v
                  Application
                      |
                      v
                    Domain

                Infrastructure
                  |         |
                  v         v
              Application  Domain
\`\`\`

Infrastructure implements Application abstractions and interacts with Domain models.

Domain remains independent of all other layers.

Presentation depends on Application contracts and maps application outcomes into HTTP responses.

No project should introduce a circular dependency.

---

## 5. Shared BuildingBlocks Responsibilities

### 5.1 Domain Foundation

The shared Domain foundation provides:

- Entity<TId>.
- BaseEntity<TId>.
- AggregateRoot<TId>.
- IStronglyTypedId.
- ActorReference.
- Domain event abstractions.
- Shared domain exceptions.

These abstractions must remain small and stable.

### 5.2 Application Foundation

The shared Application foundation provides:

- Result.
- Result<T>.
- Error.
- ErrorType.
- ValidationError.
- PagedResult<T>.
- Application messaging abstractions.
- Pipeline behavior abstractions.
- Cross-cutting application contracts.

Every Application use case must return Result or Result<T>, including commands and queries.

### 5.3 Infrastructure Foundation

The shared Infrastructure foundation provides reusable mechanisms for:

- Audit metadata population.
- Persistence coordination.
- Domain event dispatch.
- Transactional Outbox.
- Inbox processing.
- Background message dispatch.

Module-specific persistence configurations remain owned by their modules.

### 5.4 Presentation Foundation

The shared Presentation foundation provides:

- Consistent API response mapping.
- Consistent error responses.
- Centralized exception handling.
- Shared HTTP conventions.

It must not expose internal implementation details or serialize internal Result objects directly as public API contracts.

---

## 6. Module Ownership

BuildingBlocks does not own:

- Users.
- Tenants.
- Academies.
- Students.
- Instructors.
- Courses.
- Enrollments.
- Subscriptions.
- Payments.
- Permissions as business records.
- Academic records.

These concepts belong to Cohesio business modules.

BuildingBlocks may define generic abstractions that these modules use, but it must not implement their business behavior.

---

## 7. Module Independence

Modules must not use BuildingBlocks as a mechanism for bypassing module boundaries.

BuildingBlocks must not become a shared database model or a universal repository layer.

Each module owns:

- Its domain model.
- Its application use cases.
- Its persistence configuration.
- Its database migrations.
- Its business rules.
- Its integration contracts.

Cross-module communication must use explicit contracts and integration events.

---

## 8. Implementation Principles

The following principles apply to all BuildingBlocks projects:

1. Implement only abstractions with a clear and justified shared purpose.
2. Avoid speculative abstractions.
3. Prefer explicit contracts over implicit behavior.
4. Keep Domain independent of frameworks.
5. Keep Application independent of Infrastructure implementations.
6. Keep module-specific business behavior inside its owning module.
7. Avoid generic repositories unless a concrete requirement justifies them.
8. Avoid unnecessary external dependencies.
9. Make behavior deterministic and testable.
10. Document architectural decisions that affect multiple modules.

---

## 9. Testing

BuildingBlocks requires tests appropriate to each project.

- Domain: identity, equality, invariants, and domain event behavior.
- Application: result behavior, validation, and pipeline behavior.
- Infrastructure: persistence, auditing, Outbox, Inbox, and transaction behavior.
- Presentation: HTTP mapping, response contracts, and exception handling.
- Architecture: dependency restrictions and project boundaries.

Tests must verify actual Cohesio behavior rather than relying solely on generated template tests.

---

## 10. Completion Criteria

BuildingBlocks is ready for module implementation when:

- All four projects have clear responsibilities.
- Project dependencies follow the intended architecture.
- Shared domain primitives are implemented and tested.
- Application result and error contracts are implemented and tested.
- Infrastructure abstractions and implementations have defined ownership.
- Presentation has standardized response and exception handling.
- Module boundaries remain enforceable.
- Documentation reflects the actual implementation.

---

## 11. Related Documentation

- \`docs/05-domain/building-blocks-domain-model.md\`
- \`docs/05-domain/entity/building-blocks-entity-and-domain-reference.md\`
- \`docs/05-domain/relationships/building-blocks-domain-relationships.md\`
- \`docs/05-domain/business-rules/building-blocks-domain-rules.md\`
- \`docs/09-engineering/building-blocks/domain-implementation-standard.md\`
