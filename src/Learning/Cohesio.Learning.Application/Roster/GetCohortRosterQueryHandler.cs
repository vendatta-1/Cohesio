using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Dtos;

namespace Cohesio.Learning.Application.Roster;

/// <summary>Handles <see cref="GetCohortRosterQuery"/>.</summary>
public sealed class GetCohortRosterQueryHandler(ILearningRepository learningRepository)
    : IQueryHandler<GetCohortRosterQuery, IReadOnlyList<EnrollmentDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<EnrollmentDto>>> Handle(GetCohortRosterQuery request, CancellationToken cancellationToken)
    {
        var items = await learningRepository.ListEnrollmentsByCohortAsync(request.AcademyId, request.CohortId, cancellationToken);
        IReadOnlyList<EnrollmentDto> dtos = items.Select(EnrollmentDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
