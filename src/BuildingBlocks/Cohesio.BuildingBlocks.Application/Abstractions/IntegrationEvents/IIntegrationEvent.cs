namespace Cohesio.BuildingBlocks.Application.Abstractions.IntegrationEvents;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAtUtc { get; }
}