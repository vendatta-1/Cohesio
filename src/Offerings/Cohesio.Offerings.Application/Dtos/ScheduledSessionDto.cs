using System;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Dtos;

/// <summary>Read model projecting a <see cref="ScheduledSession"/> inside a Cohort.</summary>
public sealed record ScheduledSessionDto(
    Guid Id,
    Guid CohortId,
    string Title,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string? MeetingUrl,
    string? LocationLabel)
{
    /// <summary>Maps a domain <see cref="ScheduledSession"/> into a DTO.</summary>
    public static ScheduledSessionDto FromEntity(ScheduledSession s) =>
        new(s.Id, s.CohortId, s.Title, s.StartsAtUtc, s.EndsAtUtc, s.MeetingUrl, s.LocationLabel);
}
