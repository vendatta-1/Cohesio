using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Delegations.Events;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Domain.Platform.Delegations;

/// <summary>
/// Defines which Platform Role and maximum PlatformScope a delegate operator is permitted to assign.
/// </summary>
public sealed class PlatformAuthorizationDelegation : AggregateRoot<PlatformAuthorizationDelegationId>
{
    private PlatformAuthorizationDelegation() : base(default)
    {
        Scope = null!;
    }

    private PlatformAuthorizationDelegation(
        PlatformAuthorizationDelegationId id,
        PlatformOperatorId delegatorOperatorId,
        PlatformOperatorId delegateOperatorId,
        PlatformRoleId allowedRoleId,
        PlatformScope scope,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        PlatformAuthorizationDelegationStatus initialStatus)
        : base(id)
    {
        DelegatorOperatorId = delegatorOperatorId;
        DelegateOperatorId = delegateOperatorId;
        AllowedRoleId = allowedRoleId;
        Scope = scope;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveUntilUtc = effectiveUntilUtc;
        Status = initialStatus;
    }

    public PlatformOperatorId DelegatorOperatorId { get; private set; }
    public PlatformOperatorId DelegateOperatorId { get; private set; }
    public PlatformRoleId AllowedRoleId { get; private set; }
    public PlatformScope Scope { get; private set; }
    public PlatformAuthorizationDelegationStatus Status { get; private set; }
    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public DateTimeOffset? EffectiveUntilUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public PlatformOperatorId? RevokedByOperatorId { get; private set; }
    public string? RevocationReason { get; private set; }

    public static PlatformAuthorizationDelegation Create(
        PlatformAuthorizationDelegationId id,
        PlatformOperatorId delegatorOperatorId,
        PlatformOperatorId delegateOperatorId,
        PlatformRoleId allowedRoleId,
        PlatformScope scope,
        DateTimeOffset createdAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        ActorReference createdBy,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Delegation ID cannot be empty.", nameof(id));
        if (delegatorOperatorId.IsEmpty)
            throw new ArgumentException("Delegator operator ID cannot be empty.", nameof(delegatorOperatorId));
        if (delegateOperatorId.IsEmpty)
            throw new ArgumentException("Delegate operator ID cannot be empty.", nameof(delegateOperatorId));
        if (allowedRoleId.IsEmpty)
            throw new ArgumentException("Allowed role ID cannot be empty.", nameof(allowedRoleId));
        ArgumentNullException.ThrowIfNull(scope);
        EnsurePlatformActor(createdBy);

        if (delegatorOperatorId == delegateOperatorId)
            throw new DomainRuleViolationException("An operator cannot delegate authority to themselves.");

        var createdUtc = createdAtUtc.ToUniversalTime();
        var fromUtc = effectiveFromUtc.ToUniversalTime();
        var untilUtc = effectiveUntilUtc?.ToUniversalTime();

        if (untilUtc.HasValue && untilUtc.Value <= fromUtc)
            throw new DomainRuleViolationException("EffectiveUntilUtc must be later than EffectiveFromUtc.");

        if (activateImmediately && createdUtc < fromUtc)
            throw new DomainRuleViolationException("Cannot activate a delegation before its EffectiveFromUtc.");

        if (activateImmediately && untilUtc.HasValue && createdUtc >= untilUtc.Value)
            throw new DomainRuleViolationException("Cannot activate a delegation that has already expired.");

        var initialStatus = activateImmediately
            ? PlatformAuthorizationDelegationStatus.Active
            : PlatformAuthorizationDelegationStatus.Pending;

        var delegation = new PlatformAuthorizationDelegation(
            id,
            delegatorOperatorId,
            delegateOperatorId,
            allowedRoleId,
            scope,
            fromUtc,
            untilUtc,
            initialStatus);

        delegation.SetCreatedAudit(createdUtc, createdBy);
        delegation.RaiseDomainEvent(new PlatformAuthorizationDelegationCreated(
            id,
            delegatorOperatorId,
            delegateOperatorId,
            allowedRoleId,
            scope,
            createdBy,
            createdUtc));

        return delegation;
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status != PlatformAuthorizationDelegationStatus.Pending)
            throw new DomainRuleViolationException($"A delegation in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        if (utcNow < EffectiveFromUtc)
            throw new DomainRuleViolationException("Delegation cannot be activated before its EffectiveFromUtc.");

        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Delegation has already expired and cannot be activated.");

        Status = PlatformAuthorizationDelegationStatus.Active;
        SetModifiedAudit(utcNow, actor);
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status != PlatformAuthorizationDelegationStatus.Active)
            throw new DomainRuleViolationException($"A delegation in the {Status} state cannot be suspended.");

        Status = PlatformAuthorizationDelegationStatus.Suspended;
        SetModifiedAudit(suspendedAtUtc.ToUniversalTime(), actor);
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status != PlatformAuthorizationDelegationStatus.Suspended)
            throw new DomainRuleViolationException($"A delegation in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        if (EffectiveUntilUtc.HasValue && utcNow >= EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Cannot reactivate an expired delegation.");

        Status = PlatformAuthorizationDelegationStatus.Active;
        SetModifiedAudit(utcNow, actor);
    }

    public void Revoke(
        DateTimeOffset revokedAtUtc,
        ActorReference actor,
        PlatformOperatorId? revokedByOperatorId = null,
        string? reason = null)
    {
        EnsurePlatformActor(actor);

        if (Status is PlatformAuthorizationDelegationStatus.Revoked or PlatformAuthorizationDelegationStatus.Expired)
            throw new DomainRuleViolationException($"A delegation in the {Status} state cannot be revoked.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = PlatformAuthorizationDelegationStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevokedByOperatorId = revokedByOperatorId;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformAuthorizationDelegationRevoked(Id, DelegateOperatorId, actor, utcNow));
    }

    public void Expire(DateTimeOffset evaluatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status is not (PlatformAuthorizationDelegationStatus.Active or PlatformAuthorizationDelegationStatus.Suspended))
            throw new DomainRuleViolationException($"A delegation in the {Status} state cannot expire.");

        var utcNow = evaluatedAtUtc.ToUniversalTime();
        if (!EffectiveUntilUtc.HasValue || utcNow < EffectiveUntilUtc.Value)
            throw new DomainRuleViolationException("Delegation has not reached its EffectiveUntilUtc.");

        Status = PlatformAuthorizationDelegationStatus.Expired;
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformAuthorizationDelegationExpired(Id, DelegateOperatorId, actor, utcNow));
    }

    public bool IsEffectiveAt(DateTimeOffset utcNow)
    {
        var checkUtc = utcNow.ToUniversalTime();
        return Status == PlatformAuthorizationDelegationStatus.Active
            && checkUtc >= EffectiveFromUtc
            && (!EffectiveUntilUtc.HasValue || checkUtc < EffectiveUntilUtc.Value);
    }

    public bool CanDelegate(PlatformRoleId roleId, PlatformScope requestedScope, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(requestedScope);

        return IsEffectiveAt(utcNow)
            && AllowedRoleId == roleId
            && Scope.Covers(requestedScope, allowPlatformWideInheritance: true);
    }

    private static void EnsurePlatformActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Platform IAM operations require a Platform-context actor.");
    }
}
