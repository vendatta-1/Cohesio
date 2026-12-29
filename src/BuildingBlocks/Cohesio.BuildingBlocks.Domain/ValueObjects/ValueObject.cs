using System;
using System.Collections.Generic;
using System.Linq;

namespace Cohesio.BuildingBlocks.Domain.ValueObjects;

/// <summary>
/// Framework-independent base class for DDD Value Objects with structural equality and immutability semantics.
/// </summary>
public abstract class ValueObject : IEquatable<ValueObject>
{
    /// <summary>
    /// Returns the atomic values that define structural equality for this value object.
    /// </summary>
    protected abstract IEnumerable<object?> GetEqualityComponents();

    /// <inheritdoc />
    public bool Equals(ValueObject? other)
    {
        if (ReferenceEquals(this, other))
            return true;

        if (other is null || GetType() != other.GetType())
            return false;

        return GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());
    }

    /// <inheritdoc />
    public sealed override bool Equals(object? obj) =>
        obj is ValueObject other && Equals(other);

    /// <inheritdoc />
    public sealed override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(GetType());

        foreach (var component in GetEqualityComponents())
            hash.Add(component);

        return hash.ToHashCode();
    }

    /// <summary>Determines whether two value objects are structurally equal.</summary>
    public static bool operator ==(ValueObject? left, ValueObject? right) =>
        Equals(left, right);

    /// <summary>Determines whether two value objects are structurally unequal.</summary>
    public static bool operator !=(ValueObject? left, ValueObject? right) =>
        !Equals(left, right);
}
