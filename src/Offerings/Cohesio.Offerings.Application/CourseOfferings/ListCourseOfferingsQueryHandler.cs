using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Handles <see cref="ListCourseOfferingsQuery"/>.</summary>
public sealed class ListCourseOfferingsQueryHandler(IOfferingsRepository offeringsRepository)
    : IQueryHandler<ListCourseOfferingsQuery, IReadOnlyList<CourseOfferingDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<CourseOfferingDto>>> Handle(ListCourseOfferingsQuery request, CancellationToken cancellationToken)
    {
        var items = await offeringsRepository.ListOfferingsAsync(request.AcademyId, request.BranchId, cancellationToken);
        IReadOnlyList<CourseOfferingDto> dtos = items.Select(CourseOfferingDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
