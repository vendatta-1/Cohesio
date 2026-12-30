using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Learning.Domain;
using Cohesio.Learning.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Cohesio.Learning.Infrastructure.Tests;

/// <summary>Infrastructure tests verifying <see cref="LearningDbContext"/> schema and <see cref="LearningRepository"/>.</summary>
public sealed class LearningInfrastructureTests
{
    [Fact]
    public async Task LearningDbContext_uses_learning_schema_and_counts_active_enrollments()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var academyId = Guid.NewGuid();
        var cohortId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var actor = new ActorReference(accountId, ActorType.Human, IdentityContext.Academy, academyId);

        await using var db = new LearningDbContext(new DbContextOptionsBuilder<LearningDbContext>()
            .UseInMemoryDatabase($"learning-infra-{Guid.NewGuid():N}").Options);

        Assert.Equal("learning", db.Model.GetDefaultSchema());
        Assert.NotNull(db.Model.FindEntityType(typeof(Enrollment)));
        Assert.NotNull(db.Model.FindEntityType(typeof(LessonProgress)));

        var repo = new LearningRepository(db);
        var enrollment = Enrollment.Create(Guid.NewGuid(), academyId, Guid.NewGuid(), accountId, null, Guid.NewGuid(), cohortId, Guid.NewGuid(), Guid.NewGuid(), now, actor);
        await repo.AddEnrollmentAsync(enrollment);
        await db.SaveChangesAsync();

        Assert.True(await repo.HasActiveEnrollmentAsync(academyId, cohortId, accountId));
        Assert.Equal(1, await repo.CountActiveEnrollmentsAsync(academyId, cohortId));

        enrollment.Withdraw(now.AddMinutes(5), actor);
        await db.SaveChangesAsync();
        Assert.Equal(0, await repo.CountActiveEnrollmentsAsync(academyId, cohortId));
    }
}
