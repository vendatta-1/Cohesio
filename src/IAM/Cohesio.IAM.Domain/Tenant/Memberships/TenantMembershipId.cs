using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Memberships;

public readonly record struct TenantMembershipId : IStronglyTypedId
{
    public TenantMembershipId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant membership ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantMembershipId New() => new(Guid.NewGuid());
}
