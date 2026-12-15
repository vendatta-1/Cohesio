using Cohesio.BuildingBlocks.Domain.DomainEvents;

namespace Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvet
        , CancellationToken cancellationToken = default);
}