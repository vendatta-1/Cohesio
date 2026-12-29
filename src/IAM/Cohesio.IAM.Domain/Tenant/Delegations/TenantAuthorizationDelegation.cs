using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Delegations.Events;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Domain.Tenant.Delegations;

/// <summary>
/// Grants a TenantMembership limited authority to assign a permitted TenantRole within a TenantScope.
/// </summary>
public sealed class TenantAuthorizationDelegation : AggregateRoot<TenantAuthorizationDelegationId>
{
    private TenantAuthorizationDelegation() : base(default)
    {
        Scope = null!;
    }

    private TenantAuthorizationDelegation(
        TenantAuthorizationDelegationId id,
        Guid tenantId,
        TenantMembershipId grantingMembershipId,
        TenantMembershipId delegateMembershipId,
        TenantRoleId allowedRoleId,
        TenantScope scope,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        TenantAuthorizationDelegationStatus initialStatus)
        : base(id)
    {
        TenantId = tenantId;
        GrantingMembershipId = grantingMembershipId;
        DelegateMembershipId = delegateMembershipId;
        AllowedRoleId = allowedRoleId;
        Scope = scope;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveUntilUtc = effectiveUntilUtc;
        Status = initialStatus;
    }

    public Guid TenantId { get; private set; }
    public TenantMembershipId GrantingMembershipId { get; private set; }
    public TenantMembershipId DelegateMembershipId { get; private set; }
    public TenantRoleId AllowedRoleId { get; private set; }
    public TenantScope Scope { get; private set; }
    public TenantAuthorizationDelegationStatus Status { get; private set; }
    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public DateTimeOffset? EffectiveUntilUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }

    public static TenantAuthorizationDelegation Create(
        TenantAuthorizationDelegationId id,
        Guid tenantId,
        TenantMembershipId grantingMembershipId,
        TenantMembershipId delegateMembershipId,
        TenantRoleId allowedRoleId,
        TenantScope scope,
        DateTimeOffset createdAtUtc,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveUntilUtc,
        ActorReference createdBy,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Delegation ID cannot be empty.", nameof(id));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID cannot be empty.", nameof(tenantId));
        if (grantingMembershipId.IsEmpty)
            throw new ArgumentException("Granting membership ID cannot be empty.", nameof(grantingMembershipId));
        if (delegateMembershipId.IsEmpty)
            throw new ArgumentException("Delegate membership ID cannot be empty.", nameof(delegateMembershipId));
        if (allowedRoleId.IsEmpty)
            throw new ArgumentException("Allowed role ID cannot be empty.", nameof(allowedRoleId));
        ArgumentNullException.ThrowIfNull(scope);
        EnsureAuthorizedActor(createdBy, tenantId);

        if (grantingMembershipId == delegateMembershipId)
            throw new DomainRuleViolationException("A Tenant administrator cannot delegate authority to themselves.");

        if (scope.ScopeType == TenantScopeType.Tenant && scope.ScopeId != tenantId)
            throw new DomainRuleViolationException("A Tenant-scoped delegation must target its own Tenant.");

        var createdUtc = createdAtUtc.ToUniversalTime();
        var fromUtc = effectiveFromUtc.ToUniversalTime();
        var untilUtc = effectiveUntilUtc?.ToUniversalTime();

        if (untilUtc.HasValue && untilUtc.Value <= fromUtc)
            throw new DomainRuleViolationException("EffectiveUntilUtc must be later than EffectiveFromUtc.");

        if (activateImmediately && createdUtc < fromUtc)
            throw new DomainRuleViolationException("Cannot activate a delegation before its EffectiveFromUtc.");

        if (activateImmediately && untilUtc.HasValue && createdUtc >= untilUtc.Value)
            throw new DomainRuleViolationException("Cannot activate an expired delegation.");

        var initialStatus = activateImmediately
            ? TenantAuthorizationDelegationStatus.Active
            : TenantAuthorizationDelegationStatus.Pending;

        var delegation = new TenantAuthorizationDelegation(
            id,
            tenantId,
            grantingMembershipId,
            delegateMembershipId,
            allowedRoleId,
            scope,
            fromUtc,
            untilUtc,
            initialStatus);

        delegation.SetCreatedAudit(createdUtc, createdBy);
        delegation.RaiseDomainEvent(new TenantAuthorizationDelegationGranted(
            id,
            tenantId,
            grantingMembershipId,
            delegateMembershipId,
            allowedRoleId,
            scope,
            createdBy,
            createdUtc));

        return delegation;
    }

    public void Revoke(DateTimeOffset revokedAtUtc, ActorReference actor, string? reason = null)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status is TenantAuthorizationDelegationStatus.Revoked or TenantAuthorizationDelegationStatus.Expired)
            throw new DomainRuleViolationException($"A Tenant delegation in the {Status} state cannot be revoked.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = TenantAuthorizationDelegationStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantAuthorizationDelegationRevoked(Id, TenantId, DelegateMembershipId, actor, utcNow));
    }

    public bool IsEffectiveAt(DateTimeOffset utcNow)
    {
        var checkUtc = utcNow.ToUniversalTime();
        return Status == TenantAuthorizationDelegationStatus.Active
            && checkUtc >= EffectiveFromUtc
            && (!EffectiveUntilUtc.HasValue || checkUtc < EffectiveUntilUtc.Value);
    }

    public bool CanDelegate(TenantRoleId roleId, TenantScope requestedScope, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(requestedScope);

        return IsEffectiveAt(utcNow)
            && AllowedRoleId == roleId
            && Scope.Covers(requestedScope, TenantId, allowTenantWideInheritance: true);
    }

    private static void EnsureAuthorizedActor(ActorReference actor, Guid tenantId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IdentityContext == IdentityContext.Academy)
            throw new DomainRuleViolationException("Academy-context actors cannot manage Tenant delegations.");

        if (actor.IdentityContext == IdentityContext.Tenant && actor.ContextId != tenantId)
            throw new DomainRuleViolationException("A Tenant actor cannot manage delegations belonging to another Tenant.");
    }
}
