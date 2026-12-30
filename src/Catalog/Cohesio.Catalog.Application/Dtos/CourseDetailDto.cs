using System.Collections.Generic;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Staff read model combining a <see cref="CourseDto"/> with its version history.</summary>
public sealed record CourseDetailDto(
    CourseDto Course,
    string? Description,
    IReadOnlyList<CourseVersionDto> Versions);
