using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.Suspend;

public sealed record SuspendTenantMembershipCommand(Guid MembershipId) : ICommand;
