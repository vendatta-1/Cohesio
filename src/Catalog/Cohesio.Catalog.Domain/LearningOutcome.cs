using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Ordered learning outcome attached to a <see cref="CourseVersion"/>.</summary>
public sealed class LearningOutcome : AuditableGuidEntity
{
    private LearningOutcome() : base(Guid.Empty)
    {
        Statement = string.Empty;
    }

    private LearningOutcome(Guid id, Guid academyId, Guid courseVersionId, string statement, int sortOrder) : base(id)
    {
        AcademyId = academyId;
        CourseVersionId = courseVersionId;
        Statement = statement;
        SortOrder = sortOrder;
    }

    public Guid AcademyId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public string Statement { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Creates a new <see cref="LearningOutcome"/>.</summary>
    public static LearningOutcome Create(Guid id, Guid academyId, Guid courseVersionId, string statement, int sortOrder, DateTimeOffset nowUtc, ActorReference actor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statement);
        var entity = new LearningOutcome(id, academyId, courseVersionId, statement.Trim(), sortOrder);
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
