using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Entities;

/// <summary>
/// Represents an entity with a strongly typed identity.
/// </summary>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct, IStronglyTypedId
{
    protected Entity(TId id)
    {
        Id = id;
    }

    public TId Id { get; }

    public bool IsTransient => Id.IsEmpty;

    public bool Equals(Entity<TId>? other)
    {
        if (ReferenceEquals(this, other))
            return true;

        if (other is null)
            return false;

        if (GetType() != other.GetType())
            return false;

        if (IsTransient || other.IsTransient)
            return false;

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public sealed override bool Equals(object? obj)
    {
        return obj is Entity<TId> other && Equals(other);
    }

    public sealed override int GetHashCode()
    {
        return GetType().GetHashCode();
    }
}