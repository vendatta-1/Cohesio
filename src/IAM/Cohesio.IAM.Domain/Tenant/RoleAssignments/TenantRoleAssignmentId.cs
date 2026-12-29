using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.RoleAssignments;

public readonly record struct TenantRoleAssignmentId : IStronglyTypedId
{
    public TenantRoleAssignmentId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Tenant role assignment ID cannot be empty.", nameof(value));

        Value = value;
    }

    public Guid Value { get; }
    public bool IsEmpty => Value == Guid.Empty;
    public static TenantRoleAssignmentId New() => new(Guid.NewGuid());
}
