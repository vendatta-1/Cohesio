using System;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Dtos;

/// <summary>Read model representing an <see cref="Enrollment"/>.</summary>
public sealed record EnrollmentDto(
    Guid Id,
    Guid AcademyId,
    Guid BranchId,
    Guid AcademyAccountId,
    Guid? PersonId,
    Guid CourseOfferingId,
    Guid CohortId,
    Guid CourseId,
    Guid CourseVersionId,
    EnrollmentStatus Status,
    decimal ProgressPercentage,
    DateTimeOffset EnrolledAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? WithdrawnAtUtc)
{
    /// <summary>Maps a domain <see cref="Enrollment"/> into a DTO.</summary>
    public static EnrollmentDto FromEntity(Enrollment e) =>
        new(e.Id, e.AcademyId, e.BranchId, e.AcademyAccountId, e.PersonId, e.CourseOfferingId, e.CohortId, e.CourseId, e.CourseVersionId, e.Status, e.ProgressPercentage, e.EnrolledAtUtc, e.CompletedAtUtc, e.WithdrawnAtUtc);
}
