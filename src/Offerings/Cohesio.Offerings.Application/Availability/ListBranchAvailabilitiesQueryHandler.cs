using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Handles <see cref="ListBranchAvailabilitiesQuery"/>.</summary>
public sealed class ListBranchAvailabilitiesQueryHandler(IOfferingsRepository offeringsRepository)
    : IQueryHandler<ListBranchAvailabilitiesQuery, IReadOnlyList<BranchCourseAvailabilityDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<BranchCourseAvailabilityDto>>> Handle(
        ListBranchAvailabilitiesQuery request,
        CancellationToken cancellationToken)
    {
        var items = await offeringsRepository.ListAvailabilitiesAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<BranchCourseAvailabilityDto> dtos = items.Select(BranchCourseAvailabilityDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
