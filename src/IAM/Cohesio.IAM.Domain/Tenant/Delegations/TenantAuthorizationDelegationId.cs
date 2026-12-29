using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Delegations;

public readonly record struct TenantAuthorizationDelegationId : IStronglyTypedId
{
    public TenantAuthorizationDelegationId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant authorization delegation ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantAuthorizationDelegationId New() => new(Guid.NewGuid());
}
