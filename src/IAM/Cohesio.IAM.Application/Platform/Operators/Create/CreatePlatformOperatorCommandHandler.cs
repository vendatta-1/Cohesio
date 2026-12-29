using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Operators.Create;

public sealed class CreatePlatformOperatorCommandHandler(
    IPlatformOperatorRepository operatorRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreatePlatformOperatorCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreatePlatformOperatorCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var identityUserId = new PlatformIdentityUserId(request.IdentityUserId);
        if (await operatorRepository.ExistsByIdentityUserIdAsync(identityUserId, cancellationToken))
            return Result.Failure<Guid>(PlatformIamErrors.OperatorAlreadyExists(request.IdentityUserId));

        try
        {
            var operatorId = PlatformOperatorId.New();
            var platformOperator = PlatformOperator.Create(
                operatorId,
                identityUserId,
                request.DisplayName,
                clock.UtcNow,
                actorResult.Value);

            await operatorRepository.AddAsync(platformOperator, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(operatorId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
