using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Dtos;
using Cohesio.Learning.Application.Errors;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Progress;

/// <summary>Handles <see cref="UpdateLessonProgressCommand"/>, validating lesson membership against the pinned CourseVersion and auto-completing the enrollment at 100%.</summary>
public sealed class UpdateLessonProgressCommandHandler(
    ILearningRepository learningRepository,
    ILearningUnitOfWork unitOfWork,
    ICatalogVersionReader catalogVersionReader,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<UpdateLessonProgressCommand, LessonProgressUpdateResultDto>
{
    /// <inheritdoc />
    public async Task<Result<LessonProgressUpdateResultDto>> Handle(UpdateLessonProgressCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<LessonProgressUpdateResultDto>(LearningErrors.ActorRequired());

        var enrollment = await learningRepository.GetEnrollmentByIdAsync(request.AcademyId, request.EnrollmentId, cancellationToken);
        if (enrollment is null)
            return Result.Failure<LessonProgressUpdateResultDto>(LearningErrors.EnrollmentNotFound(request.EnrollmentId));

        if (enrollment.AcademyAccountId != actor.ActorId)
            return Result.Failure<LessonProgressUpdateResultDto>(LearningErrors.EnrollmentAccessDenied());

        if (enrollment.Status == EnrollmentStatus.Withdrawn)
            return Result.Failure<LessonProgressUpdateResultDto>(LearningErrors.EnrollmentWithdrawn());

        var versionLessonIds = await catalogVersionReader.GetLessonIdsForVersionAsync(request.AcademyId, enrollment.CourseVersionId, cancellationToken);
        if (!versionLessonIds.Contains(request.LessonId))
            return Result.Failure<LessonProgressUpdateResultDto>(LearningErrors.LessonNotInCourseVersion(request.LessonId));

        var now = clock.UtcNow;

        var existing = await learningRepository.GetLessonProgressAsync(enrollment.Id, request.LessonId, cancellationToken);
        if (existing is null)
        {
            existing = LessonProgress.Create(Guid.NewGuid(), request.AcademyId, enrollment.Id, request.LessonId, request.Status, request.LastPositionSeconds, now, actor);
            await learningRepository.AddLessonProgressAsync(existing, cancellationToken);
        }
        else
        {
            existing.Update(request.Status, request.LastPositionSeconds, now, actor);
        }

        var allRows = await learningRepository.ListLessonProgressByEnrollmentAsync(enrollment.Id, cancellationToken);
        var completedIds = allRows
            .Where(r => r.LessonId != request.LessonId && r.Status == LessonProgressStatus.Completed)
            .Select(r => r.LessonId)
            .ToHashSet();

        if (request.Status == LessonProgressStatus.Completed)
            completedIds.Add(request.LessonId);

        var completedCount = versionLessonIds.Count(id => completedIds.Contains(id));
        enrollment.RecalculateProgress(completedCount, versionLessonIds.Count, now, actor);

        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (save.IsFailure)
            return Result.Failure<LessonProgressUpdateResultDto>(save.Error);

        return Result.Success(new LessonProgressUpdateResultDto(
            enrollment.Id,
            request.LessonId,
            existing.Status,
            enrollment.Status,
            enrollment.ProgressPercentage));
    }
}
