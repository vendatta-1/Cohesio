using System.Collections.Generic;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Input DTO for authoring one section inside a Draft course version.</summary>
public sealed record DraftSectionInput(
    string Title,
    string? Summary,
    IReadOnlyList<DraftLessonInput> Lessons);
