using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.People.Application.Associations;
using Cohesio.People.Application.Persons;
using Cohesio.People.Application.Profiles;
using Cohesio.People.Application.Self;
using Cohesio.People.Domain;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.People.Presentation;

/// <summary>Thin Minimal API endpoints for the Academy-scoped People module dispatching strictly via MediatR <see cref="ISender"/>.</summary>
public static class PeopleEndpoints
{
    /// <summary>Maps all Academy People endpoints (self-service profiles + staff person/profile management).</summary>
    public static IEndpointRouteBuilder MapPeopleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/academy/people/academies/{academyId:guid}")
            .WithTags("Academy People")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        group.MapGet("/me", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetMyAcademyProfileQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("GetMyAcademyProfile");

        group.MapPut("/me", async (Guid academyId, [FromBody] UpsertMyAcademyProfileCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("UpsertMyAcademyProfile");

        group.MapPost("/persons", async (Guid academyId, [FromBody] CreatePersonCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/people/academies/{academyId}/persons/{id}");
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.PersonsManage)
        .WithIdempotency(IdempotencyScope.Academy, "people.persons.create")
        .WithName("CreateAcademyPerson");

        group.MapGet("/persons", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPersonsQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.PersonsRead)
        .WithName("ListAcademyPersons");

        group.MapGet("/persons/directory", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPeopleDirectoryQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.PersonsRead)
        .WithName("ListAcademyPeopleDirectory");

        group.MapGet("/persons/{personId:guid}", async (Guid academyId, Guid personId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPersonDetailQuery(academyId, personId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.PersonsRead)
        .WithName("GetAcademyPersonDetail");

        group.MapPut("/persons/{personId:guid}/student-profile", async (Guid academyId, Guid personId, [FromBody] UpsertStudentProfileCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, PersonId = personId }, ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.ProfilesManage)
        .WithName("UpsertStudentProfile");

        group.MapPut("/persons/{personId:guid}/instructor-profile", async (Guid academyId, Guid personId, [FromBody] UpsertInstructorProfileCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, PersonId = personId }, ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.ProfilesManage)
        .WithName("UpsertInstructorProfile");

        group.MapPost("/persons/{personId:guid}/link-account", async (Guid academyId, Guid personId, [FromBody] LinkPersonToAccountCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, PersonId = personId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/people/academies/{academyId}/persons/{personId}/associations/{id}");
        })
        .RequireAcademyPermission(PeoplePermissionCatalog.PersonsManage)
        .WithName("LinkPersonToAcademyAccount");

        return app;
    }
}
