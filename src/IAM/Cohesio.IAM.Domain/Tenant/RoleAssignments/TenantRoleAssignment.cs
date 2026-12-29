using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.RoleAssignments.Events;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Domain.Tenant.RoleAssignments;

/// <summary>
/// Grants a TenantMembership a TenantRole within an explicit TenantScope (Tenant, Academy, or Resource).
/// </summary>
public sealed class TenantRoleAssignment : AggregateRoot<TenantRoleAssignmentId>
{
    private TenantRoleAssignment() : base(default)
    {
        Scope = null!;
    }

    private TenantRoleAssignment(
        TenantRoleAssignmentId id,
        Guid tenantId,
        TenantMembershipId membershipId,
        TenantRoleId roleId,
        TenantScope scope,
        TenantMembershipId? assignedByMembershipId,
        TenantAuthorizationDelegationId? delegationId,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        TenantRoleAssignmentStatus initialStatus)
        : base(id)
    {
        TenantId = tenantId;
        MembershipId = membershipId;
        RoleId = roleId;
        Scope = scope;
        AssignedByMembershipId = assignedByMembershipId;
        DelegationId = delegationId;
        AssignedAtUtc = assignedAtUtc;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveUntilUtc = effectiveUntilUtc;
        Status = initialStatus;
    }

    public Guid TenantId { get; private set; }
    public TenantMembershipId MembershipId { get; private set; }
    public TenantRoleId RoleId { get; private set; }
    public TenantScope Scope { get; private set; }
    public TenantRoleAssignmentStatus Status { get; private set; }
    public TenantMembershipId? AssignedByMembershipId { get; private set; }
    public TenantAuthorizationDelegationId? DelegationId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public DateTimeOffset? EffectiveUntilUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }

    public static TenantRoleAssignment Create(
        TenantRoleAssignmentId id,
        Guid tenantId,
        TenantMembershipId membershipId,
        TenantRoleId roleId,
        TenantScope scope,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        ActorReference assignedBy,
        TenantMembershipId? assignedByMembershipId = null,
        TenantAuthorizationDelegationId? delegationId = null,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Tenant role assignment ID cannot be empty.", nameof(id));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID cannot be empty.", nameof(tenantId));
        if (membershipId.IsEmpty)
            throw new ArgumentException("Tenant membership ID cannot be empty.", nameof(membershipId));
        if (roleId.IsEmpty)
            throw new ArgumentException("Tenant role ID cannot be empty.", nameof(roleId));
        ArgumentNullException.ThrowIfNull(scope);
        EnsureAuthorizedActor(assignedBy, tenantId);

        if (scope.ScopeType == TenantScopeType.Tenant && scope.ScopeId != tenantId)
            throw new DomainRuleViolationException("A Tenant-scoped assignment must target the membership's own Tenant.");

        var assignedUtc = assignedAtUtc.ToUniversalTime();
        var fromUtc = effectiveFromUtc.ToUniversalTime();
        var untilUtc = effectiveUntilUtc?.ToUniversalTime();

        if (untilUtc.HasValue && untilUtc.Value <= fromUtc)
            throw new DomainRuleViolationException("EffectiveUntilUtc must be later than EffectiveFromUtc.");

        if (activateImmediately && assignedUtc < fromUtc)
            throw new DomainRuleViolationException("Cannot activate a Tenant role assignment before its EffectiveFromUtc.");

        if (activateImmediately && untilUtc.HasValue && assignedUtc >= untilUtc.Value)
            throw new DomainRuleViolationException("Cannot activate a Tenant role assignment that has already expired.");

        var initialStatus = activateImmediately
            ? TenantRoleAssignmentStatus.Active
            : TenantRoleAssignmentStatus.Pending;

        var assignment = new TenantRoleAssignment(
            id,
            tenantId,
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
        assignment.RaiseDomainEvent(new TenantRoleAssignmentCreated(
            id,
            membershipId,
            tenantId,
            roleId,
            scope,
            assignedBy,
            assignedUtc));

        if (activateImmediately)
        {
            assignment.RaiseDomainEvent(new TenantRoleAssignmentActivated(id, membershipId, tenantId, assignedBy, assignedUtc));
        }

        return assignment;
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status != TenantRoleAssignmentStatus.Pending)
            throw new DomainRuleViolationException($"A Tenant role assignment in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        if (utcNow < EffectiveFromUtc)
            throw new DomainRuleViolationException("Tenant role assignment cannot be activated before its EffectiveFromUtc.");

        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Tenant role assignment has already expired and cannot be activated.");

        Status = TenantRoleAssignmentStatus.Active;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleAssignmentActivated(Id, MembershipId, TenantId, actor, utcNow));
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status != TenantRoleAssignmentStatus.Active)
            throw new DomainRuleViolationException($"A Tenant role assignment in the {Status} state cannot be suspended.");

        var utcNow = suspendedAtUtc.ToUniversalTime();
        Status = TenantRoleAssignmentStatus.Suspended;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleAssignmentSuspended(Id, MembershipId, TenantId, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status != TenantRoleAssignmentStatus.Suspended)
            throw new DomainRuleViolationException($"A Tenant role assignment in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Cannot reactivate an expired Tenant role assignment.");

        Status = TenantRoleAssignmentStatus.Active;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleAssignmentActivated(Id, MembershipId, TenantId, actor, utcNow));
    }

    public void Revoke(DateTimeOffset revokedAtUtc, ActorReference actor, string? reason = null)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status is TenantRoleAssignmentStatus.Revoked or TenantRoleAssignmentStatus.Expired)
            throw new DomainRuleViolationException($"A Tenant role assignment in the {Status} state cannot be revoked.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = TenantRoleAssignmentStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleAssignmentRevoked(Id, MembershipId, TenantId, actor, utcNow));
    }

    public bool IsEffectiveAt(DateTimeOffset utcNow)
    {
        var checkUtc = utcNow.ToUniversalTime();
        return Status == TenantRoleAssignmentStatus.Active
            && checkUtc >= EffectiveFromUtc
            && (!EffectiveUntilUtc.HasValue || checkUtc < EffectiveUntilUtc.Value);
    }

    private static void EnsureAuthorizedActor(ActorReference actor, Guid tenantId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IdentityContext == IdentityContext.Academy)
            throw new DomainRuleViolationException("Academy-context actors cannot manage Tenant role assignments.");

        if (actor.IdentityContext == IdentityContext.Tenant && actor.ContextId != tenantId)
            throw new DomainRuleViolationException("A Tenant actor cannot manage role assignments belonging to another Tenant.");
    }
}
