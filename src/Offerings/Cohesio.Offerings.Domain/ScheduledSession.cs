using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Offerings.Domain;

/// <summary>Individual scheduled live/in-person session inside a <see cref="Cohort"/>.</summary>
public sealed class ScheduledSession : AuditableGuidEntity
{
    private ScheduledSession() : base(Guid.Empty)
    {
        Title = string.Empty;
    }

    private ScheduledSession(Guid id, Guid academyId, Guid cohortId, string title, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, string? meetingUrl, string? locationLabel) : base(id)
    {
        AcademyId = academyId;
        CohortId = cohortId;
        Title = title;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        MeetingUrl = meetingUrl;
        LocationLabel = locationLabel;
    }

    public Guid AcademyId { get; private set; }
    public Guid CohortId { get; private set; }
    public string Title { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset EndsAtUtc { get; private set; }
    public string? MeetingUrl { get; private set; }
    public string? LocationLabel { get; private set; }

    /// <summary>Schedules a new session inside <paramref name="cohortId"/>.</summary>
    public static ScheduledSession Create(Guid id, Guid academyId, Guid cohortId, string title, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, string? meetingUrl, string? locationLabel, DateTimeOffset nowUtc, ActorReference actor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (endsAtUtc <= startsAtUtc)
            throw new DomainRuleViolationException("Session end time must be after start time.");

        var entity = new ScheduledSession(id, academyId, cohortId, title.Trim(), startsAtUtc.ToUniversalTime(), endsAtUtc.ToUniversalTime(), string.IsNullOrWhiteSpace(meetingUrl) ? null : meetingUrl.Trim(), string.IsNullOrWhiteSpace(locationLabel) ? null : locationLabel.Trim());
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
