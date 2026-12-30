using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Replaces the syllabus (outcomes, sections, lessons, blocks) of a Draft <see cref="Domain.CourseVersion"/>.</summary>
public sealed record UpdateDraftCurriculumCommand(
    Guid AcademyId,
    Guid CourseId,
    Guid VersionId,
    IReadOnlyList<string>? LearningOutcomes,
    IReadOnlyList<DraftSectionInput> Sections) : ICommand;
