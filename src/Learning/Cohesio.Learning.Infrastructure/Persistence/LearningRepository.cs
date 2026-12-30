using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Learning.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="ILearningRepository"/>.</summary>
public sealed class LearningRepository(LearningDbContext db) : ILearningRepository
{
    public Task<bool> HasActiveEnrollmentAsync(Guid academyId, Guid cohortId, Guid academyAccountId, CancellationToken ct = default) =>
        db.Enrollments.AnyAsync(x => x.AcademyId == academyId && x.CohortId == cohortId && x.AcademyAccountId == academyAccountId && x.Status != EnrollmentStatus.Withdrawn, ct);

    public Task<int> CountActiveEnrollmentsAsync(Guid academyId, Guid cohortId, CancellationToken ct = default) =>
        db.Enrollments.CountAsync(x => x.AcademyId == academyId && x.CohortId == cohortId && x.Status != EnrollmentStatus.Withdrawn, ct);

    public Task<Enrollment?> GetEnrollmentByIdAsync(Guid academyId, Guid enrollmentId, CancellationToken ct = default) =>
        db.Enrollments.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == enrollmentId, ct);

    public async Task<IReadOnlyList<Enrollment>> ListEnrollmentsByAccountAsync(Guid academyId, Guid academyAccountId, CancellationToken ct = default) =>
        await db.Enrollments.AsNoTracking().Where(x => x.AcademyId == academyId && x.AcademyAccountId == academyAccountId).OrderByDescending(x => x.EnrolledAtUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<Enrollment>> ListEnrollmentsByCohortAsync(Guid academyId, Guid cohortId, CancellationToken ct = default) =>
        await db.Enrollments.AsNoTracking().Where(x => x.AcademyId == academyId && x.CohortId == cohortId).OrderBy(x => x.EnrolledAtUtc).ToListAsync(ct);

    public Task AddEnrollmentAsync(Enrollment enrollment, CancellationToken ct = default) =>
        db.Enrollments.AddAsync(enrollment, ct).AsTask();

    public Task<LessonProgress?> GetLessonProgressAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct = default) =>
        db.LessonProgress.SingleOrDefaultAsync(x => x.EnrollmentId == enrollmentId && x.LessonId == lessonId, ct);

    public async Task<IReadOnlyList<LessonProgress>> ListLessonProgressByEnrollmentAsync(Guid enrollmentId, CancellationToken ct = default) =>
        await db.LessonProgress.AsNoTracking().Where(x => x.EnrollmentId == enrollmentId).ToListAsync(ct);

    public Task AddLessonProgressAsync(LessonProgress progress, CancellationToken ct = default) =>
        db.LessonProgress.AddAsync(progress, ct).AsTask();
}
