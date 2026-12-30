using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Errors;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Handles <see cref="CreateCourseOfferingCommand"/> verifying branch ownership, branch availability approval, and published version immutability.</summary>
public sealed class CreateCourseOfferingCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    IAcademyBranchValidator branchValidator,
    ICatalogVersionReader catalogVersionReader,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<CreateCourseOfferingCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateCourseOfferingCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(OfferingsErrors.ActorRequired());

        if (!await branchValidator.BranchBelongsToAcademyAsync(request.AcademyId, request.BranchId, cancellationToken))
            return Result.Failure<Guid>(OfferingsErrors.InvalidBranch(request.BranchId));

        if (!await offeringsRepository.IsBranchApprovedForCourseAsync(request.AcademyId, request.BranchId, request.CourseId, cancellationToken))
            return Result.Failure<Guid>(OfferingsErrors.BranchNotApprovedForCourse());

        if (!await catalogVersionReader.IsPublishedVersionAsync(request.AcademyId, request.CourseId, request.CourseVersionId, cancellationToken))
            return Result.Failure<Guid>(OfferingsErrors.CourseVersionNotPublished(request.CourseVersionId));

        var offering = CourseOffering.Create(
            Guid.NewGuid(),
            request.AcademyId,
            request.BranchId,
            request.CourseId,
            request.CourseVersionId,
            request.Title,
            request.DeliveryMode,
            request.PriceAmount,
            request.Currency ?? "USD",
            request.CapacityLimit,
            clock.UtcNow,
            currentActor.Actor);

        await offeringsRepository.AddOfferingAsync(offering, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(offering.Id);
    }
}
