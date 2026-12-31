using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Query loading full outcomes, sections, lessons, and content blocks for any <see cref="Domain.CourseVersion"/>.</summary>
public sealed record GetCourseVersionCurriculumQuery(
    Guid AcademyId,
    Guid CourseId,
    Guid VersionId) : IQuery<CourseVersionCurriculumDto>;
