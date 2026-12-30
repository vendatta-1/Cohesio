using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;

namespace Cohesio.Learning.Application.Tests;

/// <summary>Stub cohort reader returning a configurable <see cref="EnrollableCohortSnapshot"/> for Learning Application tests.</summary>
public sealed class StubOfferingCohortReader(EnrollableCohortSnapshot snapshot) : IOfferingCohortReader
{
    public Task<EnrollableCohortSnapshot?> GetCohortAsync(Guid academyId, Guid cohortId, CancellationToken cancellationToken = default) =>
        Task.FromResult<EnrollableCohortSnapshot?>(cohortId == snapshot.CohortId && academyId == snapshot.AcademyId ? snapshot : null);
}
