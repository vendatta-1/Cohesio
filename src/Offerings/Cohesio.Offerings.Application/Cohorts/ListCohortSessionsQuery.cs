using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Query listing all scheduled live/in-person sessions for a Cohort.</summary>
public sealed record ListCohortSessionsQuery(Guid AcademyId, Guid CohortId) : IQuery<IReadOnlyList<ScheduledSessionDto>>;
