using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Public;

/// <summary>Lists all Published &amp; Public courses for an Academy storefront.</summary>
public sealed record ListPublicCoursesQuery(Guid AcademyId) : IQuery<IReadOnlyList<CourseDto>>;
