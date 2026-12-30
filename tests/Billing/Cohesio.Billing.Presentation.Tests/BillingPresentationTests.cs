using System.Linq;
using Cohesio.Billing.Presentation;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Domain.Tenant.Permissions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.Billing.Presentation.Tests;

/// <summary>Presentation tests verifying Billing Minimal API route registration and authorization metadata without Infrastructure dependencies.</summary>
public sealed class BillingPresentationTests
{
    [Fact]
    public void MapBillingEndpoints_registers_public_platform_and_tenant_routes_with_strict_di_validation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();

        using var app = builder.Build();
        app.MapBillingEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routes = endpoints.Select(e => e.RoutePattern.RawText ?? string.Empty).ToList();

        Assert.Contains("/api/v1/public/plans", routes);
        Assert.Contains("/api/platform/v1/billing/plans/", routes);
        Assert.Contains("/api/v1/tenant/billing/subscribe", routes);
        Assert.Contains("/api/v1/tenant/billing/usage", routes);
        Assert.Equal(8, routes.Count);

        var publicPlans = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/public/plans");
        Assert.NotNull(publicPlans.Metadata.GetMetadata<IAllowAnonymous>());

        var subscribe = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/tenant/billing/subscribe");
        Assert.Contains(
            subscribe.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.TenantPermission(TenantPermissionCatalog.BillingManage));
    }
}
