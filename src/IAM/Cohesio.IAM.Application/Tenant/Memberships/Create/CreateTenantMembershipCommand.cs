using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.Create;

public sealed record CreateTenantMembershipCommand(
    Guid TenantAccountId,
    Guid TenantId,
    bool ActivateImmediately = false) : ICommand<Guid>;
