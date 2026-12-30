using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.Permissions;
using Cohesio.IAM.Application.Tenant.Roles;
using Cohesio.IAM.Application.Tenant.Roles.AddPermission;
using Cohesio.IAM.Application.Tenant.Roles.Create;
using Cohesio.IAM.Application.Tenant.Roles.Deactivate;
using Cohesio.IAM.Application.Tenant.Roles.GetById;
using Cohesio.IAM.Application.Tenant.Roles.List;
using Cohesio.IAM.Application.Tenant.Roles.RemovePermission;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Defines HTTP Minimal API endpoints for Tenant Role management under <c>/api/v1/tenant-iam/roles</c>.</summary>
public static class TenantRoleEndpoints
{
    /// <summary>Maps Tenant Role creation, retrieval, permission management, and deactivation endpoints.</summary>
    public static RouteGroupBuilder MapTenantRoleEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var group = tenantGroup.MapGroup("/roles").WithTags("Tenant IAM - Roles");

        group.MapPost("/", async (
            [FromBody] CreateTenantRoleCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/roles/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesManage)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.roles.create")
        .WithName("CreateTenantRole");

        group.MapGet("/", async (
            [FromQuery] Guid? tenantId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantRolesQuery(tenantId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesRead)
        .WithName("ListTenantRoles");

        group.MapGet("/{roleId:guid}", async (
            Guid roleId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetTenantRoleByIdQuery(roleId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesRead)
        .WithName("GetTenantRoleById");

        group.MapPost("/{roleId:guid}/permissions", async (
            Guid roleId,
            [FromBody] AddRolePermissionRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new AddPermissionToTenantRoleCommand(roleId, request.PermissionCode), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesManage)
        .WithName("AddPermissionToTenantRole");

        group.MapDelete("/{roleId:guid}/permissions/{permissionId:guid}", async (
            Guid roleId,
            Guid permissionId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RemovePermissionFromTenantRoleCommand(roleId, permissionId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesManage)
        .WithName("RemovePermissionFromTenantRole");

        group.MapPost("/{roleId:guid}/deactivate", async (
            Guid roleId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeactivateTenantRoleCommand(roleId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesManage)
        .WithName("DeactivateTenantRole");

        tenantGroup.MapGet("/permissions", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantPermissionsQuery(), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesRead)
        .WithTags("Tenant IAM - Permissions")
        .WithName("ListTenantPermissions");

        return group;
    }
}
