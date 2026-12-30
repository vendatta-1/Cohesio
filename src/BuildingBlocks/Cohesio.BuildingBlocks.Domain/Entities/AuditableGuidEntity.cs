using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Entities;

/// <summary>
/// Lean Guid-identified auditable base entity implementing <see cref="IAuditableEntity"/> and
/// <see cref="IHasDomainEvents"/> for pragmatic vertical modules that expose flat JSON <see cref="Guid"/> IDs.
/// </summary>
public abstract class AuditableGuidEntity : IAuditableEntity, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AuditableGuidEntity(Guid id)
    {
        Id = id;
    }

    /// <summary>Gets the entity's unique identifier.</summary>
    public Guid Id { get; protected set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <inheritdoc />
    public ActorReference? CreatedBy { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? ModifiedAtUtc { get; private set; }

    /// <inheritdoc />
    public ActorReference? ModifiedBy { get; private set; }

    /// <inheritdoc />
    public void SetCreatedAudit(DateTimeOffset createdAtUtc, ActorReference createdBy)
    {
        ArgumentNullException.ThrowIfNull(createdBy);

        if (CreatedAtUtc != default || CreatedBy is not null)
            throw new InvalidOperationException("Creation audit metadata has already been set.");

        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        CreatedBy = createdBy with { };
    }

    /// <inheritdoc />
    public void SetModifiedAudit(DateTimeOffset modifiedAtUtc, ActorReference modifiedBy)
    {
        ArgumentNullException.ThrowIfNull(modifiedBy);

        ModifiedAtUtc = modifiedAtUtc.ToUniversalTime();
        ModifiedBy = modifiedBy with { };
    }

    /// <summary>Records a domain event to be dispatched on transactional commit.</summary>
    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    /// <inheritdoc />
    public IReadOnlyCollection<IDomainEvent> GetDomainEvents() => _domainEvents.AsReadOnly();

    /// <inheritdoc />
    public void ClearDomainEvents() => _domainEvents.Clear();
}
