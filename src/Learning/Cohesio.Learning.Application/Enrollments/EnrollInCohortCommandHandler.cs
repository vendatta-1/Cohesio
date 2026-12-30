using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Errors;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Handles <see cref="EnrollInCohortCommand"/> verifying Cohort openness, duplicate enrollment, and capacity ceiling.</summary>
public sealed class EnrollInCohortCommandHandler(
    ILearningRepository learningRepository,
    ILearningUnitOfWork unitOfWork,
    IOfferingCohortReader cohortReader,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<EnrollInCohortCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(EnrollInCohortCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(LearningErrors.ActorRequired());

        if (actor.ContextId is { } actorAcademyId && actorAcademyId != request.AcademyId)
            return Result.Failure<Guid>(LearningErrors.WrongAcademyContext());

        var cohort = await cohortReader.GetCohortAsync(request.AcademyId, request.CohortId, cancellationToken);
        if (cohort is null)
            return Result.Failure<Guid>(LearningErrors.CohortNotFound(request.CohortId));

        if (!cohort.IsOpenForEnrollment)
            return Result.Failure<Guid>(LearningErrors.CohortNotOpenForEnrollment(request.CohortId));

        if (await learningRepository.HasActiveEnrollmentAsync(request.AcademyId, request.CohortId, actor.ActorId, cancellationToken))
            return Result.Failure<Guid>(LearningErrors.AlreadyEnrolled());

        if (cohort.CapacityLimit is { } capacity)
        {
            var currentCount = await learningRepository.CountActiveEnrollmentsAsync(request.AcademyId, request.CohortId, cancellationToken);
            if (currentCount >= capacity)
                return Result.Failure<Guid>(LearningErrors.CohortAtCapacity(capacity));
        }

        var enrollment = Enrollment.Create(
            Guid.NewGuid(),
            request.AcademyId,
            cohort.BranchId,
            actor.ActorId,
            request.PersonId,
            cohort.CourseOfferingId,
            cohort.CohortId,
            cohort.CourseId,
            cohort.CourseVersionId,
            clock.UtcNow,
            actor);

        await learningRepository.AddEnrollmentAsync(enrollment, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(enrollment.Id);
    }
}
