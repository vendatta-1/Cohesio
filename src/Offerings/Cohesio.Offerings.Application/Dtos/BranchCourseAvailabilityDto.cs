using System;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Dtos;

/// <summary>Read model projecting a <see cref="BranchCourseAvailability"/> record.</summary>
public sealed record BranchCourseAvailabilityDto(
    Guid Id,
    Guid AcademyId,
    Guid BranchId,
    Guid CourseId,
    BranchAvailabilityStatus Status,
    string? Notes,
    DateTimeOffset? DecidedAtUtc)
{
    /// <summary>Maps a domain <see cref="BranchCourseAvailability"/> entity into a DTO.</summary>
    public static BranchCourseAvailabilityDto FromEntity(BranchCourseAvailability a) =>
        new(a.Id, a.AcademyId, a.BranchId, a.CourseId, a.Status, a.Notes, a.DecidedAtUtc);
}
