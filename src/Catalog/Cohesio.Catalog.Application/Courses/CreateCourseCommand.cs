using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Creates a new Draft <see cref="Domain.Course"/> together with its initial Draft v1 <see cref="Domain.CourseVersion"/>.</summary>
public sealed record CreateCourseCommand(
    Guid AcademyId,
    string Title,
    string Slug,
    string? Summary,
    string? Description,
    string? ThumbnailUrl,
    Guid? CategoryId,
    CourseDifficultyLevel DifficultyLevel,
    string? LanguageCode,
    CourseVisibility Visibility) : ICommand<Guid>;
