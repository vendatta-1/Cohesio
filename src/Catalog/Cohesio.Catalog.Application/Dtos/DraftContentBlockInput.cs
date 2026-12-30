using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Input DTO for authoring one content block inside a Draft course version.</summary>
public sealed record DraftContentBlockInput(
    ContentBlockType BlockType,
    string? Title,
    string? TextContent,
    string? MediaUrl);
