using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Learning.Domain;
using Xunit;

namespace Cohesio.Learning.Domain.Tests;

/// <summary>Unit tests for Learning &amp; Enrollment domain aggregates and completion invariants.</summary>
public sealed class LearningDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Enrollment_recalculates_progress_auto_completes_at_100_and_blocks_progress_after_withdraw()
    {
        var academyId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var actor = new ActorReference(accountId, ActorType.Human, IdentityContext.Academy, academyId);

        var enrollment = Enrollment.Create(Guid.NewGuid(), academyId, Guid.NewGuid(), accountId, null, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, actor);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);

        enrollment.RecalculateProgress(1, 2, Now.AddMinutes(5), actor);
        Assert.Equal(50m, enrollment.ProgressPercentage);
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);

        enrollment.RecalculateProgress(2, 2, Now.AddMinutes(10), actor);
        Assert.Equal(100m, enrollment.ProgressPercentage);
        Assert.Equal(EnrollmentStatus.Completed, enrollment.Status);
        Assert.NotNull(enrollment.CompletedAtUtc);

        enrollment.Withdraw(Now.AddMinutes(15), actor);
        Assert.Equal(EnrollmentStatus.Withdrawn, enrollment.Status);
        Assert.Throws<DomainRuleViolationException>(() => enrollment.RecalculateProgress(2, 2, Now.AddMinutes(20), actor));
    }
}
