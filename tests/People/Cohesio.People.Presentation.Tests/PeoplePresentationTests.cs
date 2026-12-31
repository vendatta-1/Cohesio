using System.Linq;
using Cohesio.IAM.Application.Authentication;
using Cohesio.People.Domain;
using Cohesio.People.Presentation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.People.Presentation.Tests;

/// <summary>Presentation tests verifying People Minimal API route registration and authorization metadata without Infrastructure dependencies.</summary>
public sealed class PeoplePresentationTests
{
    [Fact]
    public void MapPeopleEndpoints_registers_all_seven_academy_people_routes_with_strict_di_validation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();

        using var app = builder.Build();
        app.MapPeopleEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routes = endpoints.Select(e => e.RoutePattern.RawText ?? string.Empty).ToList();

        Assert.Contains("/api/v1/academy/people/academies/{academyId:guid}/me", routes);
        Assert.Contains("/api/v1/academy/people/academies/{academyId:guid}/persons", routes);
        Assert.Contains("/api/v1/academy/people/academies/{academyId:guid}/persons/directory", routes);
        Assert.Contains("/api/v1/academy/people/academies/{academyId:guid}/persons/{personId:guid}", routes);
        Assert.Equal(9, routes.Count);

        var getMe = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/people/academies/{academyId:guid}/me" && e.DisplayName?.Contains("GET") == true);
        Assert.Contains(
            getMe.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyAuthenticated);

        var createPerson = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/people/academies/{academyId:guid}/persons" && e.DisplayName?.Contains("POST") == true);
        Assert.Contains(
            createPerson.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyPermission(PeoplePermissionCatalog.PersonsManage));
    }
}
