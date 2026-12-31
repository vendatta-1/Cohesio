using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.Tenancy.Application.Academies;
using Cohesio.Tenancy.Application.Branches;
using Cohesio.Tenancy.Application.Domains;
using Cohesio.Tenancy.Application.Tenants;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.Tenancy.Presentation;

/// <summary>Thin Minimal API endpoints for the Tenancy module dispatching strictly through MediatR <see cref="ISender"/>.</summary>
public static class TenancyEndpoints
{
    /// <summary>Maps all public, Platform, and Tenant Tenancy endpoints.</summary>
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/public/academies/resolve", async (
            [FromQuery] string hostname,
            [FromServices] ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new ResolveAcademyByHostnameQuery(hostname), ct);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .WithTags("Tenancy - Public Discovery")
        .WithName("ResolveAcademyByHostname");

        app.MapGet("/api/v1/public/academies/{academyId:guid}", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPublicAcademyProfileQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .WithTags("Tenancy - Public Discovery")
        .WithName("GetPublicAcademyProfile");

        var platformTenants = app.MapGroup("/api/platform/v1/tenants")
            .WithTags("Platform Tenancy - Tenants")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        platformTenants.MapPost("/", async (
            [FromBody] CreateTenantCommand command,
            [FromServices] ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/tenants/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.TenantsCreate)
        .WithIdempotency(IdempotencyScope.Platform, "tenancy.tenants.create")
        .WithName("CreateTenant");

        platformTenants.MapGet("/", async ([FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListTenantsQuery(), ct);
            return result.ToOkOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.TenantsView)
        .WithName("ListTenants");

        platformTenants.MapPost("/{tenantId:guid}/suspend", async (Guid tenantId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SuspendTenantCommand(tenantId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.TenantsSuspend)
        .WithName("SuspendTenant");

        platformTenants.MapPost("/{tenantId:guid}/reactivate", async (Guid tenantId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ReactivateTenantCommand(tenantId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.TenantsReactivate)
        .WithName("ReactivateTenant");

        var academies = app.MapGroup("/api/v1/tenant/academies")
            .WithTags("Tenancy - Academies & Branches")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        academies.MapPost("/", async ([FromBody] CreateAcademyCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant/academies/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesProvision)
        .WithIdempotency(IdempotencyScope.Tenant, "tenancy.academies.create")
        .WithName("CreateAcademy");

        academies.MapGet("/", async ([FromQuery] Guid? tenantId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListAcademiesQuery(tenantId), ct);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesRead)
        .WithName("ListAcademies");

        academies.MapPost("/{academyId:guid}/branches", async (
            Guid academyId,
            [FromBody] CreateBranchCommand command,
            [FromServices] ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant/academies/{academyId}/branches/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesManage)
        .WithIdempotency(IdempotencyScope.Tenant, "tenancy.branches.create")
        .WithName("CreateBranch");

        academies.MapGet("/{academyId:guid}/branches", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListBranchesQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesRead)
        .WithName("ListBranches");

        academies.MapPost("/{academyId:guid}/domains", async (
            Guid academyId,
            [FromBody] RegisterAcademyDomainCommand command,
            [FromServices] ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant/academies/{academyId}/domains/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.AcademiesManage)
        .WithName("RegisterAcademyDomain");

        app.MapGet("/api/v1/academy/tenancy/academies/{academyId:guid}/branches", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new ListBranchesQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithTags("Academy Tenancy - Branches")
        .AddEndpointFilter<RequestLoggingEndpointFilter>()
        .WithName("ListAcademyBranches");

        return app;
    }
}
