using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.Revoke;

public sealed record RevokeTenantMembershipCommand(Guid MembershipId, string? Reason = null) : ICommand;
