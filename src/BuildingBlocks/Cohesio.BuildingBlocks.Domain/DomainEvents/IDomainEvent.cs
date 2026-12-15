namespace Cohesio.BuildingBlocks.Domain.DomainEvents;

public interface IDomainEvent
{
    DateTimeOffset OccurredOnUtc { get; }
}