using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Public;

/// <summary>Handles <see cref="ListPublicOfferingsQuery"/>.</summary>
public sealed class ListPublicOfferingsQueryHandler(IOfferingsRepository offeringsRepository)
    : IQueryHandler<ListPublicOfferingsQuery, IReadOnlyList<PublicOfferingDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PublicOfferingDto>>> Handle(ListPublicOfferingsQuery request, CancellationToken cancellationToken)
    {
        var offerings = await offeringsRepository.ListPublishedOfferingsAsync(request.AcademyId, cancellationToken);
        if (offerings.Count == 0)
            return Result.Success<IReadOnlyList<PublicOfferingDto>>([]);

        var offeringIds = offerings.Select(o => o.Id).ToList();
        var cohorts = await offeringsRepository.ListPublishedCohortsByOfferingIdsAsync(offeringIds, cancellationToken);
        var cohortsByOffering = cohorts.GroupBy(c => c.CourseOfferingId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CohortDto>)g.OrderBy(c => c.StartsAtUtc).Select(CohortDto.FromEntity).ToList());

        IReadOnlyList<PublicOfferingDto> dtos = offerings.Select(o => new PublicOfferingDto(
            CourseOfferingDto.FromEntity(o),
            cohortsByOffering.TryGetValue(o.Id, out var list) ? list : [])).ToList();

        return Result.Success(dtos);
    }
}
