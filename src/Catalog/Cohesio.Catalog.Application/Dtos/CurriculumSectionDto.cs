using System;
using System.Collections.Generic;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Read model for a <see cref="Domain.CurriculumSection"/> with its ordered lessons.</summary>
public sealed record CurriculumSectionDto(
    Guid Id,
    string Title,
    string? Summary,
    int SortOrder,
    IReadOnlyList<CurriculumLessonDto> Lessons);
