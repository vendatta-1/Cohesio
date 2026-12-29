using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Delegations.Events;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Domain.Academy.Delegations;

/// <summary>
/// Represents bounded administrative authority allowing a delegate <see cref="AcademyMembership"/>
/// to assign a specific <see cref="AcademyRole"/> within a maximum <see cref="AcademyScope"/>
/// (Academy-wide, Branch-specific, or Resource-specific).
/// </summary>
/// <remarks>
/// Enforces ADR-0022 §3.6 and §8: administrators cannot self-delegate, cannot assign roles outside their
/// permitted scope (e.g., a Branch Admin delegated for Branch A cannot assign roles in Branch B), and
/// revoking a delegation immediately prevents future assignments without erasing historical assignments.
/// </remarks>
public sealed class AcademyAuthorizationDelegation : AggregateRoot<AcademyAuthorizationDelegationId>
{
    // EF Core materialization constructor
    private AcademyAuthorizationDelegation() : base(default)
    {
        Scope = null!;
    }

    private AcademyAuthorizationDelegation(
        AcademyAuthorizationDelegationId id,
        Guid academyId,
        AcademyMembershipId delegatorMembershipId,
        AcademyMembershipId delegateMembershipId,
        AcademyRoleId allowedRoleId,
        AcademyScope scope,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        AcademyAuthorizationDelegationStatus initialStatus)
        : base(id)
    {
        AcademyId = academyId;
        DelegatorMembershipId = delegatorMembershipId;
        DelegateMembershipId = delegateMembershipId;
        AllowedRoleId = allowedRoleId;
        Scope = scope;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveUntilUtc = effectiveUntilUtc;
        Status = initialStatus;
        Version = 1;
    }

    /// <summary>Gets the identifier of the owning Academy.</summary>
    public Guid AcademyId { get; private set; }

    /// <summary>Gets the membership identifier of the administrator granting delegation.</summary>
    public AcademyMembershipId DelegatorMembershipId { get; private set; }

    /// <summary>Gets the membership identifier of the administrator receiving delegated authority.</summary>
    public AcademyMembershipId DelegateMembershipId { get; private set; }

    /// <summary>Gets the specific Academy role that the delegate is authorized to assign.</summary>
    public AcademyRoleId AllowedRoleId { get; private set; }

    /// <summary>Gets the maximum Academy, Branch, or Resource scope permitted by this delegation.</summary>
    public AcademyScope Scope { get; private set; }

    /// <summary>Gets the current lifecycle status of the delegation.</summary>
    public AcademyAuthorizationDelegationStatus Status { get; private set; }

    /// <summary>Gets the UTC timestamp when the delegation becomes valid.</summary>
    public DateTimeOffset EffectiveFromUtc { get; private set; }

    /// <summary>Gets the optional UTC timestamp when the delegation expires.</summary>
    public DateTimeOffset? EffectiveUntilUtc { get; private set; }

    /// <summary>Gets the UTC timestamp when the delegation was revoked, if applicable.</summary>
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    /// <summary>Gets the optional reason recorded on revocation.</summary>
    public string? RevocationReason { get; private set; }

    /// <summary>Gets the optimistic concurrency version of the delegation.</summary>
    public long Version { get; private set; }

