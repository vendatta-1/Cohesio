using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Permissions;

public readonly record struct AcademyPermissionId : IStronglyTypedId
{
    public AcademyPermissionId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy permission ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static AcademyPermissionId New() => new(Guid.NewGuid());
}
