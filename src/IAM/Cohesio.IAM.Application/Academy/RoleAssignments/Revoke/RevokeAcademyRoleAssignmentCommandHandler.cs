using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.RoleAssignments;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.Revoke;

/// <summary>Handles <see cref="RevokeAcademyRoleAssignmentCommand"/> inside the resolved Academy boundary.</summary>
public sealed class RevokeAcademyRoleAssignmentCommandHandler(
    IAcademyRoleAssignmentRepository assignmentRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RevokeAcademyRoleAssignmentCommand>
{
    /// <summary>Revokes the Academy role assignment and commits via unit of work.</summary>
    public async Task<Result> Handle(RevokeAcademyRoleAssignmentCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var assignment = await assignmentRepository.GetByIdAsync(new AcademyRoleAssignmentId(request.AssignmentId), cancellationToken);
        if (assignment is null || assignment.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.RoleAssignmentNotFound(request.AssignmentId));

        try
        {
            assignment.Revoke(clock.UtcNow, actorResult.Value, request.Reason);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
