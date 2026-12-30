using System;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Dtos;

/// <summary>Read model representing a <see cref="Cohort"/>.</summary>
public sealed record CohortDto(
    Guid Id,
    Guid CourseOfferingId,
    Guid BranchId,
    string Name,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    int? CapacityLimit,
    string TimeZone,
    OfferingStatus Status)
{
    /// <summary>Maps a domain <see cref="Cohort"/> into a DTO.</summary>
    public static CohortDto FromEntity(Cohort c) =>
        new(c.Id, c.CourseOfferingId, c.BranchId, c.Name, c.StartsAtUtc, c.EndsAtUtc, c.CapacityLimit, c.TimeZone, c.Status);
}
