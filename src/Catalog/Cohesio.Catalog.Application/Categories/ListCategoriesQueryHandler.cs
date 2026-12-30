using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Categories;

/// <summary>Handles <see cref="ListCategoriesQuery"/>.</summary>
public sealed class ListCategoriesQueryHandler(ICatalogRepository catalogRepository)
    : IQueryHandler<ListCategoriesQuery, IReadOnlyList<CourseCategoryDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<CourseCategoryDto>>> Handle(ListCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await catalogRepository.ListCategoriesAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<CourseCategoryDto> dtos = categories.Select(CourseCategoryDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
