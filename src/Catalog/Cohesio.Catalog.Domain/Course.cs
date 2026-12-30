using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Academy-owned educational Course aggregate root whose syllabus is versioned via <see cref="CourseVersion"/>.</summary>
public sealed class Course : AuditableGuidEntity
{
    private Course() : base(Guid.Empty)
    {
        Title = string.Empty;
        Slug = string.Empty;
        LanguageCode = "en";
    }

    private Course(Guid id, Guid academyId, string title, string slug, string? summary, string? description, string? thumbnailUrl, Guid? categoryId, CourseDifficultyLevel difficultyLevel, string languageCode, CourseVisibility visibility) : base(id)
    {
        AcademyId = academyId;
        Title = title;
        Slug = slug;
        Summary = summary;
        Description = description;
        ThumbnailUrl = thumbnailUrl;
        CategoryId = categoryId;
        DifficultyLevel = difficultyLevel;
        LanguageCode = languageCode;
        Visibility = visibility;
        Status = CourseStatus.Draft;
        ConcurrencyVersion = 1;
    }

    public Guid AcademyId { get; private set; }
    public string Title { get; private set; }
    public string Slug { get; private set; }
    public string? Summary { get; private set; }
    public string? Description { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public Guid? CategoryId { get; private set; }
    public CourseDifficultyLevel DifficultyLevel { get; private set; }
    public string LanguageCode { get; private set; }
    public CourseVisibility Visibility { get; private set; }
    public CourseStatus Status { get; private set; }
    public Guid? ActivePublishedVersionId { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates a new Draft <see cref="Course"/>.</summary>
    public static Course Create(Guid id, Guid academyId, string title, string slug, string? summary, string? description, string? thumbnailUrl, Guid? categoryId, CourseDifficultyLevel difficultyLevel, string languageCode, CourseVisibility visibility, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var course = new Course(
            id,
            academyId,
            title.Trim(),
            slug.Trim().ToLowerInvariant(),
            string.IsNullOrWhiteSpace(summary) ? null : summary.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            string.IsNullOrWhiteSpace(thumbnailUrl) ? null : thumbnailUrl.Trim(),
            categoryId,
            difficultyLevel,
            string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode.Trim().ToLowerInvariant(),
            visibility);

        course.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return course;
    }

    /// <summary>Marks this course as Published and points to <paramref name="publishedVersionId"/>.</summary>
    public void MarkPublished(Guid publishedVersionId, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (publishedVersionId == Guid.Empty)
            throw new DomainRuleViolationException("Published version ID is required.");
        ActivePublishedVersionId = publishedVersionId;
        Status = CourseStatus.Published;
        ConcurrencyVersion++;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }

    /// <summary>Archives this course so it is no longer offered for new cohorts.</summary>
    public void Archive(DateTimeOffset nowUtc, ActorReference actor)
    {
        Status = CourseStatus.Archived;
        ConcurrencyVersion++;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
