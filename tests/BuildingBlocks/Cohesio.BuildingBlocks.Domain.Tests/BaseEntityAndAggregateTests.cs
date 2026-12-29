using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Tests;

public sealed class BaseEntityAndAggregateTests
{
    private readonly record struct TestId(Guid Value) : IStronglyTypedId
    {
        public bool IsEmpty => Value == Guid.Empty;
    }

    private sealed record TestDomainEvent(DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);

    private sealed class TestAggregate(TestId id) : AggregateRoot<TestId>(id)
    {
        public void Emit(IDomainEvent domainEvent) => RaiseDomainEvent(domainEvent);
    }

    [Fact]
    public void Entities_with_same_non_empty_id_and_type_are_equal()
    {
        var id = new TestId(Guid.NewGuid());
        var first = new TestAggregate(id);
        var second = new TestAggregate(id);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Transient_entities_are_only_equal_by_reference()
    {
        var first = new TestAggregate(new TestId(Guid.Empty));
        var second = new TestAggregate(new TestId(Guid.Empty));

        Assert.True(first.IsTransient);
        Assert.Equal(first, first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void BaseEntity_sets_created_audit_once_and_updates_modified_audit_in_utc()
    {
        var aggregate = new TestAggregate(new TestId(Guid.NewGuid()));
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);
        var createdLocal = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.FromHours(2));
        var modifiedLocal = new DateTimeOffset(2026, 12, 20, 14, 0, 0, TimeSpan.FromHours(2));

        aggregate.SetCreatedAudit(createdLocal, actor);

        Assert.Equal(createdLocal.ToUniversalTime(), aggregate.CreatedAtUtc);
        Assert.Equal(TimeSpan.Zero, aggregate.CreatedAtUtc.Offset);
        Assert.Equal(actor, aggregate.CreatedBy);
        Assert.Throws<InvalidOperationException>(() => aggregate.SetCreatedAudit(modifiedLocal, actor));

        aggregate.SetModifiedAudit(modifiedLocal, actor);

        Assert.Equal(modifiedLocal.ToUniversalTime(), aggregate.ModifiedAtUtc);
        Assert.Equal(actor, aggregate.ModifiedBy);
    }

    [Fact]
    public void AggregateRoot_collects_and_clears_domain_events()
    {
        var aggregate = new TestAggregate(new TestId(Guid.NewGuid()));
        var ev = new TestDomainEvent(DateTimeOffset.UtcNow);

        aggregate.Emit(ev);

        Assert.Single(aggregate.GetDomainEvents());
        aggregate.ClearDomainEvents();
        Assert.Empty(aggregate.GetDomainEvents());
    }

    [Fact]
    public void ActorReference_enforces_context_id_rules()
    {
        var actorId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        var platformActor = new ActorReference(actorId, ActorType.System, IdentityContext.Platform);
        Assert.Null(platformActor.ContextId);

        Assert.Throws<ArgumentException>(() =>
            new ActorReference(actorId, ActorType.Human, IdentityContext.Platform, tenantId));

        Assert.Throws<ArgumentException>(() =>
            new ActorReference(actorId, ActorType.Human, IdentityContext.Tenant, null));

        var tenantActor = new ActorReference(actorId, ActorType.Human, IdentityContext.Tenant, tenantId);
        Assert.Equal(tenantId, tenantActor.ContextId);
    }
}
