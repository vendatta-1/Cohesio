using Cohesio.BuildingBlocks.Domain.DomainEvents;

namespace Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;

/// <summary>
/// Handles domain events in the application layer.
/// </summary>
/// <typeparam name="TDomainEvent">The domain event type handled by this implementation.</typeparam>
public interface IDomainEventHandler<TDomainEvent>
    where TDomainEvent: IDomainEvent
{
    /// <summary>
    /// Handles the specified domain event.
    /// </summary>
    /// <param name="domainEvent">The domain event to handle.</param>
    /// <param name="cancellationToken">A token that can cancel the handling operation.</param>
    /// <returns>A task that represents the asynchronous handling operation.</returns>
    Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken =default);
}

/// <summary>
/// Handles a domain event when its concrete type is not available at compile time.
/// </summary>
public interface IDomainEventHandler
{
    /// <summary>Asynchronously handles the specified domain event.</summary>
    /// <param name="domainEvent">The event to handle.</param>
    /// <param name="cancellationToken">A token that can cancel the handling operation.</param>
    /// <returns>A task that represents the asynchronous handling operation.</returns>
    Task Handle(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}