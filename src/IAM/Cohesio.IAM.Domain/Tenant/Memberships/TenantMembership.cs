using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships.Events;

namespace Cohesio.IAM.Domain.Tenant.Memberships;

/// <summary>
/// Represents an explicit administrative affiliation between one TenantAccount and one Tenant.
/// A TenantAccount may hold independent memberships across multiple Tenants.
/// </summary>
public sealed class TenantMembership : AggregateRoot<TenantMembershipId>
{
    private TenantMembership() : base(default)
    {
    }

    private TenantMembership(
        TenantMembershipId id,
        TenantAccountId tenantAccountId,
        Guid tenantId,
        TenantMembershipStatus initialStatus,
        DateTimeOffset? joinedAtUtc)
        : base(id)
    {
        TenantAccountId = tenantAccountId;
        TenantId = tenantId;
        Status = initialStatus;
        JoinedAtUtc = joinedAtUtc;
        Version = 1;
    }

    public TenantAccountId TenantAccountId { get; private set; }
    public Guid TenantId { get; private set; }
    public TenantMembershipStatus Status { get; private set; }
    public DateTimeOffset? JoinedAtUtc { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }
    public long Version { get; private set; }

    public bool IsEligibleForAuthorization => Status == TenantMembershipStatus.Active;

    public static TenantMembership Create(
        TenantMembershipId id,
        TenantAccountId tenantAccountId,
        Guid tenantId,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Tenant membership ID cannot be empty.", nameof(id));
        if (tenantAccountId.IsEmpty)
            throw new ArgumentException("Tenant account ID cannot be empty.", nameof(tenantAccountId));
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID cannot be empty.", nameof(tenantId));

        EnsureAuthorizedActor(createdBy, tenantId);

        var utcNow = createdAtUtc.ToUniversalTime();
        var status = activateImmediately ? TenantMembershipStatus.Active : TenantMembershipStatus.Pending;
        var membership = new TenantMembership(
            id,
            tenantAccountId,
            tenantId,
            status,
            activateImmediately ? utcNow : null);

        membership.SetCreatedAudit(utcNow, createdBy);
        membership.RaiseDomainEvent(new TenantMembershipCreated(id, tenantAccountId, tenantId, createdBy, utcNow));

        if (activateImmediately)
        {
            membership.RaiseDomainEvent(new TenantMembershipActivated(id, tenantAccountId, tenantId, createdBy, utcNow));
        }

        return membership;
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status != TenantMembershipStatus.Pending)
            throw new DomainRuleViolationException($"A Tenant Membership in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        Status = TenantMembershipStatus.Active;
        JoinedAtUtc = utcNow;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantMembershipActivated(Id, TenantAccountId, TenantId, actor, utcNow));
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status != TenantMembershipStatus.Active)
            throw new DomainRuleViolationException($"A Tenant Membership in the {Status} state cannot be suspended.");

        var utcNow = suspendedAtUtc.ToUniversalTime();
        Status = TenantMembershipStatus.Suspended;
        SuspendedAtUtc = utcNow;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantMembershipSuspended(Id, TenantAccountId, TenantId, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status != TenantMembershipStatus.Suspended)
            throw new DomainRuleViolationException($"A Tenant Membership in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        Status = TenantMembershipStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantMembershipReactivated(Id, TenantAccountId, TenantId, actor, utcNow));
    }

    public void Revoke(DateTimeOffset revokedAtUtc, ActorReference actor, string? reason = null)
    {
        EnsureAuthorizedActor(actor, TenantId);

        if (Status == TenantMembershipStatus.Revoked)
            throw new DomainRuleViolationException("A revoked Tenant Membership cannot be revoked again.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = TenantMembershipStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantMembershipRevoked(Id, TenantAccountId, TenantId, actor, utcNow));
    }

    private static void EnsureAuthorizedActor(ActorReference actor, Guid tenantId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IdentityContext == IdentityContext.Academy)
            throw new DomainRuleViolationException("Academy-context actors cannot manage Tenant memberships.");

        if (actor.IdentityContext == IdentityContext.Tenant && actor.ContextId != tenantId)
            throw new DomainRuleViolationException("A Tenant actor cannot manage memberships belonging to another Tenant.");
    }
}
