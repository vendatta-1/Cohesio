using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.Delegations;
using Cohesio.IAM.Application.Tenant.Delegations.Create;
using Cohesio.IAM.Application.Tenant.Delegations.Revoke;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Defines HTTP Minimal API endpoints for Tenant delegation management under <c>/api/v1/tenant-iam/delegations</c>.</summary>
public static class TenantDelegationEndpoints
{
    /// <summary>Maps Tenant delegation creation and revocation endpoints.</summary>
    public static RouteGroupBuilder MapTenantDelegationEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var group = tenantGroup.MapGroup("/delegations").WithTags("Tenant IAM - Delegations");

        group.MapPost("/", async (
            [FromBody] CreateTenantDelegationCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/delegations/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.DelegationsCreate)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.delegations.create")
        .WithName("CreateTenantDelegation");

        group.MapPost("/{delegationId:guid}/revoke", async (
            Guid delegationId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RevokeTenantDelegationCommand(delegationId, request?.Reason), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.DelegationsRevoke)
        .WithName("RevokeTenantDelegation");

        return group;
    }
}
