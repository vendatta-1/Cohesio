using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Dtos;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Handles <see cref="ListCoursesQuery"/>.</summary>
public sealed class ListCoursesQueryHandler(ICatalogRepository catalogRepository)
    : IQueryHandler<ListCoursesQuery, IReadOnlyList<CourseDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<CourseDto>>> Handle(ListCoursesQuery request, CancellationToken cancellationToken)
    {
        var courses = await catalogRepository.ListCoursesAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<CourseDto> dtos = courses.Select(CourseDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
