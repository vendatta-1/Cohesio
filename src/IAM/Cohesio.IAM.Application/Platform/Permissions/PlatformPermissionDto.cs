using System;
using Cohesio.IAM.Domain.Platform.Permissions;

namespace Cohesio.IAM.Application.Platform.Permissions;

/// <summary>Read-model DTO representing a registered <see cref="PlatformPermission"/>.</summary>
public sealed record PlatformPermissionDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string Resource,
    PlatformPermissionRiskLevel RiskLevel,
    bool IsActive)
{
    public static PlatformPermissionDto FromEntity(PlatformPermission entity) =>
        new(entity.Id.Value, entity.Code.Value, entity.Name, entity.Description, entity.Resource, entity.RiskLevel, entity.IsActive);
}
