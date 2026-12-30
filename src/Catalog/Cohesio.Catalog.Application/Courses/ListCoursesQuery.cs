using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Lists all courses (Draft, Published, Archived) inside an Academy for staff management.</summary>
public sealed record ListCoursesQuery(Guid AcademyId) : IQuery<IReadOnlyList<CourseDto>>;
