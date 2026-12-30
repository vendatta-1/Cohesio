using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.IAM.Application.Academy.Memberships.List;

/// <summary>Handles <see cref="ListAcademyMembershipsQuery"/>.</summary>
public sealed class ListAcademyMembershipsQueryHandler(IAcademyMembershipRepository repository)
    : IQueryHandler<ListAcademyMembershipsQuery, IReadOnlyList<AcademyMembershipDto>>
{
    public async Task<Result<IReadOnlyList<AcademyMembershipDto>>> Handle(ListAcademyMembershipsQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListByAcademyAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<AcademyMembershipDto> dtos = items.Select(AcademyMembershipDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
