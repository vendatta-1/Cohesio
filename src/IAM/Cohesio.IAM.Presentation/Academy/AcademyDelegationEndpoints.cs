using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.Delegations;
using Cohesio.IAM.Application.Academy.Delegations.Create;
using Cohesio.IAM.Application.Academy.Delegations.Revoke;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>Defines HTTP Minimal API endpoints for Academy and Branch delegation management under <c>/api/v1/academy/iam</c>.</summary>
public static class AcademyDelegationEndpoints
{
    /// <summary>Maps Academy delegation creation and revocation endpoints.</summary>
    public static RouteGroupBuilder MapAcademyDelegationEndpoints(this RouteGroupBuilder academyGroup)
    {
        var group = academyGroup.MapGroup("/academies/{academyId:guid}/delegations").WithTags("Academy IAM - Delegations");

        group.MapPost("/", async (
            Guid academyId,
            [FromBody] CreateAcademyDelegationCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var scopedCommand = command with { AcademyId = academyId };
            var result = await sender.Send(scopedCommand, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/iam/academies/{academyId}/delegations/{id}");
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.DelegationsCreate)
        .WithIdempotency(IdempotencyScope.Academy, "academy.delegations.create")
        .WithName("CreateAcademyDelegation");

        group.MapPost("/{delegationId:guid}/revoke", async (
            Guid academyId,
            Guid delegationId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RevokeAcademyDelegationCommand(academyId, delegationId, request?.Reason),
                cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.DelegationsRevoke)
        .WithName("RevokeAcademyDelegation");

        return group;
    }
}
