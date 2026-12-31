using System;
using System.Collections.Generic;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Full syllabus projection of a specific <see cref="CourseVersion"/> (Draft or Published) for the Course Authoring Studio.</summary>
public sealed record CourseVersionCurriculumDto(
    Guid CourseId,
    Guid VersionId,
    int VersionNumber,
    CourseVersionStatus Status,
    string? ChangeSummary,
    IReadOnlyList<string> LearningOutcomes,
    IReadOnlyList<CurriculumSectionDto> Sections);
