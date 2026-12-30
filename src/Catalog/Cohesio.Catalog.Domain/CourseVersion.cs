using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Immutable-once-published syllabus version of a <see cref="Course"/>.</summary>
public sealed class CourseVersion : AuditableGuidEntity
{
    private CourseVersion() : base(Guid.Empty)
    {
    }

    private CourseVersion(Guid id, Guid academyId, Guid courseId, int versionNumber, string? changeSummary) : base(id)
    {
        AcademyId = academyId;
        CourseId = courseId;
        VersionNumber = versionNumber;
        ChangeSummary = changeSummary;
        Status = CourseVersionStatus.Draft;
    }

    public Guid AcademyId { get; private set; }
    public Guid CourseId { get; private set; }
    public int VersionNumber { get; private set; }
    public CourseVersionStatus Status { get; private set; }
    public string? ChangeSummary { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    /// <summary>Creates a new Draft <see cref="CourseVersion"/>.</summary>
    public static CourseVersion CreateDraft(Guid id, Guid academyId, Guid courseId, int versionNumber, string? changeSummary, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (versionNumber <= 0)
            throw new DomainRuleViolationException("VersionNumber must be positive.");

        var version = new CourseVersion(id, academyId, courseId, versionNumber, string.IsNullOrWhiteSpace(changeSummary) ? null : changeSummary.Trim());
        version.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return version;
    }

    /// <summary>Seals and publishes this version; once published, its curriculum cannot be mutated in place.</summary>
    public void Publish(int sectionCount, int lessonCount, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status != CourseVersionStatus.Draft)
            throw new DomainRuleViolationException("Only Draft course versions can be published.");
        if (sectionCount <= 0 || lessonCount <= 0)
            throw new DomainRuleViolationException("A CourseVersion must contain at least one section and one lesson before publishing.");

        Status = CourseVersionStatus.Published;
        PublishedAtUtc = nowUtc.ToUniversalTime();
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }

    /// <summary>Throws if this version is no longer editable.</summary>
    public void EnsureDraft()
    {
        if (Status != CourseVersionStatus.Draft)
            throw new DomainRuleViolationException("Published or Archived CourseVersions are immutable. Create a new draft version instead.");
    }
}
