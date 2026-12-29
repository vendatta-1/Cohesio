using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships.Events;

namespace Cohesio.IAM.Domain.Academy.Memberships;

/// <summary>
/// Represents an AcademyAccount's participation lifecycle inside its Academy (ADR-0022).
/// Membership is separate from authentication and does not implicitly grant roles.
/// </summary>
public sealed class AcademyMembership : AggregateRoot<AcademyMembershipId>
{
    private AcademyMembership() : base(default)
    {
    }

    private AcademyMembership(
        AcademyMembershipId id,
        Guid academyId,
        AcademyAccountId academyAccountId,
        AcademyMembershipStatus initialStatus,
        DateTimeOffset? joinedAtUtc)
        : base(id)
    {
        AcademyId = academyId;
        AcademyAccountId = academyAccountId;
        Status = initialStatus;
        JoinedAtUtc = joinedAtUtc;
        Version = 1;
    }

    public Guid AcademyId { get; private set; }
    public AcademyAccountId AcademyAccountId { get; private set; }
    public AcademyMembershipStatus Status { get; private set; }
    public DateTimeOffset? JoinedAtUtc { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }
    public long Version { get; private set; }

    public bool IsEligibleForAuthorization => Status == AcademyMembershipStatus.Active;

    public static AcademyMembership Create(
        AcademyMembershipId id,
        Guid academyId,
        AcademyAccountId academyAccountId,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy,
        bool activateImmediately = false)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Academy membership ID cannot be empty.", nameof(id));
        if (academyId == Guid.Empty)
            throw new ArgumentException("Academy ID cannot be empty.", nameof(academyId));
        if (academyAccountId.IsEmpty)
            throw new ArgumentException("Academy account ID cannot be empty.", nameof(academyAccountId));

        EnsureAcademyActor(createdBy, academyId);

        var utcNow = createdAtUtc.ToUniversalTime();
        var status = activateImmediately ? AcademyMembershipStatus.Active : AcademyMembershipStatus.Pending;
        var membership = new AcademyMembership(
            id,
            academyId,
            academyAccountId,
            status,
            activateImmediately ? utcNow : null);

        membership.SetCreatedAudit(utcNow, createdBy);
        membership.RaiseDomainEvent(new AcademyMembershipCreated(id, academyId, academyAccountId, createdBy, utcNow));

        if (activateImmediately)
        {
            membership.RaiseDomainEvent(new AcademyMembershipActivated(id, academyId, academyAccountId, createdBy, utcNow));
        }

        return membership;
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyMembershipStatus.Pending)
            throw new DomainRuleViolationException($"An Academy membership in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        Status = AcademyMembershipStatus.Active;
        JoinedAtUtc = utcNow;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyMembershipActivated(Id, AcademyId, AcademyAccountId, actor, utcNow));
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyMembershipStatus.Active)
            throw new DomainRuleViolationException($"An Academy membership in the {Status} state cannot be suspended.");

        var utcNow = suspendedAtUtc.ToUniversalTime();
        Status = AcademyMembershipStatus.Suspended;
        SuspendedAtUtc = utcNow;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyMembershipSuspended(Id, AcademyId, AcademyAccountId, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyMembershipStatus.Suspended)
            throw new DomainRuleViolationException($"An Academy membership in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        Status = AcademyMembershipStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyMembershipActivated(Id, AcademyId, AcademyAccountId, actor, utcNow));
    }

    public void Revoke(DateTimeOffset revokedAtUtc, ActorReference actor, string? reason = null)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status == AcademyMembershipStatus.Revoked)
            throw new DomainRuleViolationException("A revoked Academy membership cannot be revoked again.");

        var utcNow = revokedAtUtc.ToUniversalTime();
        Status = AcademyMembershipStatus.Revoked;
        RevokedAtUtc = utcNow;
        RevocationReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyMembershipRevoked(Id, AcademyId, AcademyAccountId, actor, utcNow));
    }

    private static void EnsureAcademyActor(ActorReference actor, Guid academyId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Academy || actor.ContextId != academyId)
            throw new DomainRuleViolationException("Academy membership operations require an actor belonging to the same Academy.");
    }
}
