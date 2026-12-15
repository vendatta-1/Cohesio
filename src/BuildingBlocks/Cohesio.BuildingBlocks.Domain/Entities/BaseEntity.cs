using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Entities;

public abstract class BaseEntity<TId> : Entity<TId>
where TId : struct, IStronglyTypedId 
{
    public ActorReference? CreatedBy { get; private set; }
    public ActorReference? ModifiedBy { get; private set; }
    public ActorReference? DeletedBy { get; private set; }
    public DateTimeOffset? CreatedAt { get; private set; }
    public DateTimeOffset? ModifiedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    
    protected BaseEntity(TId id) : base(id)
    {
        
    }
    /// <summary>
    /// Sets the creation audit metadata for the entity. This method should be called when the entity is created to record the timestamp and actor responsible for its creation.
    /// </summary>
    /// <param name="createdAt"></param>
    /// <param name="createdBy"></param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public void SetCreatedAudit(DateTimeOffset createdAt, ActorReference createdBy)
    {
        ArgumentNullException.ThrowIfNull(createdBy);
        if (CreatedAt.HasValue || CreatedBy is not null)
        {
            throw new InvalidOperationException("Creation audit metadata has already been set.");
        }
        CreatedAt = createdAt;
        CreatedBy = createdBy;
    }
    /// <summary>
    /// Sets the modification audit metadata for the entity. This method should be called when the entity is modified to record the timestamp and actor responsible for its modification.
    /// </summary>
    /// <param name="modifiedAt"></param>
    /// <param name="modifiedBy"></param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public void SetModifiedAudit(DateTimeOffset modifiedAt, ActorReference modifiedBy)
    {
        ArgumentNullException.ThrowIfNull(modifiedBy);
        if (ModifiedAt.HasValue || ModifiedBy is not null)
        {
            throw new InvalidOperationException("Modification audit metadata has already been set.");
        }
        ModifiedAt = modifiedAt;
        ModifiedBy = modifiedBy;
    }
    /// <summary>
    /// Sets the deletion audit metadata for the entity. This method should be called when the entity is deleted to record the timestamp and actor responsible for its deletion.
    /// </summary>
    /// <param name="deletedAt"></param>
    /// <param name="deletedBy"></param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public void SetDeletedAudit(DateTimeOffset deletedAt, ActorReference deletedBy)
    {
        ArgumentNullException.ThrowIfNull(deletedBy);
        if (DeletedAt.HasValue || DeletedBy is not null)
        {
            throw new InvalidOperationException("Deletion audit metadata has already been set.");
        }
        DeletedAt = deletedAt;
        DeletedBy = deletedBy;
    }
}