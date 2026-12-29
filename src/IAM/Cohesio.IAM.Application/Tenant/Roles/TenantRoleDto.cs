using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.IAM.Domain.Tenant.Roles;

namespace Cohesio.IAM.Application.Tenant.Roles;

/// <summary>
/// Read-model DTO representing a <see cref="TenantRole"/> and its assigned permission identifiers.
/// </summary>
public sealed record TenantRoleDto(
    Guid Id,
    Guid? TenantId,
    string Code,
    string Name,
    string Description,
    TenantRoleOrigin Origin,
    TenantRoleStatus Status,
    long Version,
    IReadOnlyList<Guid> PermissionIds)
{
    /// <summary>Maps a domain <see cref="TenantRole"/> aggregate to a <see cref="TenantRoleDto"/>.</summary>
    public static TenantRoleDto FromEntity(TenantRole role) =>
        new(
            role.Id.Value,
            role.TenantId,
            role.Code.Value,
            role.Name,
            role.Description,
            role.Origin,
            role.Status,
            role.Version,
            role.Permissions.Select(p => p.PermissionId.Value).ToList());
}
