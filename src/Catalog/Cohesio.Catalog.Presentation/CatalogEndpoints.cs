using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.Catalog.Application.Categories;
using Cohesio.Catalog.Application.Courses;
using Cohesio.Catalog.Application.Public;
using Cohesio.Catalog.Application.Versions;
using Cohesio.Catalog.Domain;
using Cohesio.IAM.Presentation.Authorization;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.Catalog.Presentation;

/// <summary>Thin Minimal API endpoints for the Academy-scoped Catalog &amp; Curriculum module dispatching strictly via MediatR <see cref="ISender"/>.</summary>
public static class CatalogEndpoints
{
    /// <summary>Maps public storefront and staff authoring endpoints for Catalog &amp; Curriculum.</summary>
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var pub = app.MapGroup("/api/v1/public/academies/{academyId:guid}/courses")
            .WithTags("Catalog - Public Storefront");

        pub.MapGet("/", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPublicCoursesQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .WithName("ListPublicAcademyCourses");

        pub.MapGet("/{slug}", async (Guid academyId, string slug, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPublicCourseDetailQuery(academyId, slug), ct);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .WithName("GetPublicAcademyCourseDetail");

        var staff = app.MapGroup("/api/v1/academy/catalog/academies/{academyId:guid}")
            .WithTags("Academy Catalog & Curriculum")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();

        staff.MapPost("/categories", async (Guid academyId, [FromBody] CreateCategoryCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/catalog/academies/{academyId}/categories/{id}");
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CategoriesManage)
        .WithName("CreateCourseCategory");

        staff.MapGet("/categories", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListCategoriesQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesRead)
        .WithName("ListCourseCategories");

        staff.MapPost("/courses", async (Guid academyId, [FromBody] CreateCourseCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/catalog/academies/{academyId}/courses/{id}");
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesManage)
        .WithIdempotency(IdempotencyScope.Academy, "catalog.courses.create")
        .WithName("CreateCatalogCourse");

        staff.MapGet("/courses", async (Guid academyId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListCoursesQuery(academyId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesRead)
        .WithName("ListCatalogCourses");

        staff.MapGet("/courses/{courseId:guid}", async (Guid academyId, Guid courseId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetCourseByIdQuery(academyId, courseId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesRead)
        .WithName("GetCatalogCourseById");

        staff.MapPost("/courses/{courseId:guid}/versions", async (Guid academyId, Guid courseId, [FromBody] CreateCourseDraftVersionCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, CourseId = courseId }, ct);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/catalog/academies/{academyId}/courses/{courseId}/versions/{id}");
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesManage)
        .WithName("CreateCourseDraftVersion");

        staff.MapGet("/courses/{courseId:guid}/versions/{versionId:guid}/curriculum", async (Guid academyId, Guid courseId, Guid versionId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetCourseVersionCurriculumQuery(academyId, courseId, versionId), ct);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesRead)
        .WithName("GetCourseVersionCurriculum");

        staff.MapPut("/courses/{courseId:guid}/versions/{versionId:guid}/curriculum", async (Guid academyId, Guid courseId, Guid versionId, [FromBody] UpdateDraftCurriculumCommand command, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId, CourseId = courseId, VersionId = versionId }, ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesManage)
        .WithName("UpdateDraftCourseCurriculum");

        staff.MapPost("/courses/{courseId:guid}/versions/{versionId:guid}/publish", async (Guid academyId, Guid courseId, Guid versionId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new PublishCourseVersionCommand(academyId, courseId, versionId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesPublish)
        .WithName("PublishCourseVersion");

        staff.MapPost("/courses/{courseId:guid}/archive", async (Guid academyId, Guid courseId, [FromServices] ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ArchiveCourseCommand(academyId, courseId), ct);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(CatalogPermissionCatalog.CoursesManage)
        .WithName("ArchiveCatalogCourse");

        return app;
    }
}
