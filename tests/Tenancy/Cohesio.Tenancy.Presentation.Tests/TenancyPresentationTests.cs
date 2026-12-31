using System.Linq;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.Tenancy.Presentation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.Tenancy.Presentation.Tests;

/// <summary>Presentation tests verifying Tenancy Minimal API route registration and authorization metadata without Infrastructure dependencies.</summary>
public sealed class TenancyPresentationTests
{
    [Fact]
    public void MapTenancyEndpoints_registers_public_platform_and_tenant_routes_with_strict_di_validation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();

        using var app = builder.Build();
        app.MapTenancyEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routes = endpoints.Select(e => e.RoutePattern.RawText ?? string.Empty).ToList();

        Assert.Contains("/api/v1/public/academies/resolve", routes);
        Assert.Contains("/api/v1/public/academies/{academyId:guid}", routes);
        Assert.Contains("/api/platform/v1/tenants/", routes);
        Assert.Contains("/api/v1/tenant/academies/", routes);
        Assert.True(routes.Count >= 11);

        var resolveEndpoint = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/public/academies/resolve");
        Assert.NotNull(resolveEndpoint.Metadata.GetMetadata<IAllowAnonymous>());

        var profileEndpoint = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/public/academies/{academyId:guid}");
        Assert.NotNull(profileEndpoint.Metadata.GetMetadata<IAllowAnonymous>());

        var createTenant = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/tenants/" && e.DisplayName?.Contains("POST") == true);
        Assert.Contains(
            createTenant.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.PlatformPermission(PlatformPermissionCatalog.TenantsCreate));
    }
}
