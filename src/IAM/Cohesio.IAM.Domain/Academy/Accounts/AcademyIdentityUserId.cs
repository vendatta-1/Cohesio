using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Accounts;

public readonly record struct AcademyIdentityUserId : IStronglyTypedId
{
    public AcademyIdentityUserId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy Identity user ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static AcademyIdentityUserId New() => new(Guid.NewGuid());
}
