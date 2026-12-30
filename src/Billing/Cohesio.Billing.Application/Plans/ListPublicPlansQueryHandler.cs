using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Handles <see cref="ListPublicPlansQuery"/>.</summary>
public sealed class ListPublicPlansQueryHandler(IBillingRepository repository)
    : IQueryHandler<ListPublicPlansQuery, IReadOnlyList<PublicPlanDto>>
{
    public async Task<Result<IReadOnlyList<PublicPlanDto>>> Handle(ListPublicPlansQuery request, CancellationToken cancellationToken)
    {
        var plans = await repository.ListActivePlansAsync(cancellationToken);
        var versions = await repository.ListCurrentPlanVersionsAsync(cancellationToken);

        var dtos = plans.Select(p =>
        {
            var v = versions.FirstOrDefault(x => x.PlanId == p.Id);
            return new PublicPlanDto(p.Id, p.Code, p.Name, p.Description, v?.Id, v?.Price, v?.Currency, v?.BillingInterval, v?.MaxAcademies, v?.MaxBranchesPerAcademy, v?.MaxUsers);
        }).ToList();

        return Result.Success<IReadOnlyList<PublicPlanDto>>(dtos);
    }
}
