using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Platform.Delegations;
using Cohesio.IAM.Application.Platform.Delegations.Create;
using Cohesio.IAM.Application.Platform.Delegations.Revoke;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Defines HTTP Minimal API endpoints for Platform authorization delegation management under <c>/api/platform/v1/delegations</c>.
/// </summary>
public static class PlatformDelegationEndpoints
{
    /// <summary>Maps Platform delegation creation and revocation endpoints.</summary>
    public static RouteGroupBuilder MapPlatformDelegationEndpoints(this RouteGroupBuilder platformGroup)
    {
        var group = platformGroup.MapGroup("/delegations").WithTags("Platform IAM - Delegations");

        group.MapPost("/", async (
            [FromBody] CreatePlatformDelegationCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/delegations/{id}");
        }).WithName("CreatePlatformDelegation");

        group.MapPost("/{delegationId:guid}/revoke", async (
            Guid delegationId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RevokePlatformDelegationCommand(delegationId, Reason: request?.Reason),
                cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("RevokePlatformDelegation");

        return group;
    }
}
