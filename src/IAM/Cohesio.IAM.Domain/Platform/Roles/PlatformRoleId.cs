using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Roles;

public readonly record struct PlatformRoleId : IStronglyTypedId
{
    public PlatformRoleId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Platform role ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static PlatformRoleId New() => new(Guid.NewGuid());
}
