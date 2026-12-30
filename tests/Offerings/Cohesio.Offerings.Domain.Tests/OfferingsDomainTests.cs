using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Offerings.Domain;
using Xunit;

namespace Cohesio.Offerings.Domain.Tests;

/// <summary>Unit tests for Course Offerings domain aggregates and invariants.</summary>
public sealed class OfferingsDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Offering_Cohort_and_Session_enforce_non_negative_pricing_dates_and_publish_state()
    {
        var academyId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        Assert.Throws<DomainRuleViolationException>(() =>
            CourseOffering.Create(Guid.NewGuid(), academyId, branchId, Guid.NewGuid(), Guid.NewGuid(), "Bad", OfferingDeliveryMode.LiveOnline, -10m, "USD", 10, Now, actor));

        var offering = CourseOffering.Create(Guid.NewGuid(), academyId, branchId, Guid.NewGuid(), Guid.NewGuid(), "React Q1", OfferingDeliveryMode.Hybrid, 199m, "usd", 30, Now, actor);
        Assert.Equal("USD", offering.Currency);
        offering.Publish(Now, actor);
        Assert.Throws<DomainRuleViolationException>(() => offering.Publish(Now, actor));

        Assert.Throws<DomainRuleViolationException>(() =>
            Cohort.Create(Guid.NewGuid(), academyId, branchId, offering.Id, "Bad Dates", Now.AddDays(5), Now.AddDays(1), 10, "UTC", Now, actor));

        var cohort = Cohort.Create(Guid.NewGuid(), academyId, branchId, offering.Id, "Cohort A", Now.AddDays(1), Now.AddDays(30), 20, "UTC", Now, actor);
        cohort.Publish(Now, actor);
        Assert.Equal(OfferingStatus.Published, cohort.Status);

        Assert.Throws<DomainRuleViolationException>(() =>
            ScheduledSession.Create(Guid.NewGuid(), academyId, cohort.Id, "Bad Session", Now.AddHours(2), Now.AddHours(1), null, null, Now, actor));
    }
}
