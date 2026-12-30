using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Ordered lesson inside a <see cref="CurriculumSection"/>.</summary>
public sealed class CurriculumLesson : AuditableGuidEntity
{
    private CurriculumLesson() : base(Guid.Empty)
    {
        Title = string.Empty;
    }

    private CurriculumLesson(Guid id, Guid academyId, Guid courseVersionId, Guid sectionId, string title, string? summary, int? estimatedDurationMinutes, bool isPreviewable, int sortOrder) : base(id)
    {
        AcademyId = academyId;
        CourseVersionId = courseVersionId;
        SectionId = sectionId;
        Title = title;
        Summary = summary;
        EstimatedDurationMinutes = estimatedDurationMinutes;
        IsPreviewable = isPreviewable;
        SortOrder = sortOrder;
    }

    public Guid AcademyId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public Guid SectionId { get; private set; }
    public string Title { get; private set; }
    public string? Summary { get; private set; }
    public int? EstimatedDurationMinutes { get; private set; }
    public bool IsPreviewable { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Creates a new <see cref="CurriculumLesson"/>.</summary>
    public static CurriculumLesson Create(Guid id, Guid academyId, Guid courseVersionId, Guid sectionId, string title, string? summary, int? estimatedDurationMinutes, bool isPreviewable, int sortOrder, DateTimeOffset nowUtc, ActorReference actor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var entity = new CurriculumLesson(id, academyId, courseVersionId, sectionId, title.Trim(), string.IsNullOrWhiteSpace(summary) ? null : summary.Trim(), estimatedDurationMinutes, isPreviewable, sortOrder);
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
