using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.Memberships;
using Cohesio.IAM.Application.Tenant.Memberships.Activate;
using Cohesio.IAM.Application.Tenant.Memberships.Create;
using Cohesio.IAM.Application.Tenant.Memberships.GetById;
using Cohesio.IAM.Application.Tenant.Memberships.List;
using Cohesio.IAM.Application.Tenant.Memberships.Reactivate;
using Cohesio.IAM.Application.Tenant.Memberships.Revoke;
using Cohesio.IAM.Application.Tenant.Memberships.Suspend;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Defines HTTP Minimal API endpoints for Tenant Membership management under <c>/api/v1/tenant-iam/memberships</c>.</summary>
public static class TenantMembershipEndpoints
{
    /// <summary>Maps Tenant Membership creation, retrieval, activation, suspension, reactivation, and revocation endpoints.</summary>
    public static RouteGroupBuilder MapTenantMembershipEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var group = tenantGroup.MapGroup("/memberships").WithTags("Tenant IAM - Memberships");

        group.MapPost("/", async (
            [FromBody] CreateTenantMembershipCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/memberships/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersManage)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.memberships.create")
        .WithName("CreateTenantMembership");

        group.MapGet("/", async (
            [FromQuery] Guid? tenantId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantMembershipsQuery(tenantId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersRead)
        .WithName("ListTenantMemberships");

        group.MapGet("/{membershipId:guid}", async (
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetTenantMembershipByIdQuery(membershipId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersRead)
        .WithName("GetTenantMembershipById");

        group.MapPost("/{membershipId:guid}/activate", async (
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivateTenantMembershipCommand(membershipId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersActivate)
        .WithName("ActivateTenantMembership");

        group.MapPost("/{membershipId:guid}/suspend", async (
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendTenantMembershipCommand(membershipId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersSuspend)
        .WithName("SuspendTenantMembership");

        group.MapPost("/{membershipId:guid}/reactivate", async (
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivateTenantMembershipCommand(membershipId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersActivate)
        .WithName("ReactivateTenantMembership");

        group.MapPost("/{membershipId:guid}/revoke", async (
            Guid membershipId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RevokeTenantMembershipCommand(membershipId, request?.Reason), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersRevoke)
        .WithName("RevokeTenantMembership");

        return group;
    }
}
