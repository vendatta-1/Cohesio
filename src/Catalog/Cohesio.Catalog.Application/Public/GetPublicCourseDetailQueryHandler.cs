using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Dtos;
using Cohesio.Catalog.Application.Errors;

namespace Cohesio.Catalog.Application.Public;

/// <summary>Handles <see cref="GetPublicCourseDetailQuery"/>.</summary>
public sealed class GetPublicCourseDetailQueryHandler(ICatalogRepository catalogRepository)
    : IQueryHandler<GetPublicCourseDetailQuery, PublicCourseDetailDto>
{
    /// <inheritdoc />
    public async Task<Result<PublicCourseDetailDto>> Handle(GetPublicCourseDetailQuery request, CancellationToken cancellationToken)
    {
        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var course = await catalogRepository.GetPublishedPublicCourseBySlugAsync(request.AcademyId, normalizedSlug, cancellationToken);
        if (course is null || course.ActivePublishedVersionId is not { } versionId)
            return Result.Failure<PublicCourseDetailDto>(CatalogErrors.PublicCourseNotFound(normalizedSlug));

        var outcomes = await catalogRepository.ListLearningOutcomesAsync(versionId, cancellationToken);
        var sections = await catalogRepository.ListSectionsAsync(versionId, cancellationToken);
        var lessons = await catalogRepository.ListLessonsAsync(versionId, cancellationToken);
        var previewableLessonIds = lessons.Where(l => l.IsPreviewable).Select(l => l.Id).ToList();
        var blocks = previewableLessonIds.Count > 0
            ? await catalogRepository.ListContentBlocksByLessonIdsAsync(previewableLessonIds, cancellationToken)
            : [];

        var blocksByLesson = blocks.GroupBy(b => b.LessonId).ToDictionary(g => g.Key, g => g.OrderBy(x => x.SortOrder).Select(ContentBlockDto.FromEntity).ToList());
        var lessonsBySection = lessons.GroupBy(l => l.SectionId).ToDictionary(
            g => g.Key,
            g => (IReadOnlyList<CurriculumLessonDto>)g.OrderBy(x => x.SortOrder).Select(l => new CurriculumLessonDto(
                l.Id,
                l.Title,
                l.Summary,
                l.EstimatedDurationMinutes,
                l.IsPreviewable,
                l.SortOrder,
                blocksByLesson.TryGetValue(l.Id, out var lessonBlocks) ? lessonBlocks : [])).ToList());

        IReadOnlyList<CurriculumSectionDto> sectionDtos = sections.OrderBy(s => s.SortOrder).Select(s => new CurriculumSectionDto(
            s.Id,
            s.Title,
            s.Summary,
            s.SortOrder,
            lessonsBySection.TryGetValue(s.Id, out var sectionLessons) ? sectionLessons : [])).ToList();

        return Result.Success(new PublicCourseDetailDto(
            CourseDto.FromEntity(course),
            course.Description,
            outcomes.OrderBy(o => o.SortOrder).Select(o => o.Statement).ToList(),
            sectionDtos));
    }
}
