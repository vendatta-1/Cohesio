using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.Revoke;

/// <summary>Command permanently revoking a <see cref="Cohesio.IAM.Domain.Tenant.RoleAssignments.TenantRoleAssignment"/>.</summary>
public sealed record RevokeTenantRoleAssignmentCommand(Guid AssignmentId, string? Reason = null) : ICommand;
