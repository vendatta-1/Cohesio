using System;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Dtos;

/// <summary>Read model representing a <see cref="CourseVersion"/>.</summary>
public sealed record CourseVersionDto(
    Guid Id,
    Guid CourseId,
    int VersionNumber,
    CourseVersionStatus Status,
    string? ChangeSummary,
    DateTimeOffset? PublishedAtUtc)
{
    /// <summary>Maps a domain <see cref="CourseVersion"/> into a DTO.</summary>
    public static CourseVersionDto FromEntity(CourseVersion v) =>
        new(v.Id, v.CourseId, v.VersionNumber, v.Status, v.ChangeSummary, v.PublishedAtUtc);
}
