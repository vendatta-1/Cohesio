using System.Collections.Generic;

namespace Cohesio.Learning.Application.Dtos;

/// <summary>Read model pairing an <see cref="EnrollmentDto"/> with its per-lesson completion states.</summary>
public sealed record EnrollmentProgressDto(
    EnrollmentDto Enrollment,
    int TotalLessons,
    int CompletedLessons,
    IReadOnlyList<LessonProgressDto> Lessons);
