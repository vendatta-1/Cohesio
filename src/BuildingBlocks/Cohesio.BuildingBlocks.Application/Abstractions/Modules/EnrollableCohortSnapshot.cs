using System;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Lightweight snapshot of an enrollable Cohort exposed by Course Offerings to Learning/Enrollment.
/// </summary>
public sealed record EnrollableCohortSnapshot(
    Guid CohortId,
    Guid CourseOfferingId,
    Guid AcademyId,
    Guid BranchId,
    Guid CourseId,
    Guid CourseVersionId,
    int? CapacityLimit,
    bool IsOpenForEnrollment);
