using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.ListByMembership;

/// <summary>Handles <see cref="ListTenantMembershipRoleAssignmentsQuery"/> by listing all assignments for the membership.</summary>
public sealed class ListTenantMembershipRoleAssignmentsQueryHandler(
    ITenantRoleAssignmentRepository assignmentRepository)
    : IQueryHandler<ListTenantMembershipRoleAssignmentsQuery, IReadOnlyList<TenantRoleAssignmentDto>>
{
    /// <summary>Returns the role assignments associated with the specified Tenant membership.</summary>
    public async Task<Result<IReadOnlyList<TenantRoleAssignmentDto>>> Handle(
        ListTenantMembershipRoleAssignmentsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.MembershipId == Guid.Empty)
            return Result.Failure<IReadOnlyList<TenantRoleAssignmentDto>>(TenantIamErrors.MembershipNotFound(request.MembershipId));

        var assignments = await assignmentRepository.GetByMembershipIdAsync(
            new TenantMembershipId(request.MembershipId),
            cancellationToken);

        IReadOnlyList<TenantRoleAssignmentDto> dtos = assignments.Select(TenantRoleAssignmentDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
