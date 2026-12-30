using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;

namespace Cohesio.Offerings.Application.Tests;

/// <summary>Stub catalog reader returning a single published version for Offerings Application tests.</summary>
public sealed class StubCatalogVersionReader(Guid publishedVersionId) : ICatalogVersionReader
{
    public Task<bool> IsPublishedVersionAsync(Guid academyId, Guid courseId, Guid courseVersionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(courseVersionId == publishedVersionId);

    public Task<IReadOnlyList<Guid>> GetLessonIdsForVersionAsync(Guid academyId, Guid courseVersionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>([]);
}
