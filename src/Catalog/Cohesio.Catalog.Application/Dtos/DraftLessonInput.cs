using System.Collections.Generic;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Input DTO for authoring one lesson inside a Draft curriculum section.</summary>
public sealed record DraftLessonInput(
    string Title,
    string? Summary,
    int? EstimatedDurationMinutes,
    bool IsPreviewable,
    IReadOnlyList<DraftContentBlockInput>? Blocks);
