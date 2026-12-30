using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant.Abstractions;

namespace Cohesio.IAM.Application.Tenant.Permissions;

/// <summary>Handles <see cref="ListTenantPermissionsQuery"/>.</summary>
public sealed class ListTenantPermissionsQueryHandler(ITenantPermissionRepository repository)
    : IQueryHandler<ListTenantPermissionsQuery, IReadOnlyList<TenantPermissionDto>>
{
    public async Task<Result<IReadOnlyList<TenantPermissionDto>>> Handle(ListTenantPermissionsQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListAllAsync(cancellationToken);
        IReadOnlyList<TenantPermissionDto> dtos = items.Select(TenantPermissionDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
