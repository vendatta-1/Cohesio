using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Lists all CourseOfferings for an Academy, optionally filtered by Branch.</summary>
public sealed record ListCourseOfferingsQuery(Guid AcademyId, Guid? BranchId = null) : IQuery<IReadOnlyList<CourseOfferingDto>>;
