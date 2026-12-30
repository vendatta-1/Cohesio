using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Offerings.Infrastructure.Services;

/// <summary>Cross-module implementation of <see cref="IOfferingCohortReader"/> backed by <see cref="OfferingsDbContext"/>.</summary>
public sealed class OfferingCohortReader(OfferingsDbContext db) : IOfferingCohortReader
{
    /// <inheritdoc />
    public async Task<EnrollableCohortSnapshot?> GetCohortAsync(Guid academyId, Guid cohortId, CancellationToken cancellationToken = default)
    {
        var cohort = await db.Cohorts.AsNoTracking().SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == cohortId, cancellationToken);
        if (cohort is null)
            return null;

        var offering = await db.CourseOfferings.AsNoTracking().SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == cohort.CourseOfferingId, cancellationToken);
        if (offering is null)
            return null;

        var isOpen = cohort.Status == OfferingStatus.Published && offering.Status == OfferingStatus.Published;
        return new EnrollableCohortSnapshot(
            cohort.Id,
            offering.Id,
            offering.AcademyId,
            offering.BranchId,
            offering.CourseId,
            offering.CourseVersionId,
            cohort.CapacityLimit ?? offering.CapacityLimit,
            isOpen);
    }
}
