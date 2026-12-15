using Cohesio.BuildingBlocks.Domain.DomainEvents;

namespace Cohesio.BuildingBlocks.Application.Abstractions.IntegrationEvents;

public interface IIntegrationEventTranslator<in TDomainEvent>
where TDomainEvent:IDomainEvent
{
    IReadOnlyCollection<IIntegrationEvent> Translate(TDomainEvent domainEvent);
}