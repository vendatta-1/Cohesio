using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Operators;

public readonly record struct PlatformOperatorId : IStronglyTypedId
{
    public PlatformOperatorId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Platform operator ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }

    public bool IsEmpty => Value == Guid.Empty;

    public static PlatformOperatorId New() => new(Guid.NewGuid());
}
