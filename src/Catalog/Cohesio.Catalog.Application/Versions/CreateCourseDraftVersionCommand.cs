using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Creates the next sequential Draft <see cref="Domain.CourseVersion"/> for a course.</summary>
public sealed record CreateCourseDraftVersionCommand(
    Guid AcademyId,
    Guid CourseId,
    string? ChangeSummary) : ICommand<Guid>;
