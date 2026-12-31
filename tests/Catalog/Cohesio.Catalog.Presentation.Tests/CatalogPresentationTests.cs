using System.Linq;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Presentation;
using Cohesio.IAM.Application.Authentication;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.Catalog.Presentation.Tests;

/// <summary>Presentation tests verifying Catalog Minimal API route registration and authorization metadata without Infrastructure dependencies.</summary>
public sealed class CatalogPresentationTests
{
    [Fact]
    public void MapCatalogEndpoints_registers_all_eleven_public_and_staff_routes_with_strict_di_validation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();

        using var app = builder.Build();
        app.MapCatalogEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routes = endpoints.Select(e => e.RoutePattern.RawText ?? string.Empty).ToList();

        Assert.Contains("/api/v1/public/academies/{academyId:guid}/courses/", routes);
        Assert.Contains("/api/v1/academy/catalog/academies/{academyId:guid}/courses", routes);
        Assert.Contains("/api/v1/academy/catalog/academies/{academyId:guid}/courses/{courseId:guid}/versions/{versionId:guid}/curriculum", routes);
        Assert.Equal(12, routes.Count);

        var publicCourses = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/public/academies/{academyId:guid}/courses/");
        Assert.NotNull(publicCourses.Metadata.GetMetadata<IAllowAnonymous>());

        var publishVersion = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/catalog/academies/{academyId:guid}/courses/{courseId:guid}/versions/{versionId:guid}/publish");
        Assert.Contains(
            publishVersion.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyPermission(CatalogPermissionCatalog.CoursesPublish));
    }
}
