using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Learning.Domain;

/// <summary>Per-lesson progress record belonging to an <see cref="Enrollment"/>.</summary>
public sealed class LessonProgress : AuditableGuidEntity
{
    private LessonProgress() : base(Guid.Empty)
    {
    }

    private LessonProgress(Guid id, Guid academyId, Guid enrollmentId, Guid lessonId, LessonProgressStatus status, int? lastPositionSeconds) : base(id)
    {
        AcademyId = academyId;
        EnrollmentId = enrollmentId;
        LessonId = lessonId;
        Status = status;
        LastPositionSeconds = lastPositionSeconds;
    }

    public Guid AcademyId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid LessonId { get; private set; }
    public LessonProgressStatus Status { get; private set; }
    public int? LastPositionSeconds { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    /// <summary>Creates a new <see cref="LessonProgress"/> entry.</summary>
    public static LessonProgress Create(Guid id, Guid academyId, Guid enrollmentId, Guid lessonId, LessonProgressStatus status, int? lastPositionSeconds, DateTimeOffset nowUtc, ActorReference actor)
    {
        var utc = nowUtc.ToUniversalTime();
        var entity = new LessonProgress(id, academyId, enrollmentId, lessonId, status, lastPositionSeconds);
        if (status == LessonProgressStatus.Completed)
            entity.CompletedAtUtc = utc;
        entity.SetCreatedAudit(utc, actor);
        return entity;
    }

    /// <summary>Updates status and playback position for this lesson.</summary>
    public void Update(LessonProgressStatus status, int? lastPositionSeconds, DateTimeOffset nowUtc, ActorReference actor)
    {
        var utc = nowUtc.ToUniversalTime();
        Status = status;
        LastPositionSeconds = lastPositionSeconds;
        CompletedAtUtc = status == LessonProgressStatus.Completed ? (CompletedAtUtc ?? utc) : null;
        SetModifiedAudit(utc, actor);
    }
}
