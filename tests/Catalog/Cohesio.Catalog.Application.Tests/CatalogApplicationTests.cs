using System;
using System.Linq;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Courses;
using Cohesio.Catalog.Application.Dtos;
using Cohesio.Catalog.Application.Versions;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.Catalog.Application.Tests;

/// <summary>Application-layer tests for Catalog CQRS handlers and FluentValidation validators.</summary>
public sealed class CatalogApplicationTests
{
    [Fact]
    public void CreateCourseCommandValidator_enforces_slug_format()
    {
        var validator = new CreateCourseCommandValidator();
        Assert.False(validator.Validate(new CreateCourseCommand(Guid.NewGuid(), "Title", "Bad Slug!", null, null, null, null, CourseDifficultyLevel.Beginner, "en", CourseVisibility.Public)).IsValid);
        Assert.True(validator.Validate(new CreateCourseCommand(Guid.NewGuid(), "Title", "good-slug-101", null, null, null, null, CourseDifficultyLevel.Beginner, "en", CourseVisibility.Public)).IsValid);
    }

    [Fact]
    public async Task Authoring_and_publishing_course_version_enforces_immutability_and_sequential_versioning()
    {
        var academyId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddDbContext<CatalogDbContext>(o => o.UseInMemoryDatabase($"catalog-app-{Guid.NewGuid():N}"));
        services.AddCatalogApplication();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IActorContextAccessor>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        using var actorScope = accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId));

        var courseId = (await sender.Send(new CreateCourseCommand(academyId, "C#", "csharp-101", null, null, null, null, CourseDifficultyLevel.Beginner, "en", CourseVisibility.Public))).Value;
        var detail = await sender.Send(new GetCourseByIdQuery(academyId, courseId));
        var v1 = detail.Value.Versions.Single().Id;

        Assert.True((await sender.Send(new UpdateDraftCurriculumCommand(academyId, courseId, v1, ["Learn C#"], [new DraftSectionInput("S1", null, [new DraftLessonInput("L1", null, 10, true, null)])]))).IsSuccess);
        Assert.True((await sender.Send(new PublishCourseVersionCommand(academyId, courseId, v1))).IsSuccess);
        Assert.True((await sender.Send(new UpdateDraftCurriculumCommand(academyId, courseId, v1, [], []))).IsFailure);

        var v2 = await sender.Send(new CreateCourseDraftVersionCommand(academyId, courseId, "v2 draft"));
        Assert.True(v2.IsSuccess);
    }
}
