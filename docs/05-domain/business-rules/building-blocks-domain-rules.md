# BuildingBlocks Domain Business Logic and Rules

## 1. Purpose

This document defines the behavioral rules of the Cohesio BuildingBlocks Domain foundation.

It explains not only what each building block does, but also why its behavior exists and which invariants it must protect.

BuildingBlocks provides shared domain capabilities. It must not contain business policies belonging to individual Cohesio modules.

## 2. Strongly Typed Identifier Rules

### 2.1 Identity Separation

Every entity identifier must represent one specific identity type.

A StudentId must not be interchangeable with a CourseId, even when both contain Guid values.

### 2.2 Empty Identifiers

Guid.Empty represents an empty or transient identifier.

The common identifier contract exposes IsEmpty to provide a consistent check.

An entity with an empty identifier is considered transient.

### 2.3 Identifier Generation

BuildingBlocks does not prescribe one universal identifier-generation mechanism.

The owning domain or application creation workflow may generate identifiers according to the relevant requirements.

### 2.4 Invariants

- An identifier must not silently change its identity type.
- Entity equality must use the strongly typed identifier.
- Empty identifiers must not make two separate new entities equal.

## 3. Entity Equality Rules

### 3.1 Reference Equality

An entity must always be equal to itself.

### 3.2 Null Handling

An entity must not equal null.

### 3.3 Concrete Type Equality

Entities of different concrete types must not be equal, even if their identifiers contain the same Guid.

### 3.4 Persisted Entity Equality

Two entities of the same concrete type are equal when both have non-empty identifiers and those identifiers are equal.

### 3.5 Transient Entity Equality

Two distinct entities with empty identifiers are not equal.

This prevents newly created entities from becoming equal merely because neither has received a persistent identity.

### 3.6 Hash Code Stability

The entity hash code must not depend on mutable entity state or an identifier that may change during creation.

The concrete entity type provides a stable hash code for the entity's lifetime.

## 4. ActorReference Rules

### 4.1 Actor Identity

Every ActorReference must contain a non-empty ActorId.

### 4.2 Valid Actor Types

ActorType must contain a defined value.

Supported values:

- Human
- System
- Service

### 4.3 Valid Identity Contexts

IdentityContext must contain a defined value.

Supported values:

- Platform
- Tenant
- Academy

### 4.4 Platform Context

A Platform actor must not have a ContextId.

The platform is the global context rather than an individual tenant or academy context.

### 4.5 Tenant Context

A Tenant actor must have a non-empty ContextId identifying its tenant context.

### 4.6 Academy Context

An Academy actor must have a non-empty ContextId identifying its academy context.

### 4.7 Validation Failures

Invalid ActorReference construction must fail immediately.

The constructor must reject:

- Empty ActorId.
- Undefined ActorType.
- Undefined IdentityContext.
- ContextId supplied for Platform.
- Missing ContextId for Tenant or Academy.
- Guid.Empty ContextId for Tenant or Academy.

### 4.8 Security Boundary

A valid ActorReference does not prove that the actor is authenticated or authorized.

Authentication, permission evaluation, and access control remain responsibilities of the relevant security components.

## 5. Audit Lifecycle Rules

### 5.1 Creation

Creation metadata describes the initial creation of an entity.

Required information:

- CreatedAtUtc
- CreatedBy

Rules:

1. CreatedBy must not be null.
2. CreatedAtUtc must be normalized to UTC.
3. Creation metadata must only be assigned once.
4. Reassigning either creation value must be rejected.

### 5.2 Modification

Modification metadata describes the latest modification.

Required information:

- ModifiedAtUtc
- ModifiedBy

Rules:

1. ModifiedBy must not be null.
2. ModifiedAtUtc must be normalized to UTC.
3. Creation metadata must exist before modification metadata can be assigned.
4. Each valid modification may replace the previous modification metadata.
5. ModifiedBy identifies the actor responsible for the latest recorded modification.

### 5.3 Deletion

Deletion metadata records the deletion operation.

Required information:

- DeletedAtUtc
- DeletedBy

Rules:

1. DeletedBy must not be null.
2. DeletedAtUtc must be normalized to UTC.
3. Deletion metadata must not be assigned more than once through the standard assignment operation.
4. Deletion metadata does not automatically remove the entity from persistence.
5. The owning module determines whether deletion is allowed and what deletion means.

