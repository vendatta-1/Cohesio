using System;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Read model representing a <see cref="CourseCategory"/>.</summary>
public sealed record CourseCategoryDto(
    Guid Id,
    Guid AcademyId,
    string Name,
    string Slug,
    string? Description,
    Guid? ParentCategoryId,
    int SortOrder,
    bool IsActive)
{
    /// <summary>Maps a domain <see cref="CourseCategory"/> into a DTO.</summary>
    public static CourseCategoryDto FromEntity(CourseCategory c) =>
        new(c.Id, c.AcademyId, c.Name, c.Slug, c.Description, c.ParentCategoryId, c.SortOrder, c.IsActive);
}
