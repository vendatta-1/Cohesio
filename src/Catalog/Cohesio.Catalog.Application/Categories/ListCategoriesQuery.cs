using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Categories;

/// <summary>Lists all <see cref="Domain.CourseCategory"/> records for an Academy.</summary>
public sealed record ListCategoriesQuery(Guid AcademyId) : IQuery<IReadOnlyList<CourseCategoryDto>>;
