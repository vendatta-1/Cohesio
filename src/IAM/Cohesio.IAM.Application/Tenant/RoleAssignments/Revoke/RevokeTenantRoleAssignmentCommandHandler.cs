using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.Revoke;

/// <summary>Handles <see cref="RevokeTenantRoleAssignmentCommand"/> by permanently revoking the target assignment.</summary>
public sealed class RevokeTenantRoleAssignmentCommandHandler(
    ITenantRoleAssignmentRepository assignmentRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RevokeTenantRoleAssignmentCommand>
{
    /// <summary>Revokes the target Tenant role assignment and persists changes.</summary>
    public async Task<Result> Handle(RevokeTenantRoleAssignmentCommand request, CancellationToken cancellationToken)
    {
        var assignment = await assignmentRepository.GetByIdAsync(new TenantRoleAssignmentId(request.AssignmentId), cancellationToken);
        if (assignment is null)
            return Result.Failure(TenantIamErrors.RoleAssignmentNotFound(request.AssignmentId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, assignment.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        try
        {
            assignment.Revoke(clock.UtcNow, actorResult.Value, request.Reason);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
