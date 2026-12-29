using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Entities;

/// <summary>
/// Base class for persisted domain entities with strongly typed identity and standard UTC audit metadata.
/// </summary>
public abstract class BaseEntity<TId> : Entity<TId>, IAuditableEntity
    where TId : struct, IStronglyTypedId
{
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public ActorReference? CreatedBy { get; private set; }
    public DateTimeOffset? ModifiedAtUtc { get; private set; }
    public ActorReference? ModifiedBy { get; private set; }

    protected BaseEntity(TId id) : base(id)
    {
    }

    /// <summary>
    /// Sets the creation audit metadata for the entity. Can only be set once.
    /// </summary>
    public void SetCreatedAudit(DateTimeOffset createdAtUtc, ActorReference createdBy)
    {
        ArgumentNullException.ThrowIfNull(createdBy);

        if (CreatedAtUtc != default || CreatedBy is not null)
        {
            throw new InvalidOperationException("Creation audit metadata has already been set.");
        }

        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        CreatedBy = createdBy with { };
    }

    /// <summary>
    /// Updates the last modification audit metadata for the entity.
    /// </summary>
    public void SetModifiedAudit(DateTimeOffset modifiedAtUtc, ActorReference modifiedBy)
    {
        ArgumentNullException.ThrowIfNull(modifiedBy);

        ModifiedAtUtc = modifiedAtUtc.ToUniversalTime();
        ModifiedBy = modifiedBy with { };
    }
}
