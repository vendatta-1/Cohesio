using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Offerings.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="IOfferingsRepository"/>.</summary>
public sealed class OfferingsRepository(OfferingsDbContext db) : IOfferingsRepository
{
    public Task<BranchCourseAvailability?> GetAvailabilityByIdAsync(Guid academyId, Guid availabilityId, CancellationToken ct = default) =>
        db.BranchCourseAvailabilities.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == availabilityId, ct);

    public Task<BranchCourseAvailability?> GetAvailabilityByBranchAndCourseAsync(Guid academyId, Guid branchId, Guid courseId, CancellationToken ct = default) =>
        db.BranchCourseAvailabilities.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.BranchId == branchId && x.CourseId == courseId, ct);

    public Task<bool> IsBranchApprovedForCourseAsync(Guid academyId, Guid branchId, Guid courseId, CancellationToken ct = default) =>
        db.BranchCourseAvailabilities.AsNoTracking().AnyAsync(x => x.AcademyId == academyId && x.BranchId == branchId && x.CourseId == courseId && x.Status == BranchAvailabilityStatus.Approved, ct);

    public Task AddAvailabilityAsync(BranchCourseAvailability availability, CancellationToken ct = default) =>
        db.BranchCourseAvailabilities.AddAsync(availability, ct).AsTask();

    public Task<CourseOffering?> GetOfferingByIdAsync(Guid academyId, Guid offeringId, CancellationToken ct = default) =>
        db.CourseOfferings.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == offeringId, ct);

    public async Task<IReadOnlyList<CourseOffering>> ListOfferingsAsync(Guid academyId, Guid? branchId, CancellationToken ct = default)
    {
        var query = db.CourseOfferings.AsNoTracking().Where(x => x.AcademyId == academyId);
        if (branchId.HasValue)
            query = query.Where(x => x.BranchId == branchId.Value);
        return await query.OrderBy(x => x.Title).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CourseOffering>> ListPublishedOfferingsAsync(Guid academyId, CancellationToken ct = default) =>
        await db.CourseOfferings.AsNoTracking().Where(x => x.AcademyId == academyId && x.Status == OfferingStatus.Published).OrderBy(x => x.Title).ToListAsync(ct);

    public Task AddOfferingAsync(CourseOffering offering, CancellationToken ct = default) =>
        db.CourseOfferings.AddAsync(offering, ct).AsTask();

    public Task<bool> InstructorAlreadyAssignedAsync(Guid offeringId, Guid instructorPersonId, CancellationToken ct = default) =>
        db.InstructorAssignments.AnyAsync(x => x.CourseOfferingId == offeringId && x.InstructorPersonId == instructorPersonId && x.IsActive, ct);

    public Task AddInstructorAssignmentAsync(OfferingInstructorAssignment assignment, CancellationToken ct = default) =>
        db.InstructorAssignments.AddAsync(assignment, ct).AsTask();

    public Task<Cohort?> GetCohortByIdAsync(Guid academyId, Guid cohortId, CancellationToken ct = default) =>
        db.Cohorts.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == cohortId, ct);

    public async Task<IReadOnlyList<Cohort>> ListPublishedCohortsByOfferingIdsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default) =>
        await db.Cohorts.AsNoTracking().Where(x => offeringIds.Contains(x.CourseOfferingId) && x.Status == OfferingStatus.Published).OrderBy(x => x.StartsAtUtc).ToListAsync(ct);

    public Task AddCohortAsync(Cohort cohort, CancellationToken ct = default) =>
        db.Cohorts.AddAsync(cohort, ct).AsTask();

    public Task AddSessionAsync(ScheduledSession session, CancellationToken ct = default) =>
        db.ScheduledSessions.AddAsync(session, ct).AsTask();

    public async Task<IReadOnlyList<BranchCourseAvailability>> ListAvailabilitiesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.BranchCourseAvailabilities.AsNoTracking().Where(x => x.AcademyId == academyId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<Cohort>> ListCohortsByOfferingAsync(Guid academyId, Guid offeringId, CancellationToken ct = default) =>
        await db.Cohorts.AsNoTracking().Where(x => x.AcademyId == academyId && x.CourseOfferingId == offeringId).OrderBy(x => x.StartsAtUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<OfferingInstructorAssignment>> ListInstructorsByOfferingAsync(Guid academyId, Guid offeringId, CancellationToken ct = default) =>
        await db.InstructorAssignments.AsNoTracking().Where(x => x.AcademyId == academyId && x.CourseOfferingId == offeringId && x.IsActive).OrderBy(x => x.CreatedAtUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<ScheduledSession>> ListSessionsByCohortAsync(Guid academyId, Guid cohortId, CancellationToken ct = default) =>
        await db.ScheduledSessions.AsNoTracking().Where(x => x.AcademyId == academyId && x.CohortId == cohortId).OrderBy(x => x.StartsAtUtc).ToListAsync(ct);
}
