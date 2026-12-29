using Cohesio.BuildingBlocks.Domain.DomainEvents;

namespace Cohesio.BuildingBlocks.Application.Abstractions.IntegrationEvents;

/// <summary>Translates a domain event into one or more integration events.</summary>
/// <typeparam name="TDomainEvent">The domain event type accepted by the translator.</typeparam>
public interface IIntegrationEventTranslator<in TDomainEvent>
where TDomainEvent:IDomainEvent
{
    /// <summary>Creates integration events that represent the specified domain event outside the application boundary.</summary>
    /// <param name="domainEvent">The domain event to translate.</param>
    /// <returns>The integration events produced from the domain event; the collection may be empty.</returns>
    IReadOnlyCollection<IIntegrationEvent> Translate(TDomainEvent domainEvent);
}