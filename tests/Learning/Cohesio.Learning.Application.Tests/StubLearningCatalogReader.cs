using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;

namespace Cohesio.Learning.Application.Tests;

/// <summary>Stub catalog reader returning a fixed ordered lesson list for Learning Application tests.</summary>
public sealed class StubLearningCatalogReader(IReadOnlyList<Guid> lessonIds) : ICatalogVersionReader
{
    public Task<bool> IsPublishedVersionAsync(Guid academyId, Guid courseId, Guid courseVersionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task<IReadOnlyList<Guid>> GetLessonIdsForVersionAsync(Guid academyId, Guid courseVersionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(lessonIds);
}
