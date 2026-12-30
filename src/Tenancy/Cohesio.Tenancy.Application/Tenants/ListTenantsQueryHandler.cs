using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Tenancy.Application.Abstractions;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Handles <see cref="ListTenantsQuery"/>.</summary>
public sealed class ListTenantsQueryHandler(ITenancyRepository repository)
    : IQueryHandler<ListTenantsQuery, IReadOnlyList<TenantDto>>
{
    public async Task<Result<IReadOnlyList<TenantDto>>> Handle(ListTenantsQuery request, CancellationToken cancellationToken)
    {
        var tenants = await repository.ListTenantsAsync(cancellationToken);
        return Result.Success<IReadOnlyList<TenantDto>>(tenants.Select(TenantDto.FromEntity).ToList());
    }
}
