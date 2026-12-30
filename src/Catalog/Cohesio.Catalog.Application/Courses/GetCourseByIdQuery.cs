using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Retrieves a course and its version history for staff inspection.</summary>
public sealed record GetCourseByIdQuery(Guid AcademyId, Guid CourseId) : IQuery<CourseDetailDto>;
