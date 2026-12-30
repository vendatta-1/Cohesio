using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Errors;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Handles <see cref="RequestBranchAvailabilityCommand"/> verifying branch ownership via <see cref="IAcademyBranchValidator"/>.</summary>
public sealed class RequestBranchAvailabilityCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    IAcademyBranchValidator branchValidator,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<RequestBranchAvailabilityCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(RequestBranchAvailabilityCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(OfferingsErrors.ActorRequired());

        if (!await branchValidator.BranchBelongsToAcademyAsync(request.AcademyId, request.BranchId, cancellationToken))
            return Result.Failure<Guid>(OfferingsErrors.InvalidBranch(request.BranchId));

        var existing = await offeringsRepository.GetAvailabilityByBranchAndCourseAsync(request.AcademyId, request.BranchId, request.CourseId, cancellationToken);
        if (existing is not null)
            return Result.Failure<Guid>(OfferingsErrors.AvailabilityAlreadyExists());

        var availability = BranchCourseAvailability.Request(
            Guid.NewGuid(),
            request.AcademyId,
            request.BranchId,
            request.CourseId,
            request.Notes,
            request.AutoApprove,
            clock.UtcNow,
            currentActor.Actor);

        await offeringsRepository.AddAvailabilityAsync(availability, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(availability.Id);
    }
}
