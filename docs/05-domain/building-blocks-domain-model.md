# BuildingBlocks — Domain Model

**Document ID:** COH-DOM-BUILDINGBLOCKS
**Version:** 1.0
**Status:** Initial Implementation Standard
**Scope:** Shared Domain Foundation

---

## 1. Purpose

This document defines the shared domain model foundations used across Cohesio modules.

BuildingBlocks.Domain provides reusable domain abstractions without owning business concepts or business rules.

Its primary responsibilities are:

- Entity identity and equality.
- Strongly typed identifiers.
- Entity lifecycle foundations.
- Aggregate root behavior.
- Audit actor references.
- Domain event foundations.
- Reusable domain-level abstractions.

The shared domain model must remain independent of application frameworks, persistence technologies, and infrastructure implementations.

---

## 2. Architectural Principles

The BuildingBlocks.Domain project follows these principles:

1. Domain models express domain concepts and invariants.
2. Domain primitives must not depend on infrastructure.
3. Entities have identity independent of their attributes.
4. Strongly typed identifiers prevent accidental identifier mixing.
5. Aggregate roots control their consistency boundaries.
6. Domain events represent facts that occurred within the domain.
7. Audit metadata identifies the actor responsible for an operation.
8. Shared abstractions must not contain module-specific business behavior.
9. Infrastructure concerns must be implemented outside the Domain project.
10. Domain behavior must remain deterministic and testable.

---

## 3. Strongly Typed Identifiers

### 3.1 Purpose

Strongly typed identifiers provide compile-time distinction between identifiers belonging to different domain concepts.

Using Guid directly everywhere allows accidental mixing of identifiers.

For example:

