using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Dtos;
using Cohesio.Catalog.Application.Errors;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Handles <see cref="GetCourseVersionCurriculumQuery"/>.</summary>
public sealed class GetCourseVersionCurriculumQueryHandler(ICatalogRepository catalogRepository)
    : IQueryHandler<GetCourseVersionCurriculumQuery, CourseVersionCurriculumDto>
{
    /// <inheritdoc />
    public async Task<Result<CourseVersionCurriculumDto>> Handle(
        GetCourseVersionCurriculumQuery request,
        CancellationToken cancellationToken)
    {
        var version = await catalogRepository.GetVersionByIdAsync(
            request.AcademyId,
            request.CourseId,
            request.VersionId,
            cancellationToken);

        if (version is null)
            return Result.Failure<CourseVersionCurriculumDto>(CatalogErrors.VersionNotFound(request.VersionId));

        var outcomes = await catalogRepository.ListLearningOutcomesAsync(version.Id, cancellationToken);
        var sections = await catalogRepository.ListSectionsAsync(version.Id, cancellationToken);
        var lessons = await catalogRepository.ListLessonsAsync(version.Id, cancellationToken);
        var lessonIds = lessons.Select(l => l.Id).ToList();
        var blocks = lessonIds.Count > 0
            ? await catalogRepository.ListContentBlocksByLessonIdsAsync(lessonIds, cancellationToken)
            : [];

        var blocksByLesson = blocks
            .GroupBy(b => b.LessonId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<ContentBlockDto>)g.OrderBy(x => x.SortOrder).Select(ContentBlockDto.FromEntity).ToList());

        var lessonsBySection = lessons
            .GroupBy(l => l.SectionId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<CurriculumLessonDto>)g.OrderBy(x => x.SortOrder).Select(l => new CurriculumLessonDto(
                    l.Id,
                    l.Title,
                    l.Summary,
                    l.EstimatedDurationMinutes,
                    l.IsPreviewable,
                    l.SortOrder,
                    blocksByLesson.TryGetValue(l.Id, out var lessonBlocks) ? lessonBlocks : [])).ToList());

        IReadOnlyList<CurriculumSectionDto> sectionDtos = sections
            .OrderBy(s => s.SortOrder)
            .Select(s => new CurriculumSectionDto(
                s.Id,
                s.Title,
                s.Summary,
                s.SortOrder,
                lessonsBySection.TryGetValue(s.Id, out var sectionLessons) ? sectionLessons : []))
            .ToList();

        return Result.Success(new CourseVersionCurriculumDto(
            request.CourseId,
            version.Id,
            version.VersionNumber,
            version.Status,
            version.ChangeSummary,
            outcomes.OrderBy(o => o.SortOrder).Select(o => o.Statement).ToList(),
            sectionDtos));
    }
}
