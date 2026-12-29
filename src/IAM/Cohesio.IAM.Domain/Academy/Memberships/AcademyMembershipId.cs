using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Memberships;

public readonly record struct AcademyMembershipId : IStronglyTypedId
{
    public AcademyMembershipId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy membership ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static AcademyMembershipId New() => new(Guid.NewGuid());
}
