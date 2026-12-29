using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.Accounts;
using Cohesio.IAM.Application.Tenant.Accounts.Activate;
using Cohesio.IAM.Application.Tenant.Accounts.Create;
using Cohesio.IAM.Application.Tenant.Accounts.Deactivate;
using Cohesio.IAM.Application.Tenant.Accounts.GetById;
using Cohesio.IAM.Application.Tenant.Accounts.Reactivate;
using Cohesio.IAM.Application.Tenant.Accounts.Suspend;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Defines HTTP Minimal API endpoints for Tenant Account administration under <c>/api/v1/tenant-iam/accounts</c>.</summary>
public static class TenantAccountEndpoints
{
    /// <summary>Maps Tenant Account creation, retrieval, and lifecycle transition endpoints.</summary>
    public static RouteGroupBuilder MapTenantAccountEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var group = tenantGroup.MapGroup("/accounts").WithTags("Tenant IAM - Accounts");

        group.MapPost("/", async (
            [FromBody] CreateTenantAccountCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/accounts/{id}");
        }).WithName("CreateTenantAccount");

        group.MapGet("/{accountId:guid}", async (
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetTenantAccountByIdQuery(accountId), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("GetTenantAccountById");

        group.MapPost("/{accountId:guid}/activate", async (
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivateTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("ActivateTenantAccount");

        group.MapPost("/{accountId:guid}/suspend", async (
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("SuspendTenantAccount");

        group.MapPost("/{accountId:guid}/reactivate", async (
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivateTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("ReactivateTenantAccount");

        group.MapPost("/{accountId:guid}/deactivate", async (
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeactivateTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("DeactivateTenantAccount");

        return group;
    }
}
