using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Offerings.Domain;

/// <summary>Academy-level governance gate authorizing a specific Branch to run offerings of a Course.</summary>
public sealed class BranchCourseAvailability : AuditableGuidEntity
{
    private BranchCourseAvailability() : base(Guid.Empty)
    {
    }

    private BranchCourseAvailability(Guid id, Guid academyId, Guid branchId, Guid courseId, BranchAvailabilityStatus status, string? notes) : base(id)
    {
        AcademyId = academyId;
        BranchId = branchId;
        CourseId = courseId;
        Status = status;
        Notes = notes;
    }

    public Guid AcademyId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CourseId { get; private set; }
    public BranchAvailabilityStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }

    /// <summary>Creates a new branch availability request (or directly approved record).</summary>
    public static BranchCourseAvailability Request(Guid id, Guid academyId, Guid branchId, Guid courseId, string? notes, bool autoApprove, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty || branchId == Guid.Empty || courseId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId, BranchId, and CourseId are required.");

        var utc = nowUtc.ToUniversalTime();
        var entity = new BranchCourseAvailability(
            id,
            academyId,
            branchId,
            courseId,
            autoApprove ? BranchAvailabilityStatus.Approved : BranchAvailabilityStatus.PendingApproval,
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim());

        if (autoApprove)
            entity.DecidedAtUtc = utc;

        entity.SetCreatedAudit(utc, actor);
        return entity;
    }

    /// <summary>Approves the Branch to create offerings for this Course.</summary>
    public void Approve(string? notes, DateTimeOffset nowUtc, ActorReference actor)
    {
        Status = BranchAvailabilityStatus.Approved;
        Notes = string.IsNullOrWhiteSpace(notes) ? Notes : notes.Trim();
        DecidedAtUtc = nowUtc.ToUniversalTime();
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
