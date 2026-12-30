using System;
using System.Linq;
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

/// <summary>Handles <see cref="PublishPlanVersionCommand"/>.</summary>
public sealed class PublishPlanVersionCommandHandler(
    IBillingRepository repository,
    IBillingUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<PublishPlanVersionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(PublishPlanVersionCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(BillingErrors.ActorRequired());

        if (!await repository.PlanExistsAsync(request.PlanId, cancellationToken))
            return Result.Failure<Guid>(BillingErrors.PlanNotFound(request.PlanId));

        var now = clock.UtcNow;
        var existing = await repository.ListPlanVersionsAsync(request.PlanId, cancellationToken);
        foreach (var v in existing.Where(x => x.IsCurrent))
            v.Supersede(now, actor);

        var nextNum = existing.Count == 0 ? 1 : existing.Max(v => v.VersionNumber) + 1;
        var version = PlanVersion.Create(Guid.NewGuid(), request.PlanId, nextNum, request.Price, request.Currency, request.BillingInterval, request.MaxAcademies, request.MaxBranchesPerAcademy, request.MaxUsers, now, actor);
        await repository.AddPlanVersionAsync(version, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(version.Id);
    }
}
