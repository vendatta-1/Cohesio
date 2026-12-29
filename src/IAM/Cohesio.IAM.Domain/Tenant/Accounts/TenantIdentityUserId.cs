using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Accounts;

public readonly record struct TenantIdentityUserId : IStronglyTypedId
{
    public TenantIdentityUserId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant Identity user ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantIdentityUserId New() => new(Guid.NewGuid());
}
