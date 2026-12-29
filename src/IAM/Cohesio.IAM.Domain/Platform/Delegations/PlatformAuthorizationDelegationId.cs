using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Delegations;

public readonly record struct PlatformAuthorizationDelegationId : IStronglyTypedId
{
    public PlatformAuthorizationDelegationId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Platform authorization delegation ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static PlatformAuthorizationDelegationId New() => new(Guid.NewGuid());
}
