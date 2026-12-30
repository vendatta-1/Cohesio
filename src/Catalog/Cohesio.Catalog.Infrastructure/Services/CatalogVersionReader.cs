using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Catalog.Infrastructure.Services;

/// <summary>Cross-module implementation of <see cref="ICatalogVersionReader"/> backed by <see cref="CatalogDbContext"/>.</summary>
public sealed class CatalogVersionReader(CatalogDbContext db) : ICatalogVersionReader
{
    /// <inheritdoc />
    public Task<bool> IsPublishedVersionAsync(Guid academyId, Guid courseId, Guid courseVersionId, CancellationToken cancellationToken = default) =>
        db.CourseVersions.AsNoTracking().AnyAsync(
            x => x.AcademyId == academyId && x.CourseId == courseId && x.Id == courseVersionId && x.Status == CourseVersionStatus.Published,
            cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetLessonIdsForVersionAsync(Guid academyId, Guid courseVersionId, CancellationToken cancellationToken = default)
    {
        var sectionOrder = await db.CurriculumSections.AsNoTracking()
            .Where(s => s.AcademyId == academyId && s.CourseVersionId == courseVersionId)
            .OrderBy(s => s.SortOrder)
            .Select(s => new { s.Id, s.SortOrder })
            .ToListAsync(cancellationToken);

        var orderLookup = sectionOrder.ToDictionary(x => x.Id, x => x.SortOrder);
        var lessons = await db.CurriculumLessons.AsNoTracking()
            .Where(l => l.AcademyId == academyId && l.CourseVersionId == courseVersionId)
            .Select(l => new { l.Id, l.SectionId, l.SortOrder })
            .ToListAsync(cancellationToken);

        return lessons
            .OrderBy(l => orderLookup.GetValueOrDefault(l.SectionId, int.MaxValue))
            .ThenBy(l => l.SortOrder)
            .Select(l => l.Id)
            .ToList();
    }
}
