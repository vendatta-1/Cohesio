using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.Permissions;
using Cohesio.IAM.Application.Academy.Roles;
using Cohesio.IAM.Application.Academy.Roles.AddPermission;
using Cohesio.IAM.Application.Academy.Roles.Create;
using Cohesio.IAM.Application.Academy.Roles.GetById;
using Cohesio.IAM.Application.Academy.Roles.List;
using Cohesio.IAM.Application.Academy.Roles.RemovePermission;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>Defines HTTP Minimal API endpoints for Academy Role management under <c>/api/v1/academy/iam</c>.</summary>
public static class AcademyRoleEndpoints
{
    /// <summary>Maps Academy role creation, lookup, and permission attachment endpoints.</summary>
    public static RouteGroupBuilder MapAcademyRoleEndpoints(this RouteGroupBuilder academyGroup)
    {
        var group = academyGroup.MapGroup("/academies/{academyId:guid}/roles").WithTags("Academy IAM - Roles");

        group.MapPost("/", async (
            Guid academyId,
            [FromBody] CreateAcademyRoleCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var scopedCommand = command with { AcademyId = academyId };
            var result = await sender.Send(scopedCommand, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/iam/academies/{academyId}/roles/{id}");
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesCreate)
        .WithIdempotency(IdempotencyScope.Academy, "academy.roles.create")
        .WithName("CreateAcademyRole");

        group.MapGet("/", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListAcademyRolesQuery(academyId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesRead)
        .WithName("ListAcademyRoles");

        group.MapGet("/{roleId:guid}", async (
            Guid academyId,
            Guid roleId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAcademyRoleByIdQuery(academyId, roleId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesRead)
        .WithName("GetAcademyRoleById");

        group.MapPost("/{roleId:guid}/permissions", async (
            Guid academyId,
            Guid roleId,
            [FromBody] AddRolePermissionRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AddPermissionToAcademyRoleCommand(academyId, roleId, request.PermissionCode),
                cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesPermissionsManage)
        .WithName("AddPermissionToAcademyRole");

        group.MapDelete("/{roleId:guid}/permissions/{permissionId:guid}", async (
            Guid academyId,
            Guid roleId,
            Guid permissionId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RemovePermissionFromAcademyRoleCommand(academyId, roleId, permissionId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesPermissionsManage)
        .WithName("RemovePermissionFromAcademyRole");

        academyGroup.MapGet("/academies/{academyId:guid}/permissions", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListAcademyPermissionsQuery(academyId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesRead)
        .WithTags("Academy IAM - Permissions")
        .WithName("ListAcademyPermissions");

        return group;
    }
}
