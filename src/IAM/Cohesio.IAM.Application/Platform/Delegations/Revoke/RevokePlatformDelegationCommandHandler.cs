using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Delegations.Revoke;

public sealed class RevokePlatformDelegationCommandHandler(
    IPlatformAuthorizationDelegationRepository delegationRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RevokePlatformDelegationCommand>
{
    public async Task<Result> Handle(RevokePlatformDelegationCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var delegation = await delegationRepository.GetByIdAsync(
            new PlatformAuthorizationDelegationId(request.DelegationId),
            cancellationToken);

        if (delegation is null)
            return Result.Failure(PlatformIamErrors.DelegationNotFound(request.DelegationId));

        try
        {
            PlatformOperatorId? revokedByOperatorId = request.RevokedByOperatorId.HasValue
                ? new PlatformOperatorId(request.RevokedByOperatorId.Value)
                : null;

            delegation.Revoke(clock.UtcNow, actorResult.Value, revokedByOperatorId, request.Reason);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
