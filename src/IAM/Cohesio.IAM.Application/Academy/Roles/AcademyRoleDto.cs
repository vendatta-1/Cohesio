using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.IAM.Domain.Academy.Roles;

namespace Cohesio.IAM.Application.Academy.Roles;

/// <summary>Read-model DTO representing an Academy-local <see cref="AcademyRole"/> and its permissions.</summary>
public sealed record AcademyRoleDto(
    Guid Id,
    Guid AcademyId,
    string Code,
    string Name,
    string Description,
    bool IsSystemRole,
    bool IsProtected,
    AcademyRoleStatus Status,
    long Version,
    IReadOnlyList<Guid> PermissionIds)
{
    /// <summary>Maps an <see cref="AcademyRole"/> domain entity to its presentation DTO.</summary>
    public static AcademyRoleDto FromEntity(AcademyRole role) =>
        new(
            role.Id.Value,
            role.AcademyId,
            role.Code.Value,
            role.Name,
            role.Description,
            role.IsSystemRole,
            role.IsProtected,
            role.Status,
            role.Version,
            role.Permissions.Select(p => p.AcademyPermissionId.Value).ToList());
}
