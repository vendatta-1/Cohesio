using System;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Dtos;

/// <summary>Read model representing a <see cref="LessonProgress"/> entry.</summary>
public sealed record LessonProgressDto(
    Guid LessonId,
    LessonProgressStatus Status,
    int? LastPositionSeconds,
    DateTimeOffset? CompletedAtUtc)
{
    /// <summary>Maps a domain <see cref="LessonProgress"/> into a DTO.</summary>
    public static LessonProgressDto FromEntity(LessonProgress p) =>
        new(p.LessonId, p.Status, p.LastPositionSeconds, p.CompletedAtUtc);
}
