using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.Activate;

/// <summary>
/// Command requesting activation of a pending <see cref="Cohesio.IAM.Domain.Tenant.Memberships.TenantMembership"/>.
/// </summary>
/// <param name="MembershipId">The identifier of the pending Tenant membership.</param>
public sealed record ActivateTenantMembershipCommand(Guid MembershipId) : ICommand;
