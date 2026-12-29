using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Entities;

public abstract class AggregateRoot<TId> : BaseEntity<TId>, IHasDomainEvents
    where TId : struct, IStronglyTypedId
{
    protected AggregateRoot(TId id) : base(id)
    {
        
    }

    private readonly List<IDomainEvent> _domainEvents = [];
    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }
    public IReadOnlyCollection<IDomainEvent> GetDomainEvents()
    {
        return _domainEvents.ToList().AsReadOnly();
    }
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}