using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Read-only cross-module contract implemented by Catalog &amp; Curriculum so Course Offerings and Learning
/// can validate published CourseVersion integrity and lesson inventories without referencing Catalog internals.
/// </summary>
public interface ICatalogVersionReader
{
    /// <summary>Returns <c>true</c> if <paramref name="courseVersionId"/> belongs to <paramref name="courseId"/> in <paramref name="academyId"/> and is <c>Published</c>.</summary>
    Task<bool> IsPublishedVersionAsync(
        Guid academyId,
        Guid courseId,
        Guid courseVersionId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the ordered list of Lesson IDs belonging to a published CourseVersion.</summary>
    Task<IReadOnlyList<Guid>> GetLessonIdsForVersionAsync(
        Guid academyId,
        Guid courseVersionId,
        CancellationToken cancellationToken = default);
}
