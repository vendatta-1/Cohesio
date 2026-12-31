using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Instructors;

/// <summary>Query listing all active instructor assignments for a Course Offering.</summary>
public sealed record ListOfferingInstructorsQuery(Guid AcademyId, Guid OfferingId) : IQuery<IReadOnlyList<OfferingInstructorDto>>;
