using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Catalog.Domain;

/// <summary>Individual content block (rich text, video, document, link, asset) inside a <see cref="CurriculumLesson"/>.</summary>
public sealed class ContentBlock : AuditableGuidEntity
{
    private ContentBlock() : base(Guid.Empty)
    {
    }

    private ContentBlock(Guid id, Guid academyId, Guid lessonId, ContentBlockType blockType, string? title, string? textContent, string? mediaUrl, int sortOrder) : base(id)
    {
        AcademyId = academyId;
        LessonId = lessonId;
        BlockType = blockType;
        Title = title;
        TextContent = textContent;
        MediaUrl = mediaUrl;
        SortOrder = sortOrder;
    }

    public Guid AcademyId { get; private set; }
    public Guid LessonId { get; private set; }
    public ContentBlockType BlockType { get; private set; }
    public string? Title { get; private set; }
    public string? TextContent { get; private set; }
    public string? MediaUrl { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Creates a new <see cref="ContentBlock"/>.</summary>
    public static ContentBlock Create(Guid id, Guid academyId, Guid lessonId, ContentBlockType blockType, string? title, string? textContent, string? mediaUrl, int sortOrder, DateTimeOffset nowUtc, ActorReference actor)
    {
        var entity = new ContentBlock(id, academyId, lessonId, blockType, string.IsNullOrWhiteSpace(title) ? null : title.Trim(), textContent, string.IsNullOrWhiteSpace(mediaUrl) ? null : mediaUrl.Trim(), sortOrder);
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
