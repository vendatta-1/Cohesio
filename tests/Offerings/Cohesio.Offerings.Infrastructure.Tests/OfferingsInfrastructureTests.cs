using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Infrastructure.Persistence;
using Cohesio.Offerings.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Cohesio.Offerings.Infrastructure.Tests;

/// <summary>Infrastructure tests verifying <see cref="OfferingsDbContext"/> schema and <see cref="OfferingCohortReader"/>.</summary>
public sealed class OfferingsInfrastructureTests
{
    [Fact]
    public async Task OfferingsDbContext_uses_offerings_schema_and_exposes_enrollable_cohort_snapshot()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var academyId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var versionId = Guid.NewGuid();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        await using var db = new OfferingsDbContext(new DbContextOptionsBuilder<OfferingsDbContext>()
            .UseInMemoryDatabase($"offerings-infra-{Guid.NewGuid():N}").Options);

        Assert.Equal("offerings", db.Model.GetDefaultSchema());

        var offering = CourseOffering.Create(Guid.NewGuid(), academyId, branchId, Guid.NewGuid(), versionId, "Q1", OfferingDeliveryMode.Hybrid, 100m, "USD", 40, now, actor);
        offering.Publish(now, actor);
        var cohort = Cohort.Create(Guid.NewGuid(), academyId, branchId, offering.Id, "C1", now.AddDays(1), now.AddDays(30), 15, "UTC", now, actor);
        cohort.Publish(now, actor);

        db.CourseOfferings.Add(offering);
        db.Cohorts.Add(cohort);
        await db.SaveChangesAsync();

        var reader = new OfferingCohortReader(db);
        var snap = await reader.GetCohortAsync(academyId, cohort.Id);
        Assert.NotNull(snap);
        Assert.True(snap!.IsOpenForEnrollment);
        Assert.Equal(15, snap.CapacityLimit);
        Assert.Equal(versionId, snap.CourseVersionId);
    }
}
