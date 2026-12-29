namespace Cohesio.BuildingBlocks.Domain.Identifiers;

/// <summary>
/// Defines audit metadata operations for persisted domain entities.
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAtUtc { get; }

    ActorReference? CreatedBy { get; }

    DateTimeOffset? ModifiedAtUtc { get; }

    ActorReference? ModifiedBy { get; }

    void SetCreatedAudit(DateTimeOffset createdAtUtc, ActorReference createdBy);

    void SetModifiedAudit(DateTimeOffset modifiedAtUtc, ActorReference modifiedBy);
}