    /// <summary>
    /// Creates a new <see cref="AcademyAuthorizationDelegation"/> enforcing self-delegation and scope invariants.
    /// </summary>
    public static AcademyAuthorizationDelegation Create(
        AcademyAuthorizationDelegationId id,
        Guid academyId,
        AcademyMembershipId delegatorMembershipId,
        AcademyMembershipId delegateMembershipId,
        AcademyRoleId allowedRoleId,
        AcademyScope scope,
        DateTimeOffset createdAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        ActorReference createdBy,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Delegation ID cannot be empty.", nameof(id));
        if (academyId == Guid.Empty)
            throw new ArgumentException("Academy ID cannot be empty.", nameof(academyId));
        if (delegatorMembershipId.IsEmpty)
            throw new ArgumentException("Delegator membership ID cannot be empty.", nameof(delegatorMembershipId));
        if (delegateMembershipId.IsEmpty)
            throw new ArgumentException("Delegate membership ID cannot be empty.", nameof(delegateMembershipId));
        if (allowedRoleId.IsEmpty)
            throw new ArgumentException("Allowed role ID cannot be empty.", nameof(allowedRoleId));
        ArgumentNullException.ThrowIfNull(scope);
        EnsureAcademyActor(createdBy, academyId);

        if (delegatorMembershipId == delegateMembershipId)
            throw new DomainRuleViolationException("An Academy administrator cannot delegate authority to themselves.");

        if (scope.ScopeType == AcademyScopeType.Academy && scope.ScopeId != academyId)
            throw new DomainRuleViolationException("An Academy-scoped delegation must target its own Academy.");

        var createdUtc = createdAtUtc.ToUniversalTime();
        var fromUtc = effectiveFromUtc.ToUniversalTime();
        var untilUtc = effectiveUntilUtc?.ToUniversalTime();

        if (untilUtc.HasValue && untilUtc.Value <= fromUtc)
            throw new DomainRuleViolationException("EffectiveUntilUtc must be later than EffectiveFromUtc.");

        if (activateImmediately && createdUtc < fromUtc)
            throw new DomainRuleViolationException("Cannot activate an Academy delegation before its EffectiveFromUtc.");

        if (activateImmediately && untilUtc.HasValue && createdUtc >= untilUtc.Value)
            throw new DomainRuleViolationException("Cannot activate an expired Academy delegation.");

        var initialStatus = activateImmediately
            ? AcademyAuthorizationDelegationStatus.Active
            : AcademyAuthorizationDelegationStatus.Pending;

        var delegation = new AcademyAuthorizationDelegation(
            id,
            academyId,
            delegatorMembershipId,
            delegateMembershipId,
            allowedRoleId,
            scope,
            fromUtc,
            untilUtc,
            initialStatus);

        delegation.SetCreatedAudit(createdUtc, createdBy);
        delegation.RaiseDomainEvent(new AcademyAuthorizationDelegationCreated(
            id,
            academyId,
            delegatorMembershipId,
            delegateMembershipId,
            allowedRoleId,
            scope,
            createdBy,
            createdUtc));

        return delegation;
    }

    /// <summary>Permanently revokes the delegation so it can no longer authorize new role assignments.</summary>
    public void Revoke(DateTimeOffset revokedAtUtc, ActorReference actor, string? reason = null)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status is AcademyAuthorizationDelegationStatus.Revoked or AcademyAuthorizationDelegationStatus.Expired)
            throw new DomainRuleViolationException($"An Academy delegation in the {Status} state cannot be revoked.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = AcademyAuthorizationDelegationStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyAuthorizationDelegationRevoked(Id, AcademyId, DelegateMembershipId, actor, utcNow));
    }

    /// <summary>Determines whether the delegation is currently active and within its UTC validity window.</summary>
    public bool IsEffectiveAt(DateTimeOffset utcNow)
    {
        var checkUtc = utcNow.ToUniversalTime();
        return Status == AcademyAuthorizationDelegationStatus.Active
            && checkUtc >= EffectiveFromUtc
            && (!EffectiveUntilUtc.HasValue || checkUtc < EffectiveUntilUtc.Value);
    }

    /// <summary>
    /// Verifies whether this delegation authorizes assigning <paramref name="roleId"/> at <paramref name="requestedScope"/>
    /// (including Academy-wide delegations covering Branches within the same Academy, while blocking cross-Branch escalation).
    /// </summary>
    public bool CanDelegate(AcademyRoleId roleId, AcademyScope requestedScope, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(requestedScope);

        return IsEffectiveAt(utcNow)
            && AllowedRoleId == roleId
            && Scope.Covers(requestedScope, AcademyId, allowAcademyWideInheritance: true);
    }

    private static void EnsureAcademyActor(ActorReference actor, Guid academyId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Academy || actor.ContextId != academyId)
            throw new DomainRuleViolationException("Academy delegation operations require an actor belonging to the same Academy.");
    }
}
