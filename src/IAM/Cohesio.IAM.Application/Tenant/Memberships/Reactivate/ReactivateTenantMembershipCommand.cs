using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.Reactivate;

/// <summary>
/// Command requesting reactivation of a suspended Tenant membership.
/// </summary>
/// <param name="MembershipId">The identifier of the suspended Tenant membership.</param>
public sealed record ReactivateTenantMembershipCommand(Guid MembershipId) : ICommand;
