using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Errors;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Handles <see cref="PublishCourseOfferingCommand"/>.</summary>
public sealed class PublishCourseOfferingCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<PublishCourseOfferingCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PublishCourseOfferingCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(OfferingsErrors.ActorRequired());

        var offering = await offeringsRepository.GetOfferingByIdAsync(request.AcademyId, request.OfferingId, cancellationToken);
        if (offering is null)
            return Result.Failure(OfferingsErrors.OfferingNotFound(request.OfferingId));

        if (offering.Status != OfferingStatus.Draft)
            return Result.Failure(OfferingsErrors.OfferingAlreadyPublished());

        offering.Publish(clock.UtcNow, currentActor.Actor);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
