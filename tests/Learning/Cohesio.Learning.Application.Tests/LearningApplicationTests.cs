using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Enrollments;
using Cohesio.Learning.Application.Progress;
using Cohesio.Learning.Domain;
using Cohesio.Learning.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.Learning.Application.Tests;

/// <summary>Application-layer tests for Learning CQRS handlers (capacity ceiling, duplicate enrollment, and progress).</summary>
public sealed class LearningApplicationTests
{
    [Fact]
    public async Task EnrollInCohort_enforces_capacity_ceiling_and_rejects_unknown_lesson_progress()
    {
        var academyId = Guid.NewGuid();
        var cohortId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var lessonId = Guid.NewGuid();

        var snap = new EnrollableCohortSnapshot(cohortId, Guid.NewGuid(), academyId, Guid.NewGuid(), Guid.NewGuid(), versionId, CapacityLimit: 1, IsOpenForEnrollment: true);

        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddDbContext<LearningDbContext>(o => o.UseInMemoryDatabase($"learning-app-{Guid.NewGuid():N}"));
        services.AddLearningApplication();
        services.AddScoped<ILearningRepository, LearningRepository>();
        services.AddScoped<ILearningUnitOfWork, LearningUnitOfWork>();
        services.AddSingleton<IOfferingCohortReader>(new StubOfferingCohortReader(snap));
        services.AddSingleton<ICatalogVersionReader>(new StubLearningCatalogReader([lessonId]));

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IActorContextAccessor>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        // Learner 1 enrolls successfully
        using (accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId)))
        {
            var enroll1 = await sender.Send(new EnrollInCohortCommand(academyId, cohortId));
            Assert.True(enroll1.IsSuccess);

            // Unknown lesson rejected
            var badLesson = await sender.Send(new UpdateLessonProgressCommand(academyId, enroll1.Value, Guid.NewGuid(), LessonProgressStatus.Completed, 60));
            Assert.True(badLesson.IsFailure);
        }

        // Learner 2 blocked by capacity ceiling = 1
        using var learner2Scope = accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId));
        var enroll2 = await sender.Send(new EnrollInCohortCommand(academyId, cohortId));
        Assert.True(enroll2.IsFailure);
    }
}
