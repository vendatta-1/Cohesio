using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Offerings.Domain;

/// <summary>Assignment of an active Instructor <c>PersonId</c> to a <see cref="CourseOffering"/>.</summary>
public sealed class OfferingInstructorAssignment : AuditableGuidEntity
{
    private OfferingInstructorAssignment() : base(Guid.Empty)
    {
        RoleLabel = "Instructor";
    }

    private OfferingInstructorAssignment(Guid id, Guid academyId, Guid courseOfferingId, Guid instructorPersonId, string roleLabel) : base(id)
    {
        AcademyId = academyId;
        CourseOfferingId = courseOfferingId;
        InstructorPersonId = instructorPersonId;
        RoleLabel = roleLabel;
        IsActive = true;
    }

    public Guid AcademyId { get; private set; }
    public Guid CourseOfferingId { get; private set; }
    public Guid InstructorPersonId { get; private set; }
    public string RoleLabel { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Creates a new instructor assignment.</summary>
    public static OfferingInstructorAssignment Assign(Guid id, Guid academyId, Guid courseOfferingId, Guid instructorPersonId, string? roleLabel, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty || courseOfferingId == Guid.Empty || instructorPersonId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId, CourseOfferingId, and InstructorPersonId are required.");

        var entity = new OfferingInstructorAssignment(id, academyId, courseOfferingId, instructorPersonId, string.IsNullOrWhiteSpace(roleLabel) ? "Lead Instructor" : roleLabel.Trim());
        entity.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return entity;
    }
}
