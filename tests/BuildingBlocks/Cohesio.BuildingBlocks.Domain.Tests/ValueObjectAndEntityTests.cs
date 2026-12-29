using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Domain.ValueObjects;
using Xunit;

namespace Cohesio.BuildingBlocks.Domain.Tests;

/// <summary>
/// Verifies <see cref="ValueObject"/> structural equality and <see cref="Entity{TId}"/> identity hashing &amp; operators.
/// </summary>
public sealed class ValueObjectAndEntityTests
{
    private readonly record struct SampleId(Guid Value) : IStronglyTypedId
    {
        public bool IsEmpty => Value == Guid.Empty;
    }

    private sealed class SampleEntity(SampleId id) : Entity<SampleId>(id);

    private sealed class MoneyValue(decimal amount, string currency) : ValueObject
    {
        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return amount;
            yield return currency;
        }
    }

    [Fact]
    public void ValueObject_supports_structural_equality_hashcode_and_operators()
    {
        var a = new MoneyValue(100m, "USD");
        var b = new MoneyValue(100m, "USD");
        var c = new MoneyValue(200m, "USD");

        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.True(a != c);
        Assert.False(a == c);
    }

    [Fact]
    public void Entity_uses_id_in_hashcode_and_supports_equality_operators()
    {
        var id1 = new SampleId(Guid.NewGuid());
        var id2 = new SampleId(Guid.NewGuid());

        var e1a = new SampleEntity(id1);
        var e1b = new SampleEntity(id1);
        var e2 = new SampleEntity(id2);

        Assert.True(e1a == e1b);
        Assert.Equal(e1a.GetHashCode(), e1b.GetHashCode());
        Assert.True(e1a != e2);
        Assert.NotEqual(e1a.GetHashCode(), e2.GetHashCode());
    }
}
