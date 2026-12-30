using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Infrastructure.Persistence;
using Cohesio.Catalog.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Cohesio.Catalog.Infrastructure.Tests;

/// <summary>Infrastructure tests verifying <see cref="CatalogDbContext"/> schema and <see cref="CatalogVersionReader"/>.</summary>
public sealed class CatalogInfrastructureTests
{
    [Fact]
    public async Task CatalogDbContext_uses_catalog_schema_and_reads_ordered_lessons_for_published_version()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var academyId = Guid.NewGuid();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        await using var db = new CatalogDbContext(new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase($"catalog-infra-{Guid.NewGuid():N}").Options);

        Assert.Equal("catalog", db.Model.GetDefaultSchema());

        var course = Course.Create(Guid.NewGuid(), academyId, "TS", "ts", null, null, null, null, CourseDifficultyLevel.Beginner, "en", CourseVisibility.Public, now, actor);
        var version = CourseVersion.CreateDraft(Guid.NewGuid(), academyId, course.Id, 1, null, now, actor);
        var sec = CurriculumSection.Create(Guid.NewGuid(), academyId, version.Id, "S1", null, 1, now, actor);
        var l1 = CurriculumLesson.Create(Guid.NewGuid(), academyId, version.Id, sec.Id, "L1", null, 10, true, 1, now, actor);
        var l2 = CurriculumLesson.Create(Guid.NewGuid(), academyId, version.Id, sec.Id, "L2", null, 15, false, 2, now, actor);
        version.Publish(1, 2, now, actor);

        db.Courses.Add(course);
        db.CourseVersions.Add(version);
        db.CurriculumSections.Add(sec);
        db.CurriculumLessons.AddRange(l2, l1);
        await db.SaveChangesAsync();

        var reader = new CatalogVersionReader(db);
        Assert.True(await reader.IsPublishedVersionAsync(academyId, course.Id, version.Id));
        var ordered = await reader.GetLessonIdsForVersionAsync(academyId, version.Id);
        Assert.Equal(new[] { l1.Id, l2.Id }, ordered);
    }
}
