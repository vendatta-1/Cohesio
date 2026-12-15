# BuildingBlocks Domain Entities

## 1. Purpose

This document defines the shared entity model used throughout Cohesio.

The BuildingBlocks Domain project provides reusable domain foundations. It must remain independent of application, infrastructure, persistence, and presentation concerns.

The entity model establishes:

- Strongly typed identity.
- Entity equality.
- Common audit metadata.
- Deletion audit metadata.
- Aggregate root responsibilities.
- Domain event ownership.

These abstractions provide technical foundations without introducing business rules belonging to individual modules.

## 2. Strongly Typed Identifiers

### 2.1 Purpose

Every entity requires an identity.

Using Guid directly everywhere makes it possible to accidentally pass an identifier belonging to another entity type.

Strongly typed identifiers prevent this category of programming error.

For example:

- StudentId identifies a student.
- CourseId identifies a course.
- TenantId identifies a tenant.
- AcademyId identifies an academy.

These identifiers may all internally contain Guid values, but they are different types.

### 2.2 IStronglyTypedId

Location:

`Identifiers/IStronglyTypedId.cs`

Responsibilities:

- Expose the underlying Guid.
- Provide a common contract for strongly typed identifiers.
- Provide a default empty-identifier check.

The interface does not generate identifiers or define business-specific identity rules.

### 2.3 Identifier Implementation

Domain-specific identifier types should normally be implemented as readonly record structs.

Example:

    public readonly record struct StudentId(Guid Value)
        : IStronglyTypedId;

Identifier creation and validation policies may be added when required by the domain.

## 3. Entity<TId>

Location:

`Entities/Entity.cs`

### 3.1 Purpose

Entity<TId> is the foundational base class for objects whose identity defines their continuity.

Two entities can have different property values and still represent the same entity when they have the same valid identity and concrete entity type.

### 3.2 Responsibilities

- Store the entity identifier.
- Expose whether the identifier is transient.
- Implement entity equality.
- Prevent equality from being based on mutable properties.

### 3.3 Equality Rules

1. An object is equal to itself.
2. A null object is never equal to an entity.
3. Different concrete entity types are not equal.
4. Two different transient entities are not equal.
5. Two persisted entities of the same concrete type are equal when their identifiers are equal.

### 3.4 Hash Code

The hash code must remain stable while an entity's identifier changes from an empty value to a generated value.

The implementation therefore uses the concrete entity type rather than the identifier.

## 4. BaseEntity<TId>

Location:

`Entities/BaseEntity.cs`

### 4.1 Purpose

BaseEntity<TId> extends Entity<TId> with common audit metadata.

It is intended for entities that participate in the application's audit lifecycle.

### 4.2 Creation Metadata

- CreatedAtUtc
- CreatedBy

CreatedAtUtc records when the entity was created.

CreatedBy identifies the actor responsible for creation.

Creation metadata must not be overwritten after its initial assignment.

### 4.3 Modification Metadata

- ModifiedAtUtc
- ModifiedBy

These properties represent the latest modification information.

Modification metadata must only be assigned after creation metadata has been established.

### 4.4 Deletion Metadata

- DeletedAtUtc
- DeletedBy

These properties record when an entity was marked as deleted and who performed the operation.

Deletion metadata is separate from the persistence deletion strategy.

The presence of deletion metadata does not automatically implement soft deletion.

The owning module determines whether an entity supports soft deletion, physical deletion, archival, or another lifecycle policy.

### 4.5 Audit Assignment

Audit metadata should be assigned through controlled methods rather than public setters.

The methods should:

- Reject null actor references.
- Normalize timestamps to UTC.
- Prevent reassignment of creation metadata.
- Require creation metadata before modification metadata.
- Prevent repeated deletion metadata assignment.

Infrastructure components may populate audit information during persistence operations, while domain operations retain control over lifecycle rules.

### 4.6 Properties

The common audit properties are:

- Id
- CreatedAtUtc
- CreatedBy
- ModifiedAtUtc
- ModifiedBy
- DeletedAtUtc
- DeletedBy

### 4.7 Explicit Exclusions

BaseEntity does not own:

- TenantId.
- AcademyId.
- IsDeleted.
- RowVersion.
- Authentication credentials.
- Authorization permissions.

These concerns are either module-specific or infrastructure-specific.

