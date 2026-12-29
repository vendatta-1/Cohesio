using Cohesio.BuildingBlocks.Domain.DomainEvents;

namespace Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;

/// <summary>
/// Dispatches domain events to their registered handlers.
/// </summary>
public interface IDomainEventDispatcher
{
    /// <summary>Asynchronously dispatches each supplied domain event.</summary>
    /// <param name="domainEvents">The events to dispatch.</param>
    /// <param name="cancellationToken">A token that can cancel event handling.</param>
    /// <returns>A task that represents completion of all event handlers.</returns>
    Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents
        , CancellationToken cancellationToken = default);
}