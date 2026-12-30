using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Schedules a live or in-person session inside a <see cref="Domain.Cohort"/>.</summary>
public sealed record ScheduleCohortSessionCommand(
    Guid AcademyId,
    Guid CohortId,
    string Title,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string? MeetingUrl,
    string? LocationLabel) : ICommand<Guid>;
