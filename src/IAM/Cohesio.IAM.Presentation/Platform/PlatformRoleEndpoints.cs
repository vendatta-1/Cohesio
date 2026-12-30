using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Platform.Permissions;
using Cohesio.IAM.Application.Platform.Roles;
using Cohesio.IAM.Application.Platform.Roles.AddPermission;
using Cohesio.IAM.Application.Platform.Roles.Create;
using Cohesio.IAM.Application.Platform.Roles.Deactivate;
using Cohesio.IAM.Application.Platform.Roles.GetById;
using Cohesio.IAM.Application.Platform.Roles.List;
using Cohesio.IAM.Application.Platform.Roles.Reactivate;
using Cohesio.IAM.Application.Platform.Roles.RemovePermission;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Defines HTTP Minimal API endpoints for Platform Role and permission composition management under <c>/api/platform/v1/roles</c>.
/// </summary>
public static class PlatformRoleEndpoints
{
    /// <summary>Maps Platform Role creation, listing, detail, permission composition, and lifecycle endpoints.</summary>
    public static RouteGroupBuilder MapPlatformRoleEndpoints(this RouteGroupBuilder platformGroup)
    {
        var group = platformGroup.MapGroup("/roles").WithTags("Platform IAM - Roles");

        group.MapPost("/", async (
            [FromBody] CreatePlatformRoleCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/roles/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesCreate)
        .WithIdempotency(IdempotencyScope.Platform, "platform.roles.create")
        .WithName("CreatePlatformRole");

        group.MapGet("/", async (
            [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] PlatformRoleStatus? status,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var pagination = new PaginationRequest(pageNumber <= 0 ? 1 : pageNumber, pageSize <= 0 ? 20 : pageSize);
            var result = await sender.Send(new ListPlatformRolesQuery(pagination, status), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesView)
        .WithName("ListPlatformRoles");

        group.MapGet("/{roleId:guid}", async (
            Guid roleId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetPlatformRoleByIdQuery(roleId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesView)
        .WithName("GetPlatformRoleById");

        group.MapPost("/{roleId:guid}/permissions", async (
            Guid roleId,
            [FromBody] AddRolePermissionRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AddPermissionToPlatformRoleCommand(roleId, request.PermissionCode, request.AssignedByOperatorId),
                cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesPermissionsManage)
        .WithName("AddPermissionToPlatformRole");

        group.MapDelete("/{roleId:guid}/permissions/{permissionId:guid}", async (
            Guid roleId,
            Guid permissionId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RemovePermissionFromPlatformRoleCommand(roleId, permissionId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesPermissionsManage)
        .WithName("RemovePermissionFromPlatformRole");

        group.MapPost("/{roleId:guid}/deactivate", async (
            Guid roleId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeactivatePlatformRoleCommand(roleId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesDeactivate)
        .WithName("DeactivatePlatformRole");

        group.MapPost("/{roleId:guid}/reactivate", async (
            Guid roleId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivatePlatformRoleCommand(roleId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesUpdate)
        .WithName("ReactivatePlatformRole");

        platformGroup.MapGet("/permissions", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListPlatformPermissionsQuery(), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.RolesView)
        .WithTags("Platform IAM - Permissions")
        .WithName("ListPlatformPermissions");

        return group;
    }
}