### 5.4 Timestamp Handling

Audit timestamps use DateTimeOffset.

The property names explicitly identify UTC semantics.

Input timestamps must be normalized using ToUniversalTime() before assignment.

The Domain layer must not call DateTimeOffset.UtcNow directly inside generic entity operations.

The caller supplies the timestamp, allowing time to be controlled and tested.

### 5.5 Audit Actor Resolution

Application or infrastructure components resolve the current actor and provide an ActorReference.

The Domain layer receives the reference without depending on HTTP context, authentication claims, or database queries.

### 5.6 Audit Persistence

Persistence infrastructure may automatically populate audit metadata during SaveChanges.

It must preserve original creation metadata during updates.

It must not silently overwrite explicit domain lifecycle decisions.

## 6. Deletion Policy Rules

### 6.1 No Universal IsDeleted Property

BaseEntity does not define a universal IsDeleted property.

Not every entity necessarily supports soft deletion.

### 6.2 Deletion Metadata Is Not Deletion Behavior

DeletedAtUtc and DeletedBy record an operation.

They do not define:

- Whether the entity remains stored.
- Whether the entity is visible to queries.
- Whether restoration is possible.
- Whether dependent records must also be deleted.
- Whether legal or business retention applies.

### 6.3 Module Ownership

Each module must define its deletion policy according to its business lifecycle.

For example, a module may use soft deletion for recoverable records and prohibit deletion for records that must be retained.

### 6.4 Restoration

Restoration is not currently a universal BaseEntity operation.

If a module supports restoration, it must define its own rules and required audit behavior.

## 7. Aggregate Root Rules

### 7.1 Aggregate Boundary

An aggregate is a consistency boundary containing an aggregate root and its associated entities and value objects.

### 7.2 External Modification

Application use cases must modify an aggregate through its root.

External code must not bypass aggregate invariants by independently modifying child entities.

### 7.3 Invariant Protection

The aggregate root is responsible for enforcing rules that must remain valid across its aggregate.

Examples:

- A course cannot publish without satisfying its publication requirements.
- A subscription cannot transition to an invalid lifecycle state.
- A student cannot be enrolled twice in the same offering when duplicate enrollment is prohibited.

These examples belong to their respective business modules, not BuildingBlocks.

### 7.4 Child Entity Lifecycle

Child entities belong to their aggregate.

Their creation, modification, and removal must be coordinated through aggregate behavior.

A child entity does not automatically become an independent aggregate because it has an identifier.

## 8. Domain Event Rules

### 8.1 Event Meaning

A domain event represents something that has already happened in the domain.

Examples:

- CoursePublished.
- StudentEnrolled.
- SubscriptionActivated.

Events must describe facts rather than future requests.

### 8.2 Event Timestamp

Every domain event exposes OccurredOnUtc.

The event creation process must provide a meaningful occurrence timestamp.

Time must be controllable for deterministic testing.

### 8.3 Event Immutability

Event data should be immutable after construction.

An event must describe the original occurrence and must not change when the aggregate changes later.

### 8.4 Event Ownership

Aggregate roots collect their domain events.

The collection must not be publicly mutable.

Only domain behavior should raise events through the protected aggregate operation.

### 8.5 Event Retrieval

The event collection can be retrieved for processing.

Retrieving events must not implicitly clear them.

### 8.6 Event Clearing

Events are cleared through an explicit aggregate operation.

The application or infrastructure coordinator is responsible for clearing events at the correct point in the processing lifecycle.

Events must not be lost merely because persistence failed.

### 8.7 Internal Domain Event Processing

Domain event handlers coordinate internal domain reactions.

They must not perform external HTTP requests, send emails, publish directly to external brokers, or perform other uncontrolled side effects.

### 8.8 Domain Events and Integration Events

Domain events and integration events are separate contracts.

A domain event may be translated into an integration event when an external module or system must be informed.

The translation must be explicit.

Integration events should be persisted in the Outbox as part of the same transaction as the related state change.

### 8.9 Transactional Processing

The intended processing lifecycle is:

