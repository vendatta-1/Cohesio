using System;
using Cohesio.IAM.Domain.Academy.Permissions;

namespace Cohesio.IAM.Application.Academy.Permissions;

/// <summary>Read-model DTO representing a registered <see cref="AcademyPermission"/>.</summary>
public sealed record AcademyPermissionDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string Module,
    bool IsActive)
{
    public static AcademyPermissionDto FromEntity(AcademyPermission entity) =>
        new(entity.Id.Value, entity.Code.Value, entity.Name, entity.Description, entity.Module, entity.IsActive);
}
