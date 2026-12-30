using System;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Read model for a <see cref="ContentBlock"/> inside a lesson.</summary>
public sealed record ContentBlockDto(
    Guid Id,
    ContentBlockType BlockType,
    string? Title,
    string? TextContent,
    string? MediaUrl,
    int SortOrder)
{
    /// <summary>Maps a domain <see cref="ContentBlock"/> into a DTO.</summary>
    public static ContentBlockDto FromEntity(ContentBlock b) =>
        new(b.Id, b.BlockType, b.Title, b.TextContent, b.MediaUrl, b.SortOrder);
}
