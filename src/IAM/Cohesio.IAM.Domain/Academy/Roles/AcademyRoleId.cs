using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Roles;

public readonly record struct AcademyRoleId : IStronglyTypedId
{
    public AcademyRoleId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy role ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static AcademyRoleId New() => new(Guid.NewGuid());
}
