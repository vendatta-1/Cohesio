using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Domain.Entities;

/// <summary>
/// Represents a domain entity with a strongly typed identity and identity-based equality semantics.
/// </summary>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct, IStronglyTypedId
{
    /// <summary>Initializes an entity with the specified strongly typed identifier.</summary>
    protected Entity(TId id)
    {
        Id = id;
    }

    /// <summary>Gets the entity's strongly typed identifier.</summary>
    public TId Id { get; }

    /// <summary>Gets whether the entity has not yet been assigned a non-empty identifier.</summary>
    public bool IsTransient => Id.IsEmpty;

    /// <inheritdoc />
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

    /// <inheritdoc />
    public sealed override bool Equals(object? obj) =>
        obj is Entity<TId> other && Equals(other);

    /// <inheritdoc />
    public sealed override int GetHashCode() =>
        IsTransient
            ? GetType().GetHashCode()
            : HashCode.Combine(GetType(), Id);

    /// <summary>Determines whether two entities have the same concrete type and non-transient identifier.</summary>
    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) =>
        Equals(left, right);

    /// <summary>Determines whether two entities are not equal.</summary>
    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) =>
        !Equals(left, right);
}
