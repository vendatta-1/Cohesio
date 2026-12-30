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

/// <summary>Handles <see cref="PublishCohortCommand"/>.</summary>
public sealed class PublishCohortCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<PublishCohortCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PublishCohortCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(OfferingsErrors.ActorRequired());

        var cohort = await offeringsRepository.GetCohortByIdAsync(request.AcademyId, request.CohortId, cancellationToken);
        if (cohort is null)
            return Result.Failure(OfferingsErrors.CohortNotFound(request.CohortId));

        if (cohort.Status != OfferingStatus.Draft)
            return Result.Failure(OfferingsErrors.CohortAlreadyPublished());

        cohort.Publish(clock.UtcNow, currentActor.Actor);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
