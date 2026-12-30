using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Dtos;
using Cohesio.Learning.Application.Errors;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Progress;

/// <summary>Handles <see cref="GetEnrollmentProgressQuery"/>.</summary>
public sealed class GetEnrollmentProgressQueryHandler(
    ILearningRepository learningRepository,
    ICatalogVersionReader catalogVersionReader,
    ICurrentActor currentActor)
    : IQueryHandler<GetEnrollmentProgressQuery, EnrollmentProgressDto>
{
    /// <inheritdoc />
    public async Task<Result<EnrollmentProgressDto>> Handle(GetEnrollmentProgressQuery request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<EnrollmentProgressDto>(LearningErrors.ActorRequired());

        var enrollment = await learningRepository.GetEnrollmentByIdAsync(request.AcademyId, request.EnrollmentId, cancellationToken);
        if (enrollment is null)
            return Result.Failure<EnrollmentProgressDto>(LearningErrors.EnrollmentNotFound(request.EnrollmentId));

        if (enrollment.AcademyAccountId != actor.ActorId)
            return Result.Failure<EnrollmentProgressDto>(LearningErrors.EnrollmentAccessDenied());

        var versionLessonIds = await catalogVersionReader.GetLessonIdsForVersionAsync(request.AcademyId, enrollment.CourseVersionId, cancellationToken);
        var progressRows = await learningRepository.ListLessonProgressByEnrollmentAsync(enrollment.Id, cancellationToken);
        var progressMap = progressRows.ToDictionary(p => p.LessonId);

        var lessonDtos = new List<LessonProgressDto>(versionLessonIds.Count);
        var completedCount = 0;
        foreach (var lessonId in versionLessonIds)
        {
            if (progressMap.TryGetValue(lessonId, out var row))
            {
                if (row.Status == LessonProgressStatus.Completed)
                    completedCount++;
                lessonDtos.Add(LessonProgressDto.FromEntity(row));
            }
            else
            {
                lessonDtos.Add(new LessonProgressDto(lessonId, LessonProgressStatus.NotStarted, null, null));
            }
        }

        return Result.Success(new EnrollmentProgressDto(
            EnrollmentDto.FromEntity(enrollment),
            versionLessonIds.Count,
            completedCount,
            lessonDtos));
    }
}
