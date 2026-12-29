namespace Cohesio.BuildingBlocks.Application.Abstractions.IntegrationEvents;

/// <summary>Handles integration events of the specified type.</summary>
/// <typeparam name="TIntegrationEvent">The type of integration event to handle.</typeparam>
public interface IIntegrationEventHandler<in TIntegrationEvent>
    where TIntegrationEvent : IIntegrationEvent
{
    /// <summary>Asynchronously handles an integration event.</summary>
    /// <param name="integrationEvent">The integration event to handle.</param>
    /// <param name="cancellationToken">A token that can cancel the handling operation.</param>
    /// <returns>A task that represents the asynchronous handling operation.</returns>
    Task Handle(
        TIntegrationEvent integrationEvent,
        CancellationToken cancellationToken);
}