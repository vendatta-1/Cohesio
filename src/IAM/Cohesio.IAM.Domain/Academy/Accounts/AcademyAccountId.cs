using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Accounts;

public readonly record struct AcademyAccountId : IStronglyTypedId
{
    public AcademyAccountId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Academy account ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static AcademyAccountId New() => new(Guid.NewGuid());
}
