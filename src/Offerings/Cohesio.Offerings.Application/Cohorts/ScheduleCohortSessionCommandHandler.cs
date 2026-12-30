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

/// <summary>Handles <see cref="ScheduleCohortSessionCommand"/>.</summary>
public sealed class ScheduleCohortSessionCommandHandler(
    IOfferingsRepository offeringsRepository,
    IOfferingsUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<ScheduleCohortSessionCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(ScheduleCohortSessionCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(OfferingsErrors.ActorRequired());

        var cohort = await offeringsRepository.GetCohortByIdAsync(request.AcademyId, request.CohortId, cancellationToken);
        if (cohort is null)
            return Result.Failure<Guid>(OfferingsErrors.CohortNotFound(request.CohortId));

        var session = ScheduledSession.Create(
            Guid.NewGuid(),
            request.AcademyId,
            cohort.Id,
            request.Title,
            request.StartsAtUtc,
            request.EndsAtUtc,
            request.MeetingUrl,
            request.LocationLabel,
            clock.UtcNow,
            currentActor.Actor);

        await offeringsRepository.AddSessionAsync(session, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(session.Id);
    }
}
