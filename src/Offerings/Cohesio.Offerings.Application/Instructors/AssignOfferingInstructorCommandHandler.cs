using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Errors;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Instructors;

/// <summary>Handles <see cref="AssignOfferingInstructorCommand"/> verifying instructor eligibility via <see cref="IPeopleInstructorChecker"/>.</summary>
public sealed class AssignOfferingInstructorCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    IPeopleInstructorChecker instructorChecker,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<AssignOfferingInstructorCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AssignOfferingInstructorCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(OfferingsErrors.ActorRequired());

        var offering = await offeringsRepository.GetOfferingByIdAsync(request.AcademyId, request.OfferingId, cancellationToken);
        if (offering is null)
            return Result.Failure<Guid>(OfferingsErrors.OfferingNotFound(request.OfferingId));

        if (!await instructorChecker.HasActiveInstructorProfileAsync(request.AcademyId, request.InstructorPersonId, cancellationToken))
            return Result.Failure<Guid>(OfferingsErrors.InstructorNotActive(request.InstructorPersonId));

        if (await offeringsRepository.InstructorAlreadyAssignedAsync(offering.Id, request.InstructorPersonId, cancellationToken))
            return Result.Failure<Guid>(OfferingsErrors.InstructorAlreadyAssigned());

        var assignment = OfferingInstructorAssignment.Assign(
            Guid.NewGuid(),
            request.AcademyId,
            offering.Id,
            request.InstructorPersonId,
            request.RoleLabel,
            clock.UtcNow,
            currentActor.Actor);

        await offeringsRepository.AddInstructorAssignmentAsync(assignment, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(assignment.Id);
    }
}
