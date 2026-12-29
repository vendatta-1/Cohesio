using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.RoleAssignments.Events;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Domain.Platform.RoleAssignments;

/// <summary>
/// Grants a Platform Operator a specific Platform Role within an explicit PlatformScope.
/// </summary>
public sealed class PlatformRoleAssignment : AggregateRoot<PlatformRoleAssignmentId>
{
    private PlatformRoleAssignment() : base(default)
    {
        Scope = null!;
    }

    private PlatformRoleAssignment(
        PlatformRoleAssignmentId id,
        PlatformOperatorId operatorId,
        PlatformRoleId roleId,
        PlatformScope scope,
        PlatformOperatorId? assignedByOperatorId,
        PlatformAuthorizationDelegationId? delegationId,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        PlatformRoleAssignmentStatus initialStatus)
        : base(id)
    {
        OperatorId = operatorId;
        RoleId = roleId;
        Scope = scope;
        AssignedByOperatorId = assignedByOperatorId;
        DelegationId = delegationId;
        AssignedAtUtc = assignedAtUtc;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveUntilUtc = effectiveUntilUtc;
        Status = initialStatus;
    }

    public PlatformOperatorId OperatorId { get; private set; }
    public PlatformRoleId RoleId { get; private set; }
    public PlatformScope Scope { get; private set; }
    public PlatformRoleAssignmentStatus Status { get; private set; }
    public PlatformOperatorId? AssignedByOperatorId { get; private set; }
    public PlatformAuthorizationDelegationId? DelegationId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public DateTimeOffset? EffectiveUntilUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public PlatformOperatorId? RevokedByOperatorId { get; private set; }
    public string? RevocationReason { get; private set; }

    public static PlatformRoleAssignment Create(
        PlatformRoleAssignmentId id,
        PlatformOperatorId operatorId,
        PlatformRoleId roleId,
        PlatformScope scope,
        DateTimeOffset assignedAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        ActorReference assignedBy,
        PlatformOperatorId? assignedByOperatorId = null,
        PlatformAuthorizationDelegationId? delegationId = null,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Platform role assignment ID cannot be empty.", nameof(id));
        if (operatorId.IsEmpty)
            throw new ArgumentException("Platform operator ID cannot be empty.", nameof(operatorId));
        if (roleId.IsEmpty)
            throw new ArgumentException("Platform role ID cannot be empty.", nameof(roleId));
        ArgumentNullException.ThrowIfNull(scope);
        EnsurePlatformActor(assignedBy);

        var assignedUtc = assignedAtUtc.ToUniversalTime();
        var fromUtc = effectiveFromUtc.ToUniversalTime();
        var untilUtc = effectiveUntilUtc?.ToUniversalTime();

        if (untilUtc.HasValue && untilUtc.Value <= fromUtc)
            throw new DomainRuleViolationException("EffectiveUntilUtc must be later than EffectiveFromUtc.");

        if (activateImmediately && assignedUtc < fromUtc)
            throw new DomainRuleViolationException("Cannot activate an assignment before its EffectiveFromUtc.");

        if (activateImmediately && untilUtc.HasValue && assignedUtc >= untilUtc.Value)
            throw new DomainRuleViolationException("Cannot activate an assignment that has already expired.");

        var initialStatus = activateImmediately
            ? PlatformRoleAssignmentStatus.Active
            : PlatformRoleAssignmentStatus.Pending;

        var assignment = new PlatformRoleAssignment(
            id,
            operatorId,
            roleId,
            scope,
            assignedByOperatorId,
            delegationId,
            assignedUtc,
            fromUtc,
            untilUtc,
            initialStatus);

        assignment.SetCreatedAudit(assignedUtc, assignedBy);
        assignment.RaiseDomainEvent(new PlatformRoleAssignmentCreated(
            id,
            operatorId,
            roleId,
            scope,
            assignedBy,
            assignedUtc));

        if (activateImmediately)
        {
            assignment.RaiseDomainEvent(new PlatformRoleAssignmentActivated(id, operatorId, assignedBy, assignedUtc));
        }

        return assignment;
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status != PlatformRoleAssignmentStatus.Pending)
            throw new DomainRuleViolationException($"A role assignment in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        if (utcNow < EffectiveFromUtc)
            throw new DomainRuleViolationException("Role assignment cannot be activated before its EffectiveFromUtc.");

        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Role assignment has already passed its EffectiveUntilUtc and cannot be activated.");

        Status = PlatformRoleAssignmentStatus.Active;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleAssignmentActivated(Id, OperatorId, actor, utcNow));
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status != PlatformRoleAssignmentStatus.Active)
            throw new DomainRuleViolationException($"A role assignment in the {Status} state cannot be suspended.");

        var utcNow = suspendedAtUtc.ToUniversalTime();
        Status = PlatformRoleAssignmentStatus.Suspended;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleAssignmentSuspended(Id, OperatorId, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status != PlatformRoleAssignmentStatus.Suspended)
            throw new DomainRuleViolationException($"A role assignment in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Cannot reactivate an expired role assignment.");

        Status = PlatformRoleAssignmentStatus.Active;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleAssignmentReactivated(Id, OperatorId, actor, utcNow));
    }

    public void Revoke(
        DateTimeOffset revokedAtUtc,
        ActorReference actor,
        PlatformOperatorId? revokedByOperatorId = null,
        string? reason = null)
    {
        EnsurePlatformActor(actor);

        if (Status is PlatformRoleAssignmentStatus.Revoked or PlatformRoleAssignmentStatus.Expired)
            throw new DomainRuleViolationException($"A role assignment in the {Status} state cannot be revoked.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = PlatformRoleAssignmentStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevokedByOperatorId = revokedByOperatorId;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleAssignmentRevoked(Id, OperatorId, actor, utcNow));
    }

    public void Expire(DateTimeOffset evaluatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status is not (PlatformRoleAssignmentStatus.Active or PlatformRoleAssignmentStatus.Suspended))
            throw new DomainRuleViolationException($"A role assignment in the {Status} state cannot expire.");

        var utcNow = evaluatedAtUtc.ToUniversalTime();
        if (!EffectiveUntilUtc.HasValue || utcNow < EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Role assignment has not reached its EffectiveUntilUtc.");

        Status = PlatformRoleAssignmentStatus.Expired;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleAssignmentExpired(Id, OperatorId, actor, utcNow));
    }

    public bool IsEffectiveAt(DateTimeOffset utcNow)
    {
        var checkUtc = utcNow.ToUniversalTime();
        return Status == PlatformRoleAssignmentStatus.Active
            && checkUtc >= EffectiveFromUtc
            && (!EffectiveUntilUtc.HasValue || checkUtc < EffectiveUntilUtc.Value);
    }

    private static void EnsurePlatformActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Platform IAM operations require a Platform-context actor.");
    }
}
