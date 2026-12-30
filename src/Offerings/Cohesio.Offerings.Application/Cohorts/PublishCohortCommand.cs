using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Publishes a Draft <see cref="Domain.Cohort"/> so learners can enroll.</summary>
public sealed record PublishCohortCommand(Guid AcademyId, Guid CohortId) : ICommand;
