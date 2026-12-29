using System;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;

namespace Cohesio.IAM.Domain.Platform.Roles;

/// <summary>
/// Child association connecting a PlatformRole to a PlatformPermission.
/// </summary>
public sealed class PlatformRolePermission
{
    private PlatformRolePermission()
    {
    }

    internal PlatformRolePermission(
        PlatformRoleId roleId,
        PlatformPermissionId permissionId,
        DateTimeOffset assignedAtUtc,
        PlatformOperatorId? assignedByOperatorId)
    {
        RoleId = roleId;
        PermissionId = permissionId;
        AssignedAtUtc = assignedAtUtc.ToUniversalTime();
        AssignedByOperatorId = assignedByOperatorId;
    }

    public PlatformRoleId RoleId { get; private set; }
    public PlatformPermissionId PermissionId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
    public PlatformOperatorId? AssignedByOperatorId { get; private set; }
}
