using System;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Dtos;

/// <summary>Result returned after updating a lesson's progress, including the recalculated enrollment completion percentage.</summary>
public sealed record LessonProgressUpdateResultDto(
    Guid EnrollmentId,
    Guid LessonId,
    LessonProgressStatus LessonStatus,
    EnrollmentStatus EnrollmentStatus,
    decimal ProgressPercentage);
