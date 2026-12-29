using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.ListByMembership;

/// <summary>Query retrieving all scoped role assignments held by an Academy membership.</summary>
public sealed record ListAcademyMembershipRoleAssignmentsQuery(Guid AcademyId, Guid MembershipId)
    : IQuery<IReadOnlyList<AcademyRoleAssignmentDto>>;
