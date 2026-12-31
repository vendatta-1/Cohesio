using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.Offerings.Application.Availability;
using Cohesio.Offerings.Application.Cohorts;
using Cohesio.Offerings.Application.CourseOfferings;
using Cohesio.Offerings.Application.Instructors;
using Cohesio.Offerings.Application.Public;
using Cohesio.Offerings.Domain;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.Offerings.Presentation;

/// <summary>Thin Minimal API endpoints for the Academy-scoped Course Offerings module dispatching strictly via MediatR <see cref="ISender"/>.</summary>
public static class OfferingsEndpoints
{
    /// <summary>Maps public storefront and staff management endpoints for Course Offerings, Cohorts, and Sessions.</summary>
    public static IEndpointRouteBuilder MapOfferingsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/public/academies/{academyId:guid}/offerings", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPublicOfferingsQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .WithTags("Offerings - Public Storefront")
        .WithName("ListPublicAcademyOfferings");

        var staff = app.MapGroup("/api/v1/academy/offerings/academies/{academyId:guid}")
            .WithTags("Academy Course Offerings")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        staff.MapGet("/branch-availabilities", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListBranchAvailabilitiesQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsRead)
        .WithName("ListBranchCourseAvailabilities");

        staff.MapPost("/branch-availabilities", async (Guid academyId, [FromBody] RequestBranchAvailabilityCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/offerings/academies/{academyId}/branch-availabilities/{id}");
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsManage)
        .WithName("RequestBranchCourseAvailability");

        staff.MapPost("/branch-availabilities/{availabilityId:guid}/approve", async (Guid academyId, Guid availabilityId, [FromBody] ApproveBranchAvailabilityCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, AvailabilityId = availabilityId }, ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.AvailabilityApprove)
        .WithName("ApproveBranchCourseAvailability");

        staff.MapPost("/offerings", async (Guid academyId, [FromBody] CreateCourseOfferingCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/offerings/academies/{academyId}/offerings/{id}");
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsManage)
        .WithIdempotency(IdempotencyScope.Academy, "offerings.offerings.create")
        .WithName("CreateCourseOffering");

        staff.MapGet("/offerings", async (Guid academyId, [FromQuery] Guid? branchId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListCourseOfferingsQuery(academyId, branchId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsRead)
        .WithName("ListCourseOfferings");

        staff.MapPost("/offerings/{offeringId:guid}/publish", async (Guid academyId, Guid offeringId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new PublishCourseOfferingCommand(academyId, offeringId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsPublish)
        .WithName("PublishCourseOffering");

        staff.MapGet("/offerings/{offeringId:guid}/instructors", async (Guid academyId, Guid offeringId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListOfferingInstructorsQuery(academyId, offeringId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsRead)
        .WithName("ListOfferingInstructors");

        staff.MapPost("/offerings/{offeringId:guid}/instructors", async (Guid academyId, Guid offeringId, [FromBody] AssignOfferingInstructorCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, OfferingId = offeringId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/offerings/academies/{academyId}/offerings/{offeringId}/instructors/{id}");
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsManage)
        .WithName("AssignOfferingInstructor");

        staff.MapGet("/offerings/{offeringId:guid}/cohorts", async (Guid academyId, Guid offeringId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListOfferingCohortsQuery(academyId, offeringId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsRead)
        .WithName("ListOfferingCohorts");

        staff.MapPost("/offerings/{offeringId:guid}/cohorts", async (Guid academyId, Guid offeringId, [FromBody] CreateCohortCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, OfferingId = offeringId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/offerings/academies/{academyId}/cohorts/{id}");
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.CohortsManage)
        .WithIdempotency(IdempotencyScope.Academy, "offerings.cohorts.create")
        .WithName("CreateOfferingCohort");

        staff.MapPost("/cohorts/{cohortId:guid}/publish", async (Guid academyId, Guid cohortId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new PublishCohortCommand(academyId, cohortId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.OfferingsPublish)
        .WithName("PublishOfferingCohort");

        staff.MapGet("/cohorts/{cohortId:guid}/sessions", async (Guid academyId, Guid cohortId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListCohortSessionsQuery(academyId, cohortId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("ListCohortSessions");

        staff.MapPost("/cohorts/{cohortId:guid}/sessions", async (Guid academyId, Guid cohortId, [FromBody] ScheduleCohortSessionCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, CohortId = cohortId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/offerings/academies/{academyId}/cohorts/{cohortId}/sessions/{id}");
        })
        .RequireAcademyPermission(OfferingsPermissionCatalog.CohortsManage)
        .WithName("ScheduleCohortSession");

        return app;
    }
}
