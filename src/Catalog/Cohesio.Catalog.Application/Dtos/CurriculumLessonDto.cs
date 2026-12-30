using System;
using System.Collections.Generic;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Read model for a <see cref="Domain.CurriculumLesson"/> with its ordered content blocks.</summary>
public sealed record CurriculumLessonDto(
    Guid Id,
    string Title,
    string? Summary,
    int? EstimatedDurationMinutes,
    bool IsPreviewable,
    int SortOrder,
    IReadOnlyList<ContentBlockDto> Blocks);
