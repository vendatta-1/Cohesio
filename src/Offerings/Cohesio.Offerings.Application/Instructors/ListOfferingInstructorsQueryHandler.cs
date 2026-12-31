using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Dtos;

namespace Cohesio.Offerings.Application.Instructors;

/// <summary>Handles <see cref="ListOfferingInstructorsQuery"/>.</summary>
public sealed class ListOfferingInstructorsQueryHandler(IOfferingsRepository offeringsRepository)
    : IQueryHandler<ListOfferingInstructorsQuery, IReadOnlyList<OfferingInstructorDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<OfferingInstructorDto>>> Handle(
        ListOfferingInstructorsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await offeringsRepository.ListInstructorsByOfferingAsync(request.AcademyId, request.OfferingId, cancellationToken);
        IReadOnlyList<OfferingInstructorDto> dtos = items.Select(OfferingInstructorDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
