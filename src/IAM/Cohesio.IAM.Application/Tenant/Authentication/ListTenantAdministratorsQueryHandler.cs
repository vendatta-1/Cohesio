using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Tenant.Errors;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ListTenantAdministratorsQuery"/> for Platform governance operators.
/// </summary>
public sealed class ListTenantAdministratorsQueryHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : IQueryHandler<ListTenantAdministratorsQuery, IReadOnlyList<TenantAdministratorDto>>
{
    /// <inheritdoc />
    public Task<Result<IReadOnlyList<TenantAdministratorDto>>> Handle(
        ListTenantAdministratorsQuery request,
        CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Task.FromResult(Result.Failure<IReadOnlyList<TenantAdministratorDto>>(TenantIamErrors.ActorRequired()));

        if (actor.IdentityContext != IdentityContext.Platform)
            return Task.FromResult(Result.Failure<IReadOnlyList<TenantAdministratorDto>>(TenantIamErrors.InvalidActorContext("Only Platform governance operators can list Tenant Administrators.")));

        return authenticationService.ListAdministratorsAsync(request.TenantId, cancellationToken);
    }
}
