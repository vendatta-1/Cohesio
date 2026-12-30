using System.Collections.Generic;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Public storefront read model combining a published <see cref="CourseDto"/> with its active published syllabus outline.</summary>
public sealed record PublicCourseDetailDto(
    CourseDto Course,
    string? Description,
    IReadOnlyList<string> LearningOutcomes,
    IReadOnlyList<CurriculumSectionDto> Sections);
