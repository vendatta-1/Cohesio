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

namespace Cohesio.IAM.Application.Platform.Operators.Reactivate;

public sealed class ReactivatePlatformOperatorCommandHandler(
    IPlatformOperatorRepository operatorRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<ReactivatePlatformOperatorCommand>
{
    public async Task<Result> Handle(ReactivatePlatformOperatorCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var platformOperator = await operatorRepository.GetByIdAsync(new PlatformOperatorId(request.OperatorId), cancellationToken);
        if (platformOperator is null)
            return Result.Failure(PlatformIamErrors.OperatorNotFound(request.OperatorId));

        try
        {
            platformOperator.Reactivate(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
