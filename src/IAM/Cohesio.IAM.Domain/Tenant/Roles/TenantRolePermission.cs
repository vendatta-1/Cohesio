using System;
using Cohesio.IAM.Domain.Tenant.Permissions;

namespace Cohesio.IAM.Domain.Tenant.Roles;

public sealed class TenantRolePermission
{
    private TenantRolePermission()
    {
    }

    internal TenantRolePermission(
        TenantRoleId roleId,
        TenantPermissionId permissionId,
        DateTimeOffset assignedAtUtc)
    {
        RoleId = roleId;
        PermissionId = permissionId;
        AssignedAtUtc = assignedAtUtc.ToUniversalTime();
    }

    public TenantRoleId RoleId { get; private set; }
    public TenantPermissionId PermissionId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
}
