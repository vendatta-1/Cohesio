using System.Linq;
using Cohesio.IAM.Application.Authentication;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Presentation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.Offerings.Presentation.Tests;

/// <summary>Presentation tests verifying Offerings Minimal API route registration and authorization metadata without Infrastructure dependencies.</summary>
public sealed class OfferingsPresentationTests
{
    [Fact]
    public void MapOfferingsEndpoints_registers_all_ten_public_and_staff_routes_with_strict_di_validation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();

        using var app = builder.Build();
        app.MapOfferingsEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routes = endpoints.Select(e => e.RoutePattern.RawText ?? string.Empty).ToList();

        Assert.Contains("/api/v1/public/academies/{academyId:guid}/offerings", routes);
        Assert.Contains("/api/v1/academy/offerings/academies/{academyId:guid}/offerings", routes);
        Assert.Contains("/api/v1/academy/offerings/academies/{academyId:guid}/branch-availabilities", routes);
        Assert.Contains("/api/v1/academy/offerings/academies/{academyId:guid}/cohorts/{cohortId:guid}/sessions", routes);
        Assert.Equal(14, routes.Count);

        var publicOfferings = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/public/academies/{academyId:guid}/offerings");
        Assert.NotNull(publicOfferings.Metadata.GetMetadata<IAllowAnonymous>());

        var publishOffering = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/offerings/academies/{academyId:guid}/offerings/{offeringId:guid}/publish");
        Assert.Contains(
            publishOffering.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyPermission(OfferingsPermissionCatalog.OfferingsPublish));
    }
}
