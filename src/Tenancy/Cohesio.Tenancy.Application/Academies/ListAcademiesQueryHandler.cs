using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.Tenancy.Application.Abstractions;

namespace Cohesio.Tenancy.Application.Academies;

/// <summary>Handles <see cref="ListAcademiesQuery"/> scoped to the caller's Tenant when applicable.</summary>
public sealed class ListAcademiesQueryHandler(
    ITenancyRepository repository,
    ICurrentActor currentActor) : IQueryHandler<ListAcademiesQuery, IReadOnlyList<AcademyDto>>
{
    public async Task<Result<IReadOnlyList<AcademyDto>>> Handle(ListAcademiesQuery request, CancellationToken cancellationToken)
    {
        var resolvedTenant = currentActor.Actor?.IdentityContext == IdentityContext.Tenant
            ? currentActor.Actor.ContextId
            : request.TenantId;

        var items = await repository.ListAcademiesAsync(resolvedTenant, cancellationToken);
        return Result.Success<IReadOnlyList<AcademyDto>>(items.Select(AcademyDto.FromEntity).ToList());
    }
}
