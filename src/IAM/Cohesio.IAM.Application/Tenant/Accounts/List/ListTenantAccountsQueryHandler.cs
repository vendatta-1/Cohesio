using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant.Abstractions;

namespace Cohesio.IAM.Application.Tenant.Accounts.List;

/// <summary>Handles <see cref="ListTenantAccountsQuery"/>.</summary>
public sealed class ListTenantAccountsQueryHandler(ITenantAccountRepository repository)
    : IQueryHandler<ListTenantAccountsQuery, IReadOnlyList<TenantAccountDto>>
{
    public async Task<Result<IReadOnlyList<TenantAccountDto>>> Handle(ListTenantAccountsQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListAllAsync(cancellationToken);
        IReadOnlyList<TenantAccountDto> dtos = items.Select(TenantAccountDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
