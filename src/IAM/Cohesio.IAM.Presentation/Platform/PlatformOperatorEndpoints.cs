using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Application.Platform.Operators;
using Cohesio.IAM.Application.Platform.Operators.Activate;
using Cohesio.IAM.Application.Platform.Operators.Create;
using Cohesio.IAM.Application.Platform.Operators.Deactivate;
using Cohesio.IAM.Application.Platform.Operators.GetById;
using Cohesio.IAM.Application.Platform.Operators.List;
using Cohesio.IAM.Application.Platform.Operators.Reactivate;
using Cohesio.IAM.Application.Platform.Operators.Suspend;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Defines HTTP Minimal API endpoints for Platform Operator administration under <c>/api/platform/v1/operators</c>.
/// </summary>
public static class PlatformOperatorEndpoints
{
    /// <summary>Maps Platform Operator creation, credential-aware provisioning, query, and lifecycle transition endpoints.</summary>
    public static RouteGroupBuilder MapPlatformOperatorEndpoints(this RouteGroupBuilder platformGroup)
    {
        var group = platformGroup.MapGroup("/operators").WithTags("Platform IAM - Operators");

        group.MapPost("/", async (
            [FromBody] CreatePlatformOperatorCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/operators/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsCreate)
        .WithIdempotency(IdempotencyScope.Platform, "platform.operators.create")
        .WithName("CreatePlatformOperator");

        group.MapPost("/provision", async (
            [FromBody] ProvisionPlatformOperatorCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/operators/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsCreate)
        .WithIdempotency(IdempotencyScope.Platform, "platform.operators.provision")
        .WithName("ProvisionPlatformOperator");

        group.MapGet("/", async (
            [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] PlatformOperatorStatus? status,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var pagination = new PaginationRequest(pageNumber <= 0 ? 1 : pageNumber, pageSize <= 0 ? 20 : pageSize);
            var result = await sender.Send(new ListPlatformOperatorsQuery(pagination, status), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsView)
        .WithName("ListPlatformOperators");

        group.MapGet("/{operatorId:guid}", async (
            Guid operatorId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetPlatformOperatorByIdQuery(operatorId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsView)
        .WithName("GetPlatformOperatorById");

        group.MapPost("/{operatorId:guid}/activate", async (
            Guid operatorId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivatePlatformOperatorCommand(operatorId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsActivate)
        .WithName("ActivatePlatformOperator");

        group.MapPost("/{operatorId:guid}/suspend", async (
            Guid operatorId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendPlatformOperatorCommand(operatorId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsSuspend)
        .WithName("SuspendPlatformOperator");

        group.MapPost("/{operatorId:guid}/reactivate", async (
            Guid operatorId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivatePlatformOperatorCommand(operatorId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsReactivate)
        .WithName("ReactivatePlatformOperator");

        group.MapPost("/{operatorId:guid}/deactivate", async (
            Guid operatorId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeactivatePlatformOperatorCommand(operatorId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.OperatorsDeactivate)
        .WithName("DeactivatePlatformOperator");

        return group;
    }
}
