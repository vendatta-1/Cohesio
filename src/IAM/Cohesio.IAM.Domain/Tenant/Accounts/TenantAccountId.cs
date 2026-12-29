using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Accounts;

public readonly record struct TenantAccountId : IStronglyTypedId
{
    public TenantAccountId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant account ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantAccountId New() => new(Guid.NewGuid());
}
