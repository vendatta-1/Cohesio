using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Dtos;
using Cohesio.Catalog.Application.Errors;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Handles <see cref="GetCourseByIdQuery"/>.</summary>
public sealed class GetCourseByIdQueryHandler(ICatalogRepository catalogRepository)
    : IQueryHandler<GetCourseByIdQuery, CourseDetailDto>
{
    /// <inheritdoc />
    public async Task<Result<CourseDetailDto>> Handle(GetCourseByIdQuery request, CancellationToken cancellationToken)
    {
        var course = await catalogRepository.GetCourseByIdAsync(request.AcademyId, request.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<CourseDetailDto>(CatalogErrors.CourseNotFound(request.CourseId));

        var versions = await catalogRepository.ListVersionsByCourseAsync(request.AcademyId, course.Id, cancellationToken);
        IReadOnlyList<CourseVersionDto> versionDtos = versions.Select(CourseVersionDto.FromEntity).ToList();

        return Result.Success(new CourseDetailDto(CourseDto.FromEntity(course), course.Description, versionDtos));
    }
}
