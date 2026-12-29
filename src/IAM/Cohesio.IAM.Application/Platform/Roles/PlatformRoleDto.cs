using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Roles;

public sealed record PlatformRoleDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    bool IsSystemDefined,
    PlatformRoleStatus Status,
    int Version,
    IReadOnlyList<Guid> PermissionIds)
{
    public static PlatformRoleDto FromEntity(PlatformRole role) =>
        new(
            role.Id.Value,
            role.Code.Value,
            role.Name,
            role.Description,
            role.IsSystemDefined,
            role.Status,
            role.Version,
            role.Permissions.Select(p => p.PermissionId.Value).ToList());
}
