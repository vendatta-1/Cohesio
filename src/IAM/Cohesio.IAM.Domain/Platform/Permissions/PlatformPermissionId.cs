using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Permissions;

public readonly record struct PlatformPermissionId : IStronglyTypedId
{
    public PlatformPermissionId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Platform permission ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static PlatformPermissionId New() => new(Guid.NewGuid());
}
