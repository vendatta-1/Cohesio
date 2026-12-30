using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Creates a new Draft <see cref="Domain.Cohort"/> under an existing <see cref="Domain.CourseOffering"/>.</summary>
public sealed record CreateCohortCommand(
    Guid AcademyId,
    Guid OfferingId,
    string Name,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    int? CapacityLimit,
    string? TimeZone) : ICommand<Guid>;
