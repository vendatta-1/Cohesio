using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Invoices;
using Cohesio.Billing.Application.Plans;
using Cohesio.Billing.Application.Subscriptions;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.Billing.Presentation;

/// <summary>Thin Minimal API endpoints for Subscription &amp; Billing dispatching strictly via MediatR <see cref="ISender"/>.</summary>
public static class BillingEndpoints
{
    /// <summary>Maps all public, Platform, and Tenant Billing endpoints.</summary>
    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/public/plans", async ([FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPublicPlansQuery(), ct);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .WithTags("Billing - Public Plans")
        .WithName("ListPublicPlans");

        var platformPlans = app.MapGroup("/api/platform/v1/billing/plans")
            .WithTags("Platform Billing - Plans")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        platformPlans.MapPost("/", async ([FromBody] CreatePlanCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/billing/plans/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.SubscriptionsManage)
        .WithIdempotency(IdempotencyScope.Platform, "billing.plans.create")
        .WithName("CreateBillingPlan");

        platformPlans.MapPost("/{planId:guid}/versions", async (Guid planId, [FromBody] PublishPlanVersionCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { PlanId = planId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/billing/plans/{planId}/versions/{id}");
        })
        .RequirePlatformPermission(PlatformPermissionCatalog.SubscriptionsManage)
        .WithName("PublishBillingPlanVersion");

        var tenantBilling = app.MapGroup("/api/v1/tenant/billing")
            .WithTags("Tenant Billing")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        tenantBilling.MapGet("/subscription", async ([FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetTenantSubscriptionQuery(), ct);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.BillingRead)
        .WithName("GetTenantSubscription");

        tenantBilling.MapGet("/usage", async ([FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetTenantBillingUsageQuery(), ct);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.BillingRead)
        .WithName("GetTenantBillingUsage");

        tenantBilling.MapPost("/subscribe", async ([FromBody] SubscribeTenantCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant/billing/subscription/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.BillingManage)
        .WithIdempotency(IdempotencyScope.Tenant, "billing.subscriptions.subscribe")
        .WithName("SubscribeTenantToPlan");

        tenantBilling.MapGet("/invoices", async ([FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListTenantInvoicesQuery(), ct);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.BillingInvoicesRead)
        .WithName("ListTenantInvoices");

        tenantBilling.MapPost("/payments", async ([FromBody] RecordPaymentCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant/billing/payments/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.BillingManage)
        .WithIdempotency(IdempotencyScope.Tenant, "billing.payments.record")
        .WithName("RecordTenantPayment");

        return app;
    }
}
