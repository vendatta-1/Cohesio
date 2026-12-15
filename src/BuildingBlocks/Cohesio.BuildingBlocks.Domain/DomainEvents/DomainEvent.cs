namespace Cohesio.BuildingBlocks.Domain.DomainEvents;

/// <summary>
/// Represents the base implementation of a domain event.
/// </summary>
public abstract record DomainEvent : IDomainEvent
{
    protected DomainEvent(DateTimeOffset occurredOnUtc)
    {
        OccurredOnUtc = occurredOnUtc.ToUniversalTime();
    }

    public DateTimeOffset OccurredOnUtc { get; }
}