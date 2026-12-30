using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Hierarchical Academy-scoped taxonomy category used to classify courses.</summary>
public sealed class CourseCategory : AuditableGuidEntity
{
    private CourseCategory() : base(Guid.Empty)
    {
        Name = string.Empty;
        Slug = string.Empty;
    }

    private CourseCategory(Guid id, Guid academyId, string name, string slug, string? description, Guid? parentCategoryId, int sortOrder) : base(id)
    {
        AcademyId = academyId;
        Name = name;
        Slug = slug;
        Description = description;
        ParentCategoryId = parentCategoryId;
        SortOrder = sortOrder;
        IsActive = true;
    }

    public Guid AcademyId { get; private set; }
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string? Description { get; private set; }
    public Guid? ParentCategoryId { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Creates a new active <see cref="CourseCategory"/>.</summary>
    public static CourseCategory Create(Guid id, Guid academyId, string name, string slug, string? description, Guid? parentCategoryId, int sortOrder, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var entity = new CourseCategory(id, academyId, name.Trim(), slug.Trim().ToLowerInvariant(), string.IsNullOrWhiteSpace(description) ? null : description.Trim(), parentCategoryId, sortOrder);
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
