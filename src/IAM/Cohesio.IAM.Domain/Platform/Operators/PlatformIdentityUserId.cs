using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Operators;

public readonly record struct PlatformIdentityUserId : IStronglyTypedId
{
    public PlatformIdentityUserId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Platform Identity user ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }

    public bool IsEmpty => Value == Guid.Empty;

    public static PlatformIdentityUserId New() => new(Guid.NewGuid());
}
