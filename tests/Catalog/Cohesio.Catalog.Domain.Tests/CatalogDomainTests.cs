using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Catalog.Domain;
using Xunit;

namespace Cohesio.Catalog.Domain.Tests;

/// <summary>Unit tests for Catalog &amp; Curriculum domain aggregates and immutability invariants.</summary>
public sealed class CatalogDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CourseVersion_requires_sections_and_lessons_before_publish_and_becomes_immutable()
    {
        var academyId = Guid.NewGuid();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);
        var course = Course.Create(Guid.NewGuid(), academyId, "React 101", "react-101", "Sum", "Desc", null, null, CourseDifficultyLevel.Beginner, "en", CourseVisibility.Public, Now, actor);
        var version = CourseVersion.CreateDraft(Guid.NewGuid(), academyId, course.Id, 1, "Initial", Now, actor);

        Assert.Throws<DomainRuleViolationException>(() => version.Publish(0, 0, Now, actor));

        version.Publish(1, 2, Now, actor);
        course.MarkPublished(version.Id, Now, actor);

        Assert.Equal(CourseVersionStatus.Published, version.Status);
        Assert.Equal(CourseStatus.Published, course.Status);
        Assert.Equal(version.Id, course.ActivePublishedVersionId);
        Assert.Throws<DomainRuleViolationException>(() => version.EnsureDraft());
        Assert.Throws<DomainRuleViolationException>(() => version.Publish(1, 2, Now, actor));
    }
}
