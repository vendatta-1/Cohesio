using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Errors;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Handles <see cref="CreateCohortCommand"/>.</summary>
public sealed class CreateCohortCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<CreateCohortCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateCohortCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(OfferingsErrors.ActorRequired());

        var offering = await offeringsRepository.GetOfferingByIdAsync(request.AcademyId, request.OfferingId, cancellationToken);
        if (offering is null)
            return Result.Failure<Guid>(OfferingsErrors.OfferingNotFound(request.OfferingId));

        var cohort = Cohort.Create(
            Guid.NewGuid(),
            request.AcademyId,
            offering.BranchId,
            offering.Id,
            request.Name,
            request.StartsAtUtc,
            request.EndsAtUtc,
            request.CapacityLimit ?? offering.CapacityLimit,
            request.TimeZone,
            clock.UtcNow,
            currentActor.Actor);

        await offeringsRepository.AddCohortAsync(cohort, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(cohort.Id);
    }
}
