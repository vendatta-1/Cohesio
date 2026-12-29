using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Roles.RemovePermission;

/// <summary>
/// Command removing a permission association from a <see cref="Cohesio.IAM.Domain.Tenant.Roles.TenantRole"/>.
/// </summary>
public sealed record RemovePermissionFromTenantRoleCommand(Guid RoleId, Guid PermissionId) : ICommand;
