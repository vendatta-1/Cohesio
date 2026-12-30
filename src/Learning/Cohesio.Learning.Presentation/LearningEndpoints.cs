using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.Learning.Application.Enrollments;
using Cohesio.Learning.Application.Progress;
using Cohesio.Learning.Application.Roster;
using Cohesio.Learning.Domain;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.Learning.Presentation;

/// <summary>Thin Minimal API endpoints for the Academy-scoped Learning &amp; Enrollment module dispatching strictly via MediatR <see cref="ISender"/>.</summary>
public static class LearningEndpoints
{
    /// <summary>Maps learner self-service enrollment/progress endpoints and staff cohort roster endpoints.</summary>
    public static IEndpointRouteBuilder MapLearningEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/academy/learning/academies/{academyId:guid}")
            .WithTags("Academy Learning & Enrollment")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        group.MapPost("/enrollments", async (Guid academyId, [FromBody] EnrollInCohortCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/learning/academies/{academyId}/enrollments/{id}");
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithIdempotency(IdempotencyScope.Academy, "learning.enrollments.create")
        .WithName("EnrollInCohort");

        group.MapGet("/my-enrollments", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListMyEnrollmentsQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("ListMyEnrollments");

        group.MapGet("/enrollments/{enrollmentId:guid}/progress", async (Guid academyId, Guid enrollmentId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetEnrollmentProgressQuery(academyId, enrollmentId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("GetEnrollmentProgress");

        group.MapPut("/enrollments/{enrollmentId:guid}/lessons/{lessonId:guid}/progress", async (Guid academyId, Guid enrollmentId, Guid lessonId, [FromBody] UpdateLessonProgressCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, EnrollmentId = enrollmentId, LessonId = lessonId }, ct);
            return result.ToOkOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("UpdateLessonProgress");

        group.MapPost("/enrollments/{enrollmentId:guid}/withdraw", async (Guid academyId, Guid enrollmentId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new WithdrawEnrollmentCommand(academyId, enrollmentId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated)
        .WithName("WithdrawEnrollment");

        group.MapGet("/cohorts/{cohortId:guid}/roster", async (Guid academyId, Guid cohortId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetCohortRosterQuery(academyId, cohortId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(LearningPermissionCatalog.EnrollmentsRead)
        .WithName("GetCohortRoster");

        return app;
    }
}
