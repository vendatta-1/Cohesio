using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;

namespace Cohesio.Tenancy.Application.Branches;

/// <summary>Handles <see cref="ListBranchesQuery"/>.</summary>
public sealed class ListBranchesQueryHandler(
    ITenancyRepository repository,
    ICurrentActor currentActor) : IQueryHandler<ListBranchesQuery, IReadOnlyList<BranchDto>>
{
    public async Task<Result<IReadOnlyList<BranchDto>>> Handle(ListBranchesQuery request, CancellationToken cancellationToken)
    {
        var academy = await repository.GetAcademyByIdAsync(request.AcademyId, cancellationToken);
        if (academy is null || (currentActor.Actor?.IdentityContext == IdentityContext.Tenant && academy.TenantId != currentActor.Actor.ContextId))
            return Result.Failure<IReadOnlyList<BranchDto>>(TenancyErrors.AcademyNotFound(request.AcademyId));

        var branches = await repository.ListBranchesAsync(request.AcademyId, cancellationToken);
        return Result.Success<IReadOnlyList<BranchDto>>(branches.Select(BranchDto.FromEntity).ToList());
    }
}
