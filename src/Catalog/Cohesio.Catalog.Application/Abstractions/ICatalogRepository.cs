using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Abstractions;

/// <summary>Persistence repository contract for the Academy-scoped Catalog &amp; Curriculum module.</summary>
public interface ICatalogRepository
{
    Task<bool> CategorySlugExistsAsync(Guid academyId, string slug, CancellationToken ct = default);
    Task<IReadOnlyList<CourseCategory>> ListCategoriesAsync(Guid academyId, CancellationToken ct = default);
    Task AddCategoryAsync(CourseCategory category, CancellationToken ct = default);

    Task<bool> CourseSlugExistsAsync(Guid academyId, string slug, CancellationToken ct = default);
    Task<Course?> GetCourseByIdAsync(Guid academyId, Guid courseId, CancellationToken ct = default);
    Task<Course?> GetPublishedPublicCourseBySlugAsync(Guid academyId, string slug, CancellationToken ct = default);
    Task<IReadOnlyList<Course>> ListCoursesAsync(Guid academyId, CancellationToken ct = default);
    Task<IReadOnlyList<Course>> ListPublicCoursesAsync(Guid academyId, CancellationToken ct = default);
    Task AddCourseAsync(Course course, CancellationToken ct = default);

    Task<CourseVersion?> GetVersionByIdAsync(Guid academyId, Guid courseId, Guid versionId, CancellationToken ct = default);
    Task<IReadOnlyList<CourseVersion>> ListVersionsByCourseAsync(Guid academyId, Guid courseId, CancellationToken ct = default);
    Task<int> GetMaxVersionNumberAsync(Guid courseId, CancellationToken ct = default);
    Task AddVersionAsync(CourseVersion version, CancellationToken ct = default);

    Task<IReadOnlyList<LearningOutcome>> ListLearningOutcomesAsync(Guid versionId, CancellationToken ct = default);
    Task<IReadOnlyList<CurriculumSection>> ListSectionsAsync(Guid versionId, CancellationToken ct = default);
    Task<IReadOnlyList<CurriculumLesson>> ListLessonsAsync(Guid versionId, CancellationToken ct = default);
    Task<IReadOnlyList<ContentBlock>> ListContentBlocksByLessonIdsAsync(IReadOnlyCollection<Guid> lessonIds, CancellationToken ct = default);

    Task ReplaceDraftCurriculumAsync(
        Guid versionId,
        IReadOnlyList<LearningOutcome> outcomes,
        IReadOnlyList<CurriculumSection> sections,
        IReadOnlyList<CurriculumLesson> lessons,
        IReadOnlyList<ContentBlock> blocks,
        CancellationToken ct = default);
}
