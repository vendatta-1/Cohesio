using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Query listing all Cohorts (Draft and Published) for a specific Course Offering.</summary>
public sealed record ListOfferingCohortsQuery(Guid AcademyId, Guid OfferingId) : IQuery<IReadOnlyList<CohortDto>>;
