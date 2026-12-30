using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Public;

/// <summary>Handles <see cref="ListPublicCoursesQuery"/>.</summary>
public sealed class ListPublicCoursesQueryHandler(ICatalogRepository catalogRepository)
    : IQueryHandler<ListPublicCoursesQuery, IReadOnlyList<CourseDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<CourseDto>>> Handle(ListPublicCoursesQuery request, CancellationToken cancellationToken)
    {
        var courses = await catalogRepository.ListPublicCoursesAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<CourseDto> dtos = courses.Select(CourseDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
