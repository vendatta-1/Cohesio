using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Tenant.Abstractions;

namespace Cohesio.IAM.Application.Tenant.Roles.List;

/// <summary>Handles <see cref="ListTenantRolesQuery"/>.</summary>
public sealed class ListTenantRolesQueryHandler(
    ITenantRoleRepository repository,
    ICurrentActor currentActor)
    : IQueryHandler<ListTenantRolesQuery, IReadOnlyList<TenantRoleDto>>
{
    public async Task<Result<IReadOnlyList<TenantRoleDto>>> Handle(ListTenantRolesQuery request, CancellationToken cancellationToken)
    {
        var effectiveTenantId = currentActor.Actor?.IdentityContext == IdentityContext.Tenant
            ? currentActor.Actor.ContextId
            : request.TenantId;
        var items = await repository.ListByTenantIdAsync(effectiveTenantId, cancellationToken);
        IReadOnlyList<TenantRoleDto> dtos = items.Select(TenantRoleDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
