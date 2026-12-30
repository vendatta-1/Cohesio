using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Tenant.Abstractions;

namespace Cohesio.IAM.Application.Tenant.Memberships.List;

/// <summary>Handles <see cref="ListTenantMembershipsQuery"/>.</summary>
public sealed class ListTenantMembershipsQueryHandler(
    ITenantMembershipRepository repository,
    ICurrentActor currentActor)
    : IQueryHandler<ListTenantMembershipsQuery, IReadOnlyList<TenantMembershipDto>>
{
    public async Task<Result<IReadOnlyList<TenantMembershipDto>>> Handle(ListTenantMembershipsQuery request, CancellationToken cancellationToken)
    {
        var effectiveTenantId = currentActor.Actor?.IdentityContext == IdentityContext.Tenant
            ? currentActor.Actor.ContextId
            : request.TenantId;
        var items = await repository.ListByTenantIdAsync(effectiveTenantId, cancellationToken);
        IReadOnlyList<TenantMembershipDto> dtos = items.Select(TenantMembershipDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
