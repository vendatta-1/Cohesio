using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Defines Platform-controlled HTTP Minimal API endpoints for inspecting and bootstrapping
/// Tenant Administrators for any customer Tenant.
/// </summary>
public static class PlatformTenantAdminEndpoints
{
    /// <summary>
    /// Maps <c>GET</c> and <c>POST /tenants/{tenantId:guid}/administrators</c> under the protected Platform IAM group.
    /// </summary>
    public static RouteGroupBuilder MapPlatformTenantAdminEndpoints(this RouteGroupBuilder platformProtected)
    {
        var group = platformProtected.MapGroup("/tenants/{tenantId:guid}/administrators")
            .WithTags("Platform IAM - Tenant Administrators");

        group.MapGet("/", async (
            Guid tenantId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantAdministratorsQuery(tenantId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.TenantsView)
        .WithName("ListTenantAdministrators");

        group.MapPost("/", async (
            Guid tenantId,
            [FromBody] BootstrapTenantAdministratorCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { TenantId = tenantId }, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/accounts/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.TenantsManage)
        .WithIdempotency(IdempotencyScope.Platform, "platform.tenants.administrators.bootstrap")
        .WithName("BootstrapTenantAdministrator");

        return group;
    }
}
