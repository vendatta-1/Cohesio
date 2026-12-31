using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Abstractions;

/// <summary>Persistence repository contract for the Academy-scoped Course Offerings module.</summary>
public interface IOfferingsRepository
{
    Task<BranchCourseAvailability?> GetAvailabilityByIdAsync(Guid academyId, Guid availabilityId, CancellationToken ct = default);
    Task<BranchCourseAvailability?> GetAvailabilityByBranchAndCourseAsync(Guid academyId, Guid branchId, Guid courseId, CancellationToken ct = default);
    Task<bool> IsBranchApprovedForCourseAsync(Guid academyId, Guid branchId, Guid courseId, CancellationToken ct = default);
    Task AddAvailabilityAsync(BranchCourseAvailability availability, CancellationToken ct = default);

    Task<CourseOffering?> GetOfferingByIdAsync(Guid academyId, Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyList<CourseOffering>> ListOfferingsAsync(Guid academyId, Guid? branchId, CancellationToken ct = default);
    Task<IReadOnlyList<CourseOffering>> ListPublishedOfferingsAsync(Guid academyId, CancellationToken ct = default);
    Task AddOfferingAsync(CourseOffering offering, CancellationToken ct = default);

    Task<bool> InstructorAlreadyAssignedAsync(Guid offeringId, Guid instructorPersonId, CancellationToken ct = default);
    Task AddInstructorAssignmentAsync(OfferingInstructorAssignment assignment, CancellationToken ct = default);

    Task<Cohort?> GetCohortByIdAsync(Guid academyId, Guid cohortId, CancellationToken ct = default);
    Task<IReadOnlyList<Cohort>> ListPublishedCohortsByOfferingIdsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task AddCohortAsync(Cohort cohort, CancellationToken ct = default);

    Task AddSessionAsync(ScheduledSession session, CancellationToken ct = default);

    Task<IReadOnlyList<BranchCourseAvailability>> ListAvailabilitiesAsync(Guid academyId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<BranchCourseAvailability>>(Array.Empty<BranchCourseAvailability>());

    Task<IReadOnlyList<Cohort>> ListCohortsByOfferingAsync(Guid academyId, Guid offeringId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Cohort>>(Array.Empty<Cohort>());

    Task<IReadOnlyList<OfferingInstructorAssignment>> ListInstructorsByOfferingAsync(Guid academyId, Guid offeringId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OfferingInstructorAssignment>>(Array.Empty<OfferingInstructorAssignment>());

    Task<IReadOnlyList<ScheduledSession>> ListSessionsByCohortAsync(Guid academyId, Guid cohortId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ScheduledSession>>(Array.Empty<ScheduledSession>());
}
