using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Roles;

public readonly record struct TenantRoleId : IStronglyTypedId
{
    public TenantRoleId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant role ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantRoleId New() => new(Guid.NewGuid());
}
