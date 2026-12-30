using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.Accounts;
using Cohesio.IAM.Application.Tenant.Accounts.Activate;
using Cohesio.IAM.Application.Tenant.Accounts.Create;
using Cohesio.IAM.Application.Tenant.Accounts.Deactivate;
using Cohesio.IAM.Application.Tenant.Accounts.GetById;
using Cohesio.IAM.Application.Tenant.Accounts.List;
using Cohesio.IAM.Application.Tenant.Accounts.Reactivate;
using Cohesio.IAM.Application.Tenant.Accounts.Suspend;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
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
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/accounts/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersManage)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.accounts.create")
        .WithName("CreateTenantAccount");

        group.MapPost("/provision", async (
            [FromBody] ProvisionTenantAccountCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/accounts/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersInvite)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.accounts.provision")
        .WithName("ProvisionTenantAccount");

        group.MapGet("/", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantAccountsQuery(), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersRead)
        .WithName("ListTenantAccounts");

        group.MapGet("/{accountId:guid}", async (
            Guid accountId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetTenantAccountByIdQuery(accountId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersRead)
        .WithName("GetTenantAccountById");

        group.MapPost("/{accountId:guid}/activate", async (
            Guid accountId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivateTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersActivate)
        .WithName("ActivateTenantAccount");

        group.MapPost("/{accountId:guid}/suspend", async (
            Guid accountId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersSuspend)
        .WithName("SuspendTenantAccount");

        group.MapPost("/{accountId:guid}/reactivate", async (
            Guid accountId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivateTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersActivate)
        .WithName("ReactivateTenantAccount");

        group.MapPost("/{accountId:guid}/deactivate", async (
            Guid accountId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeactivateTenantAccountCommand(accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.MembersRevoke)
        .WithName("DeactivateTenantAccount");

        return group;
    }
}
