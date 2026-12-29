using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Roles.Deactivate;

/// <summary>Command deactivating an active Tenant role so it cannot receive new assignments or authorize requests.</summary>
public sealed record DeactivateTenantRoleCommand(Guid RoleId) : ICommand;
