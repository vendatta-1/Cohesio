using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.ListByMembership;

/// <summary>Query retrieving all role assignments held by a specific Tenant membership.</summary>
public sealed record ListTenantMembershipRoleAssignmentsQuery(Guid MembershipId)
    : IQuery<IReadOnlyList<TenantRoleAssignmentDto>>;
