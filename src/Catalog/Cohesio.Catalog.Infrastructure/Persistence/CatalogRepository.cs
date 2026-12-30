using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Catalog.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="ICatalogRepository"/>.</summary>
public sealed class CatalogRepository(CatalogDbContext db) : ICatalogRepository
{
    public Task<bool> CategorySlugExistsAsync(Guid academyId, string slug, CancellationToken ct = default) =>
        db.CourseCategories.AnyAsync(x => x.AcademyId == academyId && x.Slug == slug, ct);

    public async Task<IReadOnlyList<CourseCategory>> ListCategoriesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.CourseCategories.AsNoTracking().Where(x => x.AcademyId == academyId && x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(ct);

    public Task AddCategoryAsync(CourseCategory category, CancellationToken ct = default) =>
        db.CourseCategories.AddAsync(category, ct).AsTask();

    public Task<bool> CourseSlugExistsAsync(Guid academyId, string slug, CancellationToken ct = default) =>
        db.Courses.AnyAsync(x => x.AcademyId == academyId && x.Slug == slug, ct);

    public Task<Course?> GetCourseByIdAsync(Guid academyId, Guid courseId, CancellationToken ct = default) =>
        db.Courses.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == courseId, ct);

    public Task<Course?> GetPublishedPublicCourseBySlugAsync(Guid academyId, string slug, CancellationToken ct = default) =>
        db.Courses.AsNoTracking().SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Slug == slug && x.Status == CourseStatus.Published && x.Visibility == CourseVisibility.Public, ct);

    public async Task<IReadOnlyList<Course>> ListCoursesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.Courses.AsNoTracking().Where(x => x.AcademyId == academyId).OrderBy(x => x.Title).ToListAsync(ct);

    public async Task<IReadOnlyList<Course>> ListPublicCoursesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.Courses.AsNoTracking().Where(x => x.AcademyId == academyId && x.Status == CourseStatus.Published && x.Visibility == CourseVisibility.Public).OrderBy(x => x.Title).ToListAsync(ct);

    public Task AddCourseAsync(Course course, CancellationToken ct = default) =>
        db.Courses.AddAsync(course, ct).AsTask();

    public Task<CourseVersion?> GetVersionByIdAsync(Guid academyId, Guid courseId, Guid versionId, CancellationToken ct = default) =>
        db.CourseVersions.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.CourseId == courseId && x.Id == versionId, ct);

    public async Task<IReadOnlyList<CourseVersion>> ListVersionsByCourseAsync(Guid academyId, Guid courseId, CancellationToken ct = default) =>
        await db.CourseVersions.AsNoTracking().Where(x => x.AcademyId == academyId && x.CourseId == courseId).OrderByDescending(x => x.VersionNumber).ToListAsync(ct);

    public async Task<int> GetMaxVersionNumberAsync(Guid courseId, CancellationToken ct = default) =>
        await db.CourseVersions.Where(x => x.CourseId == courseId).Select(x => (int?)x.VersionNumber).MaxAsync(ct) ?? 0;

    public Task AddVersionAsync(CourseVersion version, CancellationToken ct = default) =>
        db.CourseVersions.AddAsync(version, ct).AsTask();

    public async Task<IReadOnlyList<LearningOutcome>> ListLearningOutcomesAsync(Guid versionId, CancellationToken ct = default) =>
        await db.LearningOutcomes.AsNoTracking().Where(x => x.CourseVersionId == versionId).OrderBy(x => x.SortOrder).ToListAsync(ct);

    public async Task<IReadOnlyList<CurriculumSection>> ListSectionsAsync(Guid versionId, CancellationToken ct = default) =>
        await db.CurriculumSections.AsNoTracking().Where(x => x.CourseVersionId == versionId).OrderBy(x => x.SortOrder).ToListAsync(ct);

    public async Task<IReadOnlyList<CurriculumLesson>> ListLessonsAsync(Guid versionId, CancellationToken ct = default) =>
        await db.CurriculumLessons.AsNoTracking().Where(x => x.CourseVersionId == versionId).OrderBy(x => x.SortOrder).ToListAsync(ct);

    public async Task<IReadOnlyList<ContentBlock>> ListContentBlocksByLessonIdsAsync(IReadOnlyCollection<Guid> lessonIds, CancellationToken ct = default) =>
        await db.ContentBlocks.AsNoTracking().Where(x => lessonIds.Contains(x.LessonId)).OrderBy(x => x.SortOrder).ToListAsync(ct);

    public async Task ReplaceDraftCurriculumAsync(
        Guid versionId,
        IReadOnlyList<LearningOutcome> outcomes,
        IReadOnlyList<CurriculumSection> sections,
        IReadOnlyList<CurriculumLesson> lessons,
        IReadOnlyList<ContentBlock> blocks,
        CancellationToken ct = default)
    {
        var oldOutcomes = await db.LearningOutcomes.Where(x => x.CourseVersionId == versionId).ToListAsync(ct);
        var oldLessons = await db.CurriculumLessons.Where(x => x.CourseVersionId == versionId).ToListAsync(ct);
        var oldLessonIds = oldLessons.Select(x => x.Id).ToList();
        var oldBlocks = oldLessonIds.Count > 0
            ? await db.ContentBlocks.Where(x => oldLessonIds.Contains(x.LessonId)).ToListAsync(ct)
            : [];
        var oldSections = await db.CurriculumSections.Where(x => x.CourseVersionId == versionId).ToListAsync(ct);

        db.ContentBlocks.RemoveRange(oldBlocks);
        db.CurriculumLessons.RemoveRange(oldLessons);
        db.CurriculumSections.RemoveRange(oldSections);
        db.LearningOutcomes.RemoveRange(oldOutcomes);

        if (outcomes.Count > 0) await db.LearningOutcomes.AddRangeAsync(outcomes, ct);
        if (sections.Count > 0) await db.CurriculumSections.AddRangeAsync(sections, ct);
        if (lessons.Count > 0) await db.CurriculumLessons.AddRangeAsync(lessons, ct);
        if (blocks.Count > 0) await db.ContentBlocks.AddRangeAsync(blocks, ct);
    }
}
