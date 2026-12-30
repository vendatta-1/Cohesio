using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Errors;
using Cohesio.Billing.Domain;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Handles <see cref="CreatePlanCommand"/>.</summary>
public sealed class CreatePlanCommandHandler(
    IBillingRepository repository,
    IBillingUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreatePlanCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePlanCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(BillingErrors.ActorRequired());

        var normalizedCode = request.Code.Trim().ToLowerInvariant();
        if (await repository.PlanCodeExistsAsync(normalizedCode, cancellationToken))
            return Result.Failure<Guid>(BillingErrors.PlanCodeExists(normalizedCode));

        var now = clock.UtcNow;
        var plan = Plan.Create(Guid.NewGuid(), normalizedCode, request.Name, request.Description, now, actor);
        var version = PlanVersion.Create(Guid.NewGuid(), plan.Id, 1, request.Price, request.Currency, request.BillingInterval, request.MaxAcademies, request.MaxBranchesPerAcademy, request.MaxUsers, now, actor);

        await repository.AddPlanAsync(plan, cancellationToken);
        await repository.AddPlanVersionAsync(version, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(plan.Id);
    }
}
