using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.RoleAssignments.Events;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments;

/// <summary>
/// Grants an <see cref="AcademyMembership"/> a specific <see cref="AcademyRole"/> within an explicit
/// <see cref="AcademyScope"/> (Academy-wide, Branch-specific, or Resource-specific).
/// </summary>
/// <remarks>
/// Follows the reconciled Academy IAM data model by binding assignments to <see cref="AcademyMembershipId"/>,
/// ensuring membership suspension or revocation cleanly gates authorization. Multiple assignments (such as
/// simultaneous Student and Instructor roles, or Branch-specific administrative roles) may coexist independently.
/// </remarks>
public sealed class AcademyRoleAssignment : AggregateRoot<AcademyRoleAssignmentId>
{
    // EF Core materialization constructor
    private AcademyRoleAssignment() : base(default)
    {
        Scope = null!;
    }

    private AcademyRoleAssignment(
        AcademyRoleAssignmentId id,
        Guid academyId,
        AcademyMembershipId membershipId,
        AcademyRoleId roleId,
        AcademyScope scope,
        AcademyMembershipId? assignedByMembershipId,
        AcademyAuthorizationDelegationId? delegationId,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        AcademyRoleAssignmentStatus initialStatus)
        : base(id)
    {
        AcademyId = academyId;
        MembershipId = membershipId;
        RoleId = roleId;
        Scope = scope;
        AssignedByMembershipId = assignedByMembershipId;
        DelegationId = delegationId;
        AssignedAtUtc = assignedAtUtc;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveUntilUtc = effectiveUntilUtc;
        Status = initialStatus;
        Version = 1;
    }

    /// <summary>Gets the identifier of the owning Academy.</summary>
    public Guid AcademyId { get; private set; }

    /// <summary>Gets the identifier of the Academy membership holding this role assignment.</summary>
    public AcademyMembershipId MembershipId { get; private set; }

    /// <summary>Gets the identifier of the assigned Academy role.</summary>
    public AcademyRoleId RoleId { get; private set; }

    /// <summary>Gets the explicit Academy, Branch, or Resource scope where this assignment applies.</summary>
    public AcademyScope Scope { get; private set; }

    /// <summary>Gets the current lifecycle status of the assignment.</summary>
    public AcademyRoleAssignmentStatus Status { get; private set; }

    /// <summary>Gets the optional membership identifier of the administrator who created this assignment.</summary>
    public AcademyMembershipId? AssignedByMembershipId { get; private set; }

    /// <summary>Gets the optional delegation identifier authorizing this assignment for auditability.</summary>
    public AcademyAuthorizationDelegationId? DelegationId { get; private set; }

    /// <summary>Gets the UTC timestamp when the assignment was created.</summary>
    public DateTimeOffset AssignedAtUtc { get; private set; }

    /// <summary>Gets the UTC timestamp when the assignment becomes eligible to take effect.</summary>
    public DateTimeOffset EffectiveFromUtc { get; private set; }

    /// <summary>Gets the optional UTC timestamp after which the assignment no longer grants permissions.</summary>
    public DateTimeOffset? EffectiveUntilUtc { get; private set; }

    /// <summary>Gets the UTC timestamp when the assignment was revoked, if applicable.</summary>
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    /// <summary>Gets the optional reason recorded when the assignment was revoked.</summary>
    public string? RevocationReason { get; private set; }

    /// <summary>Gets the optimistic concurrency version of the assignment.</summary>
    public long Version { get; private set; }

