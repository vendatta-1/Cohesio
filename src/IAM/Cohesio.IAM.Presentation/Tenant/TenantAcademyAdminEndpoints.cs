using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>
/// Defines Tenant-controlled HTTP Minimal API endpoints for inspecting and bootstrapping
/// Academy Administrators on Academies owned by the calling Tenant (or Platform governance actors).
/// </summary>
public static class TenantAcademyAdminEndpoints
{
    /// <summary>
    /// Maps <c>GET</c> and <c>POST /academies/{academyId:guid}/administrators</c> under the protected Tenant IAM group.
    /// The <c>{academyId:guid}</c> route segment enables per-Academy database resolution.
    /// </summary>
    public static RouteGroupBuilder MapTenantAcademyAdminEndpoints(this RouteGroupBuilder tenantProtected)
    {
        var group = tenantProtected.MapGroup("/academies/{academyId:guid}/administrators")
            .WithTags("Tenant IAM - Academy Administrators");

        group.MapGet("/", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListAcademyAdministratorsQuery(academyId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesAdministratorsRead)
        .WithName("ListAcademyAdministrators");

        group.MapPost("/", async (
            Guid academyId,
            [FromBody] BootstrapAcademyAdministratorCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/iam/academies/{academyId}/accounts/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesAdministratorsInvite)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.academies.administrators.bootstrap")
        .WithName("BootstrapAcademyAdministrator");

        return group;
    }
}
