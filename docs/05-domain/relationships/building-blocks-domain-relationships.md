# BuildingBlocks — Domain Relationships

## 1. Identity
Entity<TId> depends on IStronglyTypedId.
Concrete strongly typed identifiers implement IStronglyTypedId.

## 2. Entity Inheritance
Entity<TId>
    |
    +-- BaseEntity<TId>
            |
            +-- AggregateRoot<TId>

Entity provides identity and equality.
BaseEntity adds audit metadata.
AggregateRoot owns domain events.

## 3. Audit Actor
BaseEntity references ActorReference for creation and modification.

ActorReference contains:
- ActorId
- ActorType
- IdentityContext
- ContextId

It does not reference ASP.NET Identity or EF Core entities.

## 4. Aggregate
An aggregate root owns its aggregate consistency boundary.
Child entities are modified through the aggregate root when required
to preserve aggregate invariants.

## 5. Domain Events
AggregateRoot collects domain events.
Application and Infrastructure coordinate dispatch.
Selected domain events may be translated into integration events.

Domain events and integration events are separate contracts.

## 6. Dependency Restrictions
Domain primitives must not reference:
- DbContext
- EntityEntry
- SaveChangesInterceptor
- HttpContext
- ClaimsPrincipal
- IdentityUser
- Message broker clients

Infrastructure adapts these concerns to the domain model.
