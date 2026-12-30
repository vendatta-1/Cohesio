using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Learning.Application.Dtos;

namespace Cohesio.Learning.Application.Roster;

/// <summary>Lists all enrollments (roster) inside a Cohort for Academy staff / instructors.</summary>
public sealed record GetCohortRosterQuery(Guid AcademyId, Guid CohortId) : IQuery<IReadOnlyList<EnrollmentDto>>;
