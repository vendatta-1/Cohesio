using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Operators.Suspend;

/// <summary>
/// Handles <see cref="SuspendPlatformOperatorCommand"/> by suspending the target Platform Operator
/// and immediately revoking all active access tokens for that actor in the distributed revocation store.
/// </summary>
public sealed class SuspendPlatformOperatorCommandHandler(
    IPlatformOperatorRepository operatorRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock,
    ITokenRevocationStore? tokenRevocationStore = null) : ICommandHandler<SuspendPlatformOperatorCommand>
{
    private static readonly TimeSpan RevocationWindow = TimeSpan.FromHours(1);

    /// <summary>Suspends the Platform Operator, commits the transition, and revokes all active access tokens.</summary>
    public async Task<Result> Handle(SuspendPlatformOperatorCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var platformOperator = await operatorRepository.GetByIdAsync(new PlatformOperatorId(request.OperatorId), cancellationToken);
        if (platformOperator is null)
            return Result.Failure(PlatformIamErrors.OperatorNotFound(request.OperatorId));

        try
        {
            var now = clock.UtcNow;
            platformOperator.Suspend(now, actorResult.Value);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsSuccess && tokenRevocationStore is not null)
            {
                await tokenRevocationStore.RevokeAllForActorAsync(
                    IdentityContext.Platform,
                    platformOperator.Id.Value,
                    now,
                    RevocationWindow,
                    cancellationToken);
            }

            return saveResult;
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
