using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Handles <see cref="ListOfferingCohortsQuery"/>.</summary>
public sealed class ListOfferingCohortsQueryHandler(IOfferingsRepository offeringsRepository)
    : IQueryHandler<ListOfferingCohortsQuery, IReadOnlyList<CohortDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<CohortDto>>> Handle(
        ListOfferingCohortsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await offeringsRepository.ListCohortsByOfferingAsync(request.AcademyId, request.OfferingId, cancellationToken);
        IReadOnlyList<CohortDto> dtos = items.Select(CohortDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