\`\`\`csharp
void EnrollStudent(Guid studentId, Guid courseId);
\`\`\`

The compiler cannot distinguish between the two identifiers.

Strongly typed identifiers solve this problem.

### 3.2 Shared Contract

The shared identifier contract is:

\`\`\`csharp
public interface IStronglyTypedId
{
    Guid Value { get; }

    bool IsEmpty => Value == Guid.Empty;
}
\`\`\`

### 3.3 Identifier Requirements

Concrete identifiers must:

- Be immutable.
- Be value types.
- Be backed by Guid.
- Implement IStronglyTypedId.
- Reject or prevent invalid empty identifiers when constructed through normal domain creation paths.
- Support value equality.
- Avoid depending on persistence infrastructure.

Example:

\`\`\`csharp
public readonly record struct TenantId(Guid Value)
    : IStronglyTypedId;
\`\`\`

Each module defines its own identifiers.

BuildingBlocks does not define every business identifier.

Examples include:

- TenantId.
- AcademyId.
- PersonId.
- CourseId.
- EnrollmentId.

---

## 4. Entity Model

### 4.1 Entity<TId>

Entity<TId> is the foundational abstraction for domain entities.

Responsibilities:

- Hold strongly typed identity.
- Provide identity-based equality.
- Prevent different entity types from comparing equal.
- Handle transient entities without persisted identifiers.

Entity<TId> does not contain audit metadata or domain event collections.

### 4.2 Entity Identity Rules

Two entities are equal when:

1. They are the same object reference; or
2. They have the same concrete runtime type.
3. Neither entity has a transient identifier.
4. Their identifiers are equal.

Two distinct transient entities are not equal merely because both have an empty identifier.

The hash code must remain stable throughout the entity lifecycle.

### 4.3 BaseEntity<TId>

BaseEntity<TId> extends Entity<TId>.

It adds audit metadata:

- CreatedAtUtc.
- CreatedBy.
- ModifiedAtUtc.
- ModifiedBy.

CreatedBy and ModifiedBy use ActorReference.

Audit metadata records who performed an operation and the identity context in which the actor operated.

Audit metadata does not establish authentication or authorization.

### 4.4 AggregateRoot<TId>

AggregateRoot<TId> extends BaseEntity<TId>.

It adds domain event ownership and collection behavior.

Responsibilities:

- Collect domain events.
- Expose collected events for coordination.
- Allow controlled removal or clearing after successful processing.
- Preserve aggregate consistency boundaries.

Only aggregate roots own aggregate-level domain event collections.

Child entities do not independently publish integration events.

---

## 5. Actor Reference

### 5.1 Purpose

ActorReference identifies the actor responsible for an operation.

Cohesio supports three actor types:

- Human.
- System.
- Service.

Cohesio also has three identity contexts:

- Platform.
- Tenant.
- Academy.

ActorReference records both the actor type and the identity context.

### 5.2 ActorReference Structure

\`\`\`csharp
public sealed record ActorReference
{
    public Guid ActorId { get; }
    public ActorType ActorType { get; }
    public IdentityContext IdentityContext { get; }
    public Guid? ContextId { get; }
}
\`\`\`

### 5.3 ActorType

ActorType defines the kind of actor:

| Value | Meaning |
|---|---|
| Human | A person performing an operation. |
| System | An internal system process. |
| Service | An external or internal service identity. |

### 5.4 IdentityContext

IdentityContext identifies the security boundary in which the actor operates.

| Value | Meaning |
|---|---|
| Platform | Platform-level operation. |
| Tenant | Tenant-scoped operation. |
| Academy | Academy-scoped operation. |

### 5.5 ContextId Rules

ContextId identifies the specific context associated with the actor.

The following rules apply:

| IdentityContext | ContextId |
|---|---|
| Platform | Must be null. |
| Tenant | Must contain a valid Tenant identifier. |
| Academy | Must contain a valid Academy identifier. |

A valid context identifier must not be null or Guid.Empty when required.

A Platform actor cannot carry a Tenant or Academy context identifier.

A Tenant or Academy actor cannot operate without its corresponding context identifier.

### 5.6 Security Boundary

ActorReference is audit metadata.

It is not:

- An authentication token.
- An authorization decision.
- A permission collection.
- A replacement for claims.
- A replacement for the current actor abstraction in Application.

Authentication and authorization are handled by the relevant security and application components.

---

## 6. Audit Metadata

### 6.1 Purpose

Audit metadata records the creation and modification history of entities.

BaseEntity<TId> defines:

| Property | Meaning |
|---|---|
| CreatedAtUtc | Creation timestamp in UTC. |
| CreatedBy | Actor responsible for creation. |
| ModifiedAtUtc | Last modification timestamp in UTC. |
| ModifiedBy | Actor responsible for the last modification. |

### 6.2 Timestamp Standard

All audit timestamps use DateTimeOffset.

Values must represent UTC timestamps.

Infrastructure is responsible for obtaining the current time through an appropriate clock abstraction.

Domain entities must not directly depend on system clocks.

### 6.3 Creation Rules

On creation:

- CreatedAtUtc is assigned.
- CreatedBy is assigned.
- ModifiedAtUtc is initially null.
- ModifiedBy is initially null.

### 6.4 Modification Rules

On modification:

- CreatedAtUtc must remain unchanged.
- CreatedBy must remain unchanged.
- ModifiedAtUtc is updated.
- ModifiedBy is updated.

### 6.5 Audit Population

Infrastructure is responsible for centralized audit population through EF Core persistence mechanisms or an equivalent implementation.

Audit behavior must not require every module handler to manually populate audit properties.

Controlled legacy import and migration scenarios may require missing audit metadata.

Such exceptions must be explicit and must not weaken normal application operation requirements.

### 6.6 Excluded Concerns

BaseEntity<TId> must not automatically include:

- IsDeleted.
- TenantId.
- AcademyId.
- RowVersion.
- Database-specific concurrency tokens.

These concerns are not universal across all Cohesio entities.

---

## 7. Domain Events

### 7.1 Purpose

Domain events represent facts that have occurred within a domain model.

They communicate significant domain occurrences to other parts of the application.

Examples:

- TenantActivatedDomainEvent.
- AcademyProvisionedDomainEvent.
- CoursePublishedDomainEvent.

These examples are illustrative. Their actual definitions belong to the modules that own the corresponding business concepts.

### 7.2 Domain Event Requirements

A domain event must:

- Be immutable.
- Represent a fact that occurred.
- Have a unique event identifier.
- Record its occurrence timestamp.
- Contain the information required by its internal consumers.
- Avoid infrastructure dependencies.

### 7.3 Event Timestamp

Domain events must not directly call DateTimeOffset.UtcNow in their base constructor.

The occurrence time must be supplied through an explicit, controlled mechanism.

This preserves deterministic behavior and testability.

### 7.4 Aggregate Ownership

AggregateRoot<TId> collects domain events generated by its behavior.

Domain events must be removed from the aggregate only after their required processing has succeeded.

### 7.5 Domain Events and Integration Events

Domain events and integration events are different concepts.

Domain events:

- Represent internal domain facts.
- Are owned by the module that defines them.
- Are used for internal domain coordination.

Integration events:

- Represent facts communicated across module boundaries.
- Are explicit external contracts.
- Must be versioned and maintained carefully.
- Are persisted through the Outbox mechanism when transactional delivery is required.

Not every domain event becomes an integration event.

A module explicitly decides which domain occurrences should produce integration events.

---

## 8. Aggregate Boundaries

An aggregate is a consistency boundary.

Its aggregate root is responsible for protecting the invariants of the aggregate.

Rules:

1. External operations modify an aggregate through its root.
2. Aggregate invariants are enforced by domain behavior.
3. Child entities do not independently bypass aggregate consistency rules.
4. Aggregate roots own their domain event collections.
5. Cross-aggregate operations require explicit coordination.
6. Cross-module operations must respect module boundaries.

BuildingBlocks provides the generic AggregateRoot<TId> abstraction.

Individual modules define their own aggregates and invariants.

---

## 9. Value Objects

Value objects represent domain concepts defined by their attributes rather than identity.

Characteristics:

- Immutable.
- Value-based equality.
- No independent entity identity.
- Encapsulated validation.
- No persistence-specific dependencies.

Examples may include:

- EmailAddress.
- Money.
- PhoneNumber.
- Address.

Concrete value objects belong to their owning modules unless a concept is genuinely universal across multiple modules.

BuildingBlocks may provide a reusable base abstraction only when it provides real value.

---

## 10. Domain Exceptions

Domain exceptions represent violations of domain-level rules or invalid domain operations that cannot reasonably be represented as ordinary return values.

Examples:

- Invalid entity state.
- Invalid domain transition.
- Domain invariant violation.

Domain exceptions must:

- Remain independent of infrastructure.
- Contain meaningful diagnostic information.
- Avoid exposing database or HTTP implementation details.
- Be used only when an exceptional domain condition requires them.

Expected business failures in Application use cases should normally be represented by Result or Result<T>.

---

## 11. Domain Specifications and Policies

Specifications and policies encapsulate reusable domain conditions or decisions.

They may be introduced when:

- A domain rule is reused.
- A condition is complex enough to deserve a named abstraction.
- A business policy needs explicit testing.
- A rule needs to be composed with other domain conditions.

They must not become generic containers for unrelated logic.

Module-specific specifications and policies remain owned by their modules.

---

## 12. Dependency Restrictions

BuildingBlocks.Domain must not reference:

- Microsoft.EntityFrameworkCore.
- Microsoft.AspNetCore.
- Microsoft.AspNetCore.Identity.
- HttpContext.
- ClaimsPrincipal.
- DbContext.
- EntityEntry.
- SaveChangesInterceptor.
- Message broker clients.
- Application services.
- Infrastructure implementations.

The Domain project must remain framework-independent.

---

## 13. Testing Requirements

The Domain project must include tests for:

### Identifiers

- Valid identifier creation.
- Value equality.
- Empty identifier handling.
- Identifier type distinction.

### Entities

- Same-reference equality.
- Same-type and same-ID equality.
- Different-type inequality.
- Different-ID inequality.
- Transient entity inequality.
- Stable hash code behavior.

### ActorReference

- Valid Platform actor.
- Valid Tenant actor.
- Valid Academy actor.
- Empty ActorId rejection.
- Invalid ActorType rejection.
- Invalid IdentityContext rejection.
- Platform context ID rejection.
- Missing Tenant context ID rejection.
- Missing Academy context ID rejection.
- Empty context ID rejection.

### Audit Metadata

- Creation metadata behavior.
- Modification metadata behavior.
- Preservation of creation metadata.

### Aggregate Roots and Domain Events

- Event collection.
- Event retrieval.
- Event removal.
- Multiple event handling.
- Event immutability.

### Architecture

- Domain has no Infrastructure dependency.
- Domain has no Presentation dependency.
- Domain has no Application dependency.

---

## 14. Completion Criteria

The BuildingBlocks.Domain foundation is complete when:

- Strongly typed identifier contracts are implemented.
- Entity<TId> identity and equality behavior is tested.
- BaseEntity<TId> audit metadata is implemented.
- ActorReference validation is implemented.
- AggregateRoot<TId> owns domain events.
- Domain event abstractions are implemented.
- Domain dependency restrictions are verified.
- Tests cover the defined invariants.
- Module-specific business concepts remain outside BuildingBlocks.

---

## 15. Related Documents

- building-blocks-domain-model.md
- entity/building-blocks-entity-and-domain-reference.md
- relationships/building-blocks-domain-relationships.md
- business-rules/building-blocks-domain-rules.md
- ../09-engineering/building-blocks/README.md
- ../09-engineering/building-blocks/domain-implementation-standard.md
