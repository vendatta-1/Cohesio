using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Enrolls the authenticated learner into an open Published Cohort.</summary>
public sealed record EnrollInCohortCommand(
    Guid AcademyId,
    Guid CohortId,
    Guid? PersonId = null) : ICommand<Guid>;
