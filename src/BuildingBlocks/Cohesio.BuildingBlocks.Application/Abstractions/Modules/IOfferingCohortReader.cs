using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Read-only cross-module contract implemented by Course Offerings so Learning/Enrollment
/// can validate cohort status, capacity ceiling, and pinned CourseVersionId without cross-module joins.
/// </summary>
public interface IOfferingCohortReader
{
    /// <summary>Returns an <see cref="EnrollableCohortSnapshot"/> if the cohort exists in <paramref name="academyId"/>, else <c>null</c>.</summary>
    Task<EnrollableCohortSnapshot?> GetCohortAsync(
        Guid academyId,
        Guid cohortId,
        CancellationToken cancellationToken = default);
}
