using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments.Events;

/// <summary>
/// Base domain event emitted for lifecycle transitions on an <see cref="AcademyRoleAssignment"/>.
/// </summary>
public abstract record AcademyRoleAssignmentDomainEvent : DomainEvent
{
    /// <summary>
    /// Initializes a new Academy role assignment domain event with required audit metadata.
    /// </summary>
    /// <param name="assignmentId">The role assignment whose state changed.</param>
    /// <param name="academyId">The owning Academy identifier.</param>
    /// <param name="membershipId">The Academy membership receiving or holding the assignment.</param>
    /// <param name="actor">The Academy actor responsible for the transition.</param>
    /// <param name="occurredOnUtc">The UTC timestamp when the domain event occurred.</param>
    protected AcademyRoleAssignmentDomainEvent(
        AcademyRoleAssignmentId assignmentId,
        Guid academyId,
        AcademyMembershipId membershipId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        AssignmentId = assignmentId;
        AcademyId = academyId;
        MembershipId = membershipId;
        Actor = actor;
    }

    /// <summary>Gets the identifier of the affected role assignment.</summary>
    public AcademyRoleAssignmentId AssignmentId { get; }

    /// <summary>Gets the identifier of the owning Academy.</summary>
    public Guid AcademyId { get; }

    /// <summary>Gets the identifier of the target Academy membership.</summary>
    public AcademyMembershipId MembershipId { get; }

    /// <summary>Gets the actor responsible for triggering the event.</summary>
    public ActorReference Actor { get; }
}
