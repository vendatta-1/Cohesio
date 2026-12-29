using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.ListByMembership;

/// <summary>Handles <see cref="ListAcademyMembershipRoleAssignmentsQuery"/> filtered strictly to the target Academy.</summary>
public sealed class ListAcademyMembershipRoleAssignmentsQueryHandler(
    IAcademyRoleAssignmentRepository assignmentRepository)
    : IQueryHandler<ListAcademyMembershipRoleAssignmentsQuery, IReadOnlyList<AcademyRoleAssignmentDto>>
{
    /// <summary>Returns all Academy role assignments belonging to the requested membership.</summary>
    public async Task<Result<IReadOnlyList<AcademyRoleAssignmentDto>>> Handle(
        ListAcademyMembershipRoleAssignmentsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.MembershipId == Guid.Empty)
            return Result.Failure<IReadOnlyList<AcademyRoleAssignmentDto>>(AcademyIamErrors.MembershipNotFound(request.MembershipId));

        var assignments = await assignmentRepository.GetByMembershipIdAsync(
            new AcademyMembershipId(request.MembershipId),
            cancellationToken);

        IReadOnlyList<AcademyRoleAssignmentDto> dtos = assignments
            .Where(a => a.AcademyId == request.AcademyId)
            .Select(AcademyRoleAssignmentDto.FromEntity)
            .ToList();

        return Result.Success(dtos);
    }
}
