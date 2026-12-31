using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Query listing all Branch Course Availability records for an Academy.</summary>
public sealed record ListBranchAvailabilitiesQuery(Guid AcademyId) : IQuery<IReadOnlyList<BranchCourseAvailabilityDto>>;