    /// <summary>
    /// Creates a new scoped <see cref="AcademyRoleAssignment"/> after enforcing Academy isolation and effective-window invariants.
    /// </summary>
    /// <param name="id">Unique identifier for the assignment.</param>
    /// <param name="academyId">The owning Academy identifier.</param>
    /// <param name="membershipId">The Academy membership receiving the role.</param>
    /// <param name="roleId">The Academy role being assigned.</param>
    /// <param name="scope">The explicit Academy, Branch, or Resource scope.</param>
    /// <param name="assignedAtUtc">The UTC timestamp when the assignment is created.</param>
    /// <param name="effectiveFromUtc">The UTC start of the assignment's validity period.</param>
    /// <param name="effectiveUntilUtc">Optional UTC expiration timestamp; must be strictly later than <paramref name="effectiveFromUtc"/>.</param>
    /// <param name="assignedBy">The Academy-context actor creating the assignment.</param>
    /// <param name="assignedByMembershipId">Optional membership ID of the assigning administrator.</param>
    /// <param name="delegationId">Optional delegation ID under which the assignment was authorized.</param>
    /// <param name="activateImmediately">When true, starts in <see cref="AcademyRoleAssignmentStatus.Active"/> if within the effective window.</param>
    /// <returns>A newly created <see cref="AcademyRoleAssignment"/> aggregate.</returns>
    public static AcademyRoleAssignment Create(
        AcademyRoleAssignmentId id,
        Guid academyId,
        AcademyMembershipId membershipId,
        AcademyRoleId roleId,
        AcademyScope scope,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        ActorReference assignedBy,
        AcademyMembershipId? assignedByMembershipId = null,
        AcademyAuthorizationDelegationId? delegationId = null,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Academy role assignment ID cannot be empty.", nameof(id));
        if (academyId == Guid.Empty)
            throw new ArgumentException("Academy ID cannot be empty.", nameof(academyId));
        if (membershipId.IsEmpty)
            throw new ArgumentException("Academy membership ID cannot be empty.", nameof(membershipId));
        if (roleId.IsEmpty)
            throw new ArgumentException("Academy role ID cannot be empty.", nameof(roleId));
        ArgumentNullException.ThrowIfNull(scope);
        EnsureAcademyActor(assignedBy, academyId);

        if (scope.ScopeType == AcademyScopeType.Academy && scope.ScopeId != academyId)
            throw new DomainRuleViolationException("An Academy-scoped assignment must target its own Academy.");

        var assignedUtc = assignedAtUtc.ToUniversalTime();
        var fromUtc = effectiveFromUtc.ToUniversalTime();
        var untilUtc = effectiveUntilUtc?.ToUniversalTime();

        if (untilUtc.HasValue && untilUtc.Value <= fromUtc)
            throw new DomainRuleViolationException("EffectiveUntilUtc must be later than EffectiveFromUtc.");

        if (activateImmediately && assignedUtc < fromUtc)
            throw new DomainRuleViolationException("Cannot activate an Academy role assignment before its EffectiveFromUtc.");

        if (activateImmediately && untilUtc.HasValue && assignedUtc >= untilUtc.Value)
            throw new DomainRuleViolationException("Cannot activate an Academy role assignment that has already expired.");

        var initialStatus = activateImmediately
            ? AcademyRoleAssignmentStatus.Active
            : AcademyRoleAssignmentStatus.Pending;

        var assignment = new AcademyRoleAssignment(
            id,
            academyId,
            membershipId,
            roleId,
            scope,
            assignedByMembershipId,
            delegationId,
            assignedUtc,
            fromUtc,
            untilUtc,
            initialStatus);

        assignment.SetCreatedAudit(assignedUtc, assignedBy);
        assignment.RaiseDomainEvent(new AcademyRoleAssignmentCreated(
            id,
            academyId,
            membershipId,
            roleId,
            scope,
            assignedBy,
            assignedUtc));

        if (activateImmediately)
        {
            assignment.RaiseDomainEvent(new AcademyRoleAssignmentActivated(id, academyId, membershipId, assignedBy, assignedUtc));
        }

        return assignment;
    }

    /// <summary>Transitions a pending assignment to <see cref="AcademyRoleAssignmentStatus.Active"/>.</summary>
    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyRoleAssignmentStatus.Pending)
            throw new DomainRuleViolationException($"An Academy role assignment in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        if (utcNow < EffectiveFromUtc)
            throw new DomainRuleViolationException("Academy role assignment cannot be activated before its EffectiveFromUtc.");

        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Academy role assignment has already expired and cannot be activated.");

        Status = AcademyRoleAssignmentStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyRoleAssignmentActivated(Id, AcademyId, MembershipId, actor, utcNow));
    }

    /// <summary>Temporarily disables an active role assignment without erasing its history.</summary>
    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyRoleAssignmentStatus.Active)
            throw new DomainRuleViolationException($"An Academy role assignment in the {Status} state cannot be suspended.");

        var utcNow = suspendedAtUtc.ToUniversalTime();
        Status = AcademyRoleAssignmentStatus.Suspended;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyRoleAssignmentSuspended(Id, AcademyId, MembershipId, actor, utcNow));
    }

    /// <summary>Reinstates a suspended role assignment if it has not passed its expiration window.</summary>
    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyRoleAssignmentStatus.Suspended)
            throw new DomainRuleViolationException($"An Academy role assignment in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Cannot reactivate an expired Academy role assignment.");

        Status = AcademyRoleAssignmentStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyRoleAssignmentActivated(Id, AcademyId, MembershipId, actor, utcNow));
    }

    /// <summary>Permanently withdraws the role assignment so it can never be reactivated or reused.</summary>
    public void Revoke(DateTimeOffset revokedAtUtc, ActorReference actor, string? reason = null)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status is AcademyRoleAssignmentStatus.Revoked or AcademyRoleAssignmentStatus.Expired)
            throw new DomainRuleViolationException($"An Academy role assignment in the {Status} state cannot be revoked.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = AcademyRoleAssignmentStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyRoleAssignmentRevoked(Id, AcademyId, MembershipId, actor, utcNow));
    }

    /// <summary>
    /// Evaluates whether the assignment is effective at <paramref name="utcNow"/>, enforcing expiration
    /// in real time without depending on background cleanup jobs (ADR-0022 §7).
    /// </summary>
    public bool IsEffectiveAt(DateTimeOffset utcNow)
    {
        var checkUtc = utcNow.ToUniversalTime();
        return Status == AcademyRoleAssignmentStatus.Active
            && checkUtc >= EffectiveFromUtc
            && (!EffectiveUntilUtc.HasValue || checkUtc < EffectiveUntilUtc.Value);
    }

    private static void EnsureAcademyActor(ActorReference actor, Guid academyId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Academy || actor.ContextId != academyId)
            throw new DomainRuleViolationException("Academy role assignment operations require an actor belonging to the same Academy.");
    }
}
