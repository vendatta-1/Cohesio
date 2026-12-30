using System.Linq;
using Cohesio.IAM.Application.Authentication;
using Cohesio.Learning.Domain;
using Cohesio.Learning.Presentation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.Learning.Presentation.Tests;

/// <summary>Presentation tests verifying Learning Minimal API route registration and authorization metadata without Infrastructure dependencies.</summary>
public sealed class LearningPresentationTests
{
    [Fact]
    public void MapLearningEndpoints_registers_all_six_enrollment_and_progress_routes_with_strict_di_validation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();

        using var app = builder.Build();
        app.MapLearningEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routes = endpoints.Select(e => e.RoutePattern.RawText ?? string.Empty).ToList();

        Assert.Contains("/api/v1/academy/learning/academies/{academyId:guid}/enrollments", routes);
        Assert.Contains("/api/v1/academy/learning/academies/{academyId:guid}/my-enrollments", routes);
        Assert.Equal(6, routes.Count);

        var enroll = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/learning/academies/{academyId:guid}/enrollments");
        Assert.Contains(
            enroll.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyAuthenticated);

        var roster = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/learning/academies/{academyId:guid}/cohorts/{cohortId:guid}/roster");
        Assert.Contains(
            roster.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyPermission(LearningPermissionCatalog.EnrollmentsRead));
    }
}
