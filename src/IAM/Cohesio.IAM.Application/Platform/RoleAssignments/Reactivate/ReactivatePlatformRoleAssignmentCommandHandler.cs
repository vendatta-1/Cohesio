using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.RoleAssignments;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Reactivate;

public sealed class ReactivatePlatformRoleAssignmentCommandHandler(
    IPlatformRoleAssignmentRepository assignmentRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<ReactivatePlatformRoleAssignmentCommand>
{
    public async Task<Result> Handle(ReactivatePlatformRoleAssignmentCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var assignment = await assignmentRepository.GetByIdAsync(new PlatformRoleAssignmentId(request.AssignmentId), cancellationToken);
        if (assignment is null)
            return Result.Failure(PlatformIamErrors.RoleAssignmentNotFound(request.AssignmentId));

        try
        {
            assignment.Reactivate(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
