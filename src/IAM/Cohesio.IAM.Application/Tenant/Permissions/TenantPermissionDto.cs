using System;
using Cohesio.IAM.Domain.Tenant.Permissions;

namespace Cohesio.IAM.Application.Tenant.Permissions;

/// <summary>Read-model DTO representing a registered <see cref="TenantPermission"/>.</summary>
public sealed record TenantPermissionDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string Category,
    bool IsActive)
{
    public static TenantPermissionDto FromEntity(TenantPermission entity) =>
        new(entity.Id.Value, entity.Code.Value, entity.Name, entity.Description, entity.Category, entity.IsActive);
}
