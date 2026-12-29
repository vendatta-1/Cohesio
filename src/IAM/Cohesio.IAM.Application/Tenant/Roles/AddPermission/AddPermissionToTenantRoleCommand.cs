using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Roles.AddPermission;

/// <summary>
/// Command adding a catalog-registered Tenant permission to a <see cref="Cohesio.IAM.Domain.Tenant.Roles.TenantRole"/>.
/// </summary>
/// <param name="RoleId">Identifier of the target Tenant role.</param>
/// <param name="PermissionCode">Stable permission code from the Tenant authorization catalog.</param>
public sealed record AddPermissionToTenantRoleCommand(Guid RoleId, string PermissionCode) : ICommand;
