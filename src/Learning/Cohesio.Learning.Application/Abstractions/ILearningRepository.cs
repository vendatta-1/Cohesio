using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Abstractions;

/// <summary>Persistence repository contract for the Academy-scoped Learning &amp; Enrollment module.</summary>
public interface ILearningRepository
{
    Task<bool> HasActiveEnrollmentAsync(Guid academyId, Guid cohortId, Guid academyAccountId, CancellationToken ct = default);
    Task<int> CountActiveEnrollmentsAsync(Guid academyId, Guid cohortId, CancellationToken ct = default);
    Task<Enrollment?> GetEnrollmentByIdAsync(Guid academyId, Guid enrollmentId, CancellationToken ct = default);
    Task<IReadOnlyList<Enrollment>> ListEnrollmentsByAccountAsync(Guid academyId, Guid academyAccountId, CancellationToken ct = default);
    Task<IReadOnlyList<Enrollment>> ListEnrollmentsByCohortAsync(Guid academyId, Guid cohortId, CancellationToken ct = default);
    Task AddEnrollmentAsync(Enrollment enrollment, CancellationToken ct = default);

    Task<LessonProgress?> GetLessonProgressAsync(Guid enrollmentId, Guid lessonId, CancellationToken ct = default);
    Task<IReadOnlyList<LessonProgress>> ListLessonProgressByEnrollmentAsync(Guid enrollmentId, CancellationToken ct = default);
    Task AddLessonProgressAsync(LessonProgress progress, CancellationToken ct = default);
}
