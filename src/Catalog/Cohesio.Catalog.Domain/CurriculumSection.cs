using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Ordered syllabus section inside a <see cref="CourseVersion"/>.</summary>
public sealed class CurriculumSection : AuditableGuidEntity
{
    private CurriculumSection() : base(Guid.Empty)
    {
        Title = string.Empty;
    }

    private CurriculumSection(Guid id, Guid academyId, Guid courseVersionId, string title, string? summary, int sortOrder) : base(id)
    {
        AcademyId = academyId;
        CourseVersionId = courseVersionId;
        Title = title;
        Summary = summary;
        SortOrder = sortOrder;
    }

    public Guid AcademyId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public string Title { get; private set; }
    public string? Summary { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Creates a new <see cref="CurriculumSection"/>.</summary>
    public static CurriculumSection Create(Guid id, Guid academyId, Guid courseVersionId, string title, string? summary, int sortOrder, DateTimeOffset nowUtc, ActorReference actor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var entity = new CurriculumSection(id, academyId, courseVersionId, title.Trim(), string.IsNullOrWhiteSpace(summary) ? null : summary.Trim(), sortOrder);
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
