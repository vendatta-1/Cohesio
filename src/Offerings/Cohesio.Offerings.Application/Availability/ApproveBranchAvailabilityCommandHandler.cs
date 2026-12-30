using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Errors;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Handles <see cref="ApproveBranchAvailabilityCommand"/>.</summary>
public sealed class ApproveBranchAvailabilityCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<ApproveBranchAvailabilityCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ApproveBranchAvailabilityCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(OfferingsErrors.ActorRequired());

        var availability = await offeringsRepository.GetAvailabilityByIdAsync(request.AcademyId, request.AvailabilityId, cancellationToken);
        if (availability is null)
            return Result.Failure(OfferingsErrors.AvailabilityNotFound(request.AvailabilityId));

        availability.Approve(request.Notes, clock.UtcNow, currentActor.Actor);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
