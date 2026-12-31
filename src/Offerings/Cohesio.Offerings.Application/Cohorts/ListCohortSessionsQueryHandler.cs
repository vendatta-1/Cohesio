using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Handles <see cref="ListCohortSessionsQuery"/>.</summary>
public sealed class ListCohortSessionsQueryHandler(IOfferingsRepository offeringsRepository)
    : IQueryHandler<ListCohortSessionsQuery, IReadOnlyList<ScheduledSessionDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ScheduledSessionDto>>> Handle(
        ListCohortSessionsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await offeringsRepository.ListSessionsByCohortAsync(request.AcademyId, request.CohortId, cancellationToken);
        IReadOnlyList<ScheduledSessionDto> dtos = items.Select(ScheduledSessionDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
