using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.RoleAssignments;

public readonly record struct PlatformRoleAssignmentId : IStronglyTypedId
{
    public PlatformRoleAssignmentId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Platform role assignment ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static PlatformRoleAssignmentId New() => new(Guid.NewGuid());
}
