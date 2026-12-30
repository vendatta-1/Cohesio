using System;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Summary read model representing a <see cref="Course"/>.</summary>
public sealed record CourseDto(
    Guid Id,
    Guid AcademyId,
    string Title,
    string Slug,
    string? Summary,
    string? ThumbnailUrl,
    Guid? CategoryId,
    CourseDifficultyLevel DifficultyLevel,
    string LanguageCode,
    CourseVisibility Visibility,
    CourseStatus Status,
    Guid? ActivePublishedVersionId)
{
    /// <summary>Maps a domain <see cref="Course"/> into a <see cref="CourseDto"/>.</summary>
    public static CourseDto FromEntity(Course c) =>
        new(c.Id, c.AcademyId, c.Title, c.Slug, c.Summary, c.ThumbnailUrl, c.CategoryId, c.DifficultyLevel, c.LanguageCode, c.Visibility, c.Status, c.ActivePublishedVersionId);
}
