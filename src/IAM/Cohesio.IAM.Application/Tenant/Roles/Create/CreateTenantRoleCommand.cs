using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Roles.Create;

public sealed record CreateTenantRoleCommand(
    Guid? TenantId,
    string Code,
    string Name,
    string Description) : ICommand<Guid>;
