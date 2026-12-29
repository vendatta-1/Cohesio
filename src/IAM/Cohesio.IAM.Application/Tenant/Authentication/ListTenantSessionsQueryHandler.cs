using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ListTenantSessionsQuery"/> for the authenticated Tenant Account.
/// </summary>
public sealed class ListTenantSessionsQueryHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : IQueryHandler<ListTenantSessionsQuery, IReadOnlyList<AuthSessionDto>>
{
    /// <summary>Lists authentication sessions for the authenticated Tenant Account.</summary>
    public Task<Result<IReadOnlyList<AuthSessionDto>>> Handle(
        ListTenantSessionsQuery request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<IReadOnlyList<AuthSessionDto>>(actorResult.Error));

        return authenticationService.ListSessionsAsync(actorResult.Value.ActorId, cancellationToken);
    }
}