## 5. ActorReference

Location:

`Identifiers/ActorReference.cs`

### 5.1 Purpose

ActorReference identifies the actor responsible for an operation.

A Guid alone is insufficient because Cohesio supports different identity contexts.

### 5.2 Properties

- ActorId
- ActorType
- IdentityContext
- ContextId

### 5.3 Actor Types

ActorType defines the kind of actor:

- Human
- System
- Service

### 5.4 Identity Contexts

IdentityContext defines where the actor operates:

- Platform
- Tenant
- Academy

### 5.5 Context Validation

Platform actors must not have a ContextId.

Tenant actors must have a valid Tenant context identifier.

Academy actors must have a valid Academy context identifier.

ActorReference must reject empty actor identifiers and invalid enum values.

### 5.6 Responsibility Boundary

ActorReference is audit metadata.

It does not authenticate an actor, establish authorization, validate permissions, or determine whether an operation is allowed.

Those responsibilities belong to identity and security components.

## 6. AggregateRoot<TId>

Location:

`Entities/AggregateRoot.cs`

### 6.1 Purpose

AggregateRoot<TId> represents the root entity of an aggregate.

The aggregate root is the entry point through which external application operations modify the aggregate.

It protects the aggregate's consistency boundary.

### 6.2 Responsibilities

- Inherit identity and audit behavior from BaseEntity<TId>.
- Own the aggregate's domain event collection.
- Allow domain behavior to raise domain events.
- Expose collected events for controlled dispatch.
- Allow collected events to be cleared after successful processing.

### 6.3 Domain Event Ownership

Domain events are collected by the aggregate root.

Ordinary child entities do not independently own aggregate event collections.

A child entity may participate in domain behavior, but the aggregate root remains responsible for collecting events raised within its consistency boundary.

### 6.4 Encapsulation

The internal event collection must not be publicly mutable.

Domain behavior should raise events through a protected method.

Application and infrastructure components may retrieve and clear events through the aggregate root's controlled API.

## 7. IDomainEvent

Location:

`DomainEvents/IDomainEvent.cs`

### 7.1 Purpose

IDomainEvent represents a fact that occurred inside the domain.

### 7.2 Contract

The interface exposes:

- OccurredOnUtc

This timestamp represents when the domain event occurred.

### 7.3 Rules

- Domain events belong to the Domain layer.
- Domain events must not depend on application or infrastructure libraries.
- Events should represent facts, not commands.
- Event data should be immutable after creation.
- Domain events are not automatically integration events.
- External communication must be handled through explicit integration-event contracts.

## 8. Entity Categories

### 8.1 Aggregate Roots

Aggregate roots inherit from AggregateRoot<TId>.

They own aggregate consistency and domain event collection.

### 8.2 Child Entities

Child entities may inherit from BaseEntity<TId> when they require identity and audit metadata.

They remain under the ownership and consistency boundary of their aggregate root.

### 8.3 Identity-Only Entities

An entity that requires identity and equality but does not require the common audit lifecycle may inherit directly from Entity<TId>.

### 8.4 Value Objects

Value objects represent concepts defined by their values rather than identity.

They do not inherit from Entity<TId> or BaseEntity<TId>.

## 9. Dependency Rules

The Domain project must not depend on:

- Entity Framework Core.
- ASP.NET Core.
- MediatR or other application messaging libraries.
- Database providers.
- HTTP clients.
- Logging frameworks.
- Infrastructure services.

Domain abstractions must remain independent and reusable.

## 10. Design Principles

The entity model follows these principles:

1. Identity is explicit and strongly typed.
2. Entity equality is identity-based.
3. Audit metadata is controlled.
4. Actor information is context-aware.
5. Aggregate roots protect consistency boundaries.
6. Domain events are owned by aggregates.
7. Persistence strategies do not leak into generic domain abstractions.
8. Business-specific lifecycle rules remain inside their owning modules.

## 11. Completion Criteria

The entity foundation is considered complete when:

- Strongly typed identifiers compile.
- Entity equality follows the documented rules.
- BaseEntity enforces audit assignment rules.
- ActorReference validates its context.
- AggregateRoot safely manages domain events.
- Domain abstractions have no infrastructure dependencies.
- Relevant unit tests cover equality, validation, and audit behavior.
