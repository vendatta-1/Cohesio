using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="GetCurrentTenantAccountQuery"/> for the authenticated Tenant Account.
/// </summary>
public sealed class GetCurrentTenantAccountQueryHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : IQueryHandler<GetCurrentTenantAccountQuery, TenantCurrentAccountDto>
{
    /// <summary>Retrieves the current Tenant Account summary and memberships.</summary>
    public Task<Result<TenantCurrentAccountDto>> Handle(
        GetCurrentTenantAccountQuery request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<TenantCurrentAccountDto>(actorResult.Error));

        return authenticationService.GetCurrentAccountAsync(actorResult.Value.ActorId, cancellationToken);
    }
}
