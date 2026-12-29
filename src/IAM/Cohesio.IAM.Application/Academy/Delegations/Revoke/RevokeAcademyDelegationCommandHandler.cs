using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Delegations;

namespace Cohesio.IAM.Application.Academy.Delegations.Revoke;

/// <summary>Handles <see cref="RevokeAcademyDelegationCommand"/> inside the verified Academy boundary.</summary>
public sealed class RevokeAcademyDelegationCommandHandler(
    IAcademyAuthorizationDelegationRepository delegationRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RevokeAcademyDelegationCommand>
{
    /// <summary>Revokes the Academy delegation so it cannot authorize future role assignments.</summary>
    public async Task<Result> Handle(RevokeAcademyDelegationCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var delegation = await delegationRepository.GetByIdAsync(
            new AcademyAuthorizationDelegationId(request.DelegationId),
            cancellationToken);

        if (delegation is null || delegation.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.DelegationNotFound(request.DelegationId));

        try
        {
            delegation.Revoke(clock.UtcNow, actorResult.Value, request.Reason);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
