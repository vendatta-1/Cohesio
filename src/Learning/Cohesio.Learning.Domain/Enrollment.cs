using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Learning.Domain;

/// <summary>Learner enrollment inside an enrollable Cohort, pinned to the Cohort's published <c>CourseVersionId</c>.</summary>
public sealed class Enrollment : AuditableGuidEntity
{
    private Enrollment() : base(Guid.Empty)
    {
    }

    private Enrollment(Guid id, Guid academyId, Guid branchId, Guid academyAccountId, Guid? personId, Guid courseOfferingId, Guid cohortId, Guid courseId, Guid courseVersionId, DateTimeOffset enrolledAtUtc) : base(id)
    {
        AcademyId = academyId;
        BranchId = branchId;
        AcademyAccountId = academyAccountId;
        PersonId = personId;
        CourseOfferingId = courseOfferingId;
        CohortId = cohortId;
        CourseId = courseId;
        CourseVersionId = courseVersionId;
        EnrolledAtUtc = enrolledAtUtc;
        Status = EnrollmentStatus.Active;
        ProgressPercentage = 0m;
    }

    public Guid AcademyId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid AcademyAccountId { get; private set; }
    public Guid? PersonId { get; private set; }
    public Guid CourseOfferingId { get; private set; }
    public Guid CohortId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public EnrollmentStatus Status { get; private set; }
    public decimal ProgressPercentage { get; private set; }
    public DateTimeOffset EnrolledAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public DateTimeOffset? WithdrawnAtUtc { get; private set; }

    /// <summary>Creates a new Active <see cref="Enrollment"/>.</summary>
    public static Enrollment Create(Guid id, Guid academyId, Guid branchId, Guid academyAccountId, Guid? personId, Guid courseOfferingId, Guid cohortId, Guid courseId, Guid courseVersionId, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty || academyAccountId == Guid.Empty || cohortId == Guid.Empty || courseVersionId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId, AcademyAccountId, CohortId, and CourseVersionId are required.");

        var utc = nowUtc.ToUniversalTime();
        var enrollment = new Enrollment(id, academyId, branchId, academyAccountId, personId, courseOfferingId, cohortId, courseId, courseVersionId, utc);
        enrollment.SetCreatedAudit(utc, actor);
        return enrollment;
    }

    /// <summary>Recomputes progress percentage and auto-completes the enrollment when all lessons are completed.</summary>
    public void RecalculateProgress(int completedLessons, int totalLessons, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status == EnrollmentStatus.Withdrawn)
            throw new DomainRuleViolationException("Cannot update progress on a withdrawn enrollment.");

        var pct = totalLessons <= 0 ? 0m : Math.Round((decimal)completedLessons * 100m / totalLessons, 2, MidpointRounding.AwayFromZero);
        ProgressPercentage = Math.Clamp(pct, 0m, 100m);

        var utc = nowUtc.ToUniversalTime();
        if (totalLessons > 0 && completedLessons >= totalLessons)
        {
            Status = EnrollmentStatus.Completed;
            CompletedAtUtc ??= utc;
        }
        else if (Status == EnrollmentStatus.Completed)
        {
            Status = EnrollmentStatus.Active;
            CompletedAtUtc = null;
        }

        SetModifiedAudit(utc, actor);
    }

    /// <summary>Withdraws the learner from the cohort.</summary>
    public void Withdraw(DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status == EnrollmentStatus.Withdrawn)
            return;

        Status = EnrollmentStatus.Withdrawn;
        WithdrawnAtUtc = nowUtc.ToUniversalTime();
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
