namespace Cohesio.BuildingBlocks.Application.Abstractions.IntegrationEvents;

public interface IIntegrationEventHandler<in TIntegrationEvent>
    where TIntegrationEvent : IIntegrationEvent
{
    Task Handle(
        TIntegrationEvent integrationEvent,
        CancellationToken cancellationToken);
}