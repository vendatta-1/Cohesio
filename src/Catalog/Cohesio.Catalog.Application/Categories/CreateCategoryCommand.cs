using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Catalog.Application.Categories;

/// <summary>Creates a new <see cref="Domain.CourseCategory"/> in an Academy.</summary>
public sealed record CreateCategoryCommand(
    Guid AcademyId,
    string Name,
    string Slug,
    string? Description,
    Guid? ParentCategoryId,
    int SortOrder) : ICommand<Guid>;
