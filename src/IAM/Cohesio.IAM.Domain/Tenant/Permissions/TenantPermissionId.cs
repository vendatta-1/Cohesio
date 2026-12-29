using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Permissions;

public readonly record struct TenantPermissionId : IStronglyTypedId
{
    public TenantPermissionId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant permission ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantPermissionId New() => new(Guid.NewGuid());
}
