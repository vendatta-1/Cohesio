using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.ListByOperator;

public sealed class ListOperatorRoleAssignmentsQueryHandler(
    IPlatformRoleAssignmentRepository assignmentRepository)
    : IQueryHandler<ListOperatorRoleAssignmentsQuery, IReadOnlyList<PlatformRoleAssignmentDto>>
{
    public async Task<Result<IReadOnlyList<PlatformRoleAssignmentDto>>> Handle(
        ListOperatorRoleAssignmentsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.OperatorId == Guid.Empty)
            return Result.Failure<IReadOnlyList<PlatformRoleAssignmentDto>>(PlatformIamErrors.OperatorNotFound(request.OperatorId));

        var assignments = await assignmentRepository.GetByOperatorIdAsync(
            new PlatformOperatorId(request.OperatorId),
            cancellationToken);

        IReadOnlyList<PlatformRoleAssignmentDto> dtos = assignments
            .Select(PlatformRoleAssignmentDto.FromEntity)
            .ToList();

        return Result.Success(dtos);
    }
}
