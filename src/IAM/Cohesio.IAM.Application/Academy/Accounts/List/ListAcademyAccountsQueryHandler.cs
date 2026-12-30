using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.IAM.Application.Academy.Accounts.List;

/// <summary>Handles <see cref="ListAcademyAccountsQuery"/>.</summary>
public sealed class ListAcademyAccountsQueryHandler(IAcademyAccountRepository repository)
    : IQueryHandler<ListAcademyAccountsQuery, IReadOnlyList<AcademyAccountDto>>
{
    public async Task<Result<IReadOnlyList<AcademyAccountDto>>> Handle(ListAcademyAccountsQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListByAcademyAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<AcademyAccountDto> dtos = items.Select(AcademyAccountDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