1. Execute the application use case.
2. Load and modify the aggregate.
3. Collect domain events.
4. Execute required internal domain reactions.
5. Translate selected domain events into integration events.
6. Persist aggregate changes and Outbox messages atomically.
7. Commit the transaction.
8. Dispatch committed Outbox messages asynchronously.
9. Use Inbox and idempotency mechanisms to protect consumers from duplicate delivery.

If the database transaction fails, aggregate changes and Outbox records must roll back together.

External delivery is not part of the database transaction.

## 9. Value Object Rules

### 9.1 Equality

Value objects are compared by their meaningful values rather than by identity.

### 9.2 Immutability

Value objects should be immutable after construction.

### 9.3 Validation

A value object must protect its own invariants.

Invalid values should not be allowed to create an invalid value object.

### 9.4 Identity Exclusion

Value objects do not inherit from Entity<TId> or BaseEntity<TId>.

They must not receive artificial identifiers merely to reuse entity infrastructure.

## 10. Dependency Rules

### 10.1 Domain Independence

The Domain project must remain independent of infrastructure and presentation technologies.

### 10.2 No Database Access

Domain entities must not query databases or repositories directly.

### 10.3 No Authentication Access

Domain entities must not read HTTP users, JWT claims, cookies, or authentication contexts.

### 10.4 No Framework-Driven Domain Behavior

Domain behavior must not require EF Core, ASP.NET Core, or a messaging framework.

### 10.5 Shared Abstractions

BuildingBlocks contains reusable technical domain abstractions.

It must not contain module-specific business policies or entities.

## 11. Error and Exception Rules

### 11.1 Invalid Construction

Invalid domain object construction must fail immediately.

### 11.2 Invalid State Transitions

An operation that would violate a domain invariant must be rejected.

### 11.3 Expected Business Failures

Expected business failures should be represented through the Application Result contract when executing application use cases.

### 11.4 Unexpected Technical Failures

Unexpected infrastructure failures must not be disguised as ordinary business validation errors.

The application and presentation layers are responsible for appropriate exception handling and HTTP mapping.

## 12. Testing Rules

The BuildingBlocks Domain tests should cover:

### Identifier Tests

- Empty identifier detection.
- Strongly typed identifier separation.

### Entity Tests

- Reference equality.
- Null comparison.
- Different concrete types.
- Equal persisted identifiers.
- Different persisted identifiers.
- Distinct transient entities.
- Stable hash code behavior.

### ActorReference Tests

- Empty actor rejection.
- Invalid actor type rejection.
- Invalid identity context rejection.
- Platform context validation.
- Tenant context validation.
- Academy context validation.

### Audit Tests

- Initial creation assignment.
- Repeated creation assignment rejection.
- Modification before creation rejection.
- Modification metadata replacement.
- UTC normalization.
- Deletion assignment.
- Repeated deletion assignment rejection.
- Null actor rejection.

### Aggregate Tests

- Event raising.
- Event retrieval.
- Event collection encapsulation.
- Event clearing.
- Multiple event collection.

### Value Object Tests

- Equality by value.
- Immutability.
- Invalid value rejection.

## 13. BuildingBlocks Design Decisions

The following decisions are intentional:

1. Strongly typed identifiers prevent accidental identifier mixing.
2. Entity equality is based on concrete type and persistent identity.
3. BaseEntity provides common audit metadata without owning module-specific lifecycle policies.
4. ActorReference preserves actor type and identity context.
5. AggregateRoot owns domain event collection.
6. Domain events remain independent of application messaging frameworks.
7. Integration events are explicit cross-boundary contracts.
8. Value objects do not inherit entity behavior.
9. Domain code remains independent of persistence and presentation technologies.
10. BuildingBlocks must remain generic and must not become a central business-domain module.

## 14. Completion Criteria

The BuildingBlocks business rules are considered implemented when:

- Identifier and entity invariants are tested.
- ActorReference rejects invalid contexts.
- Audit lifecycle rules are enforced.
- Deletion metadata is separate from deletion strategy.
- Aggregate roots protect their consistency boundaries.
- Domain event collection is encapsulated.
- Event processing does not lose events on transaction failure.
- Value objects follow value-based equality.
- Domain dependencies remain independent.
- Module-specific business policies remain outside BuildingBlocks.
