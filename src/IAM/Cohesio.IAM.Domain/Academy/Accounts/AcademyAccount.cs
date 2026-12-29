using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Accounts.Events;

namespace Cohesio.IAM.Domain.Academy.Accounts;

/// <summary>
/// Represents an Academy-local authentication identity inside one dedicated Academy database (ADR-0021).
/// Keeps authentication lockout distinct from administrative suspension.
/// </summary>
public sealed class AcademyAccount : AggregateRoot<AcademyAccountId>
{
    private AcademyAccount() : base(default)
    {
        LoginIdentifier = string.Empty;
        NormalizedLoginIdentifier = string.Empty;
    }

    private AcademyAccount(
        AcademyAccountId id,
        Guid academyId,
        AcademyIdentityUserId identityUserId,
        string loginIdentifier,
        string? email)
        : base(id)
    {
        AcademyId = academyId;
        IdentityUserId = identityUserId;
        LoginIdentifier = loginIdentifier;
        NormalizedLoginIdentifier = loginIdentifier.ToUpperInvariant();
        Email = email;
        Status = AcademyAccountStatus.PendingActivation;
    }

    public Guid AcademyId { get; private set; }
    public AcademyIdentityUserId IdentityUserId { get; private set; }
    public string LoginIdentifier { get; private set; }
    public string NormalizedLoginIdentifier { get; private set; }
    public string? Email { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public AcademyAccountStatus Status { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    public DateTimeOffset? DeactivatedAtUtc { get; private set; }
    public long SecurityStampVersion { get; private set; }

    public bool IsEligibleForAuthentication => Status == AcademyAccountStatus.Active;

    public static AcademyAccount Create(
        AcademyAccountId id,
        Guid academyId,
        AcademyIdentityUserId identityUserId,
        string loginIdentifier,
        string? email,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Academy account ID cannot be empty.", nameof(id));
        if (academyId == Guid.Empty)
            throw new ArgumentException("Academy ID cannot be empty.", nameof(academyId));
        if (identityUserId.IsEmpty)
            throw new ArgumentException("Academy Identity user ID cannot be empty.", nameof(identityUserId));

        ArgumentException.ThrowIfNullOrWhiteSpace(loginIdentifier);
        EnsureAcademyActor(createdBy, academyId);

        var trimmedLogin = loginIdentifier.Trim();
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        var utcNow = createdAtUtc.ToUniversalTime();

        var account = new AcademyAccount(id, academyId, identityUserId, trimmedLogin, normalizedEmail);
        account.SetCreatedAudit(utcNow, createdBy);
        account.RaiseDomainEvent(new AcademyAccountCreated(id, academyId, identityUserId, createdBy, utcNow));

        return account;
    }

    public void ConfirmEmail(DateTimeOffset confirmedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (string.IsNullOrWhiteSpace(Email))
            throw new DomainRuleViolationException("Cannot confirm email when no email is associated with the account.");

        EmailConfirmed = true;
        SetModifiedAudit(confirmedAtUtc.ToUniversalTime(), actor);
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyAccountStatus.PendingActivation)
            throw new DomainRuleViolationException($"An Academy account in the {Status} state cannot be activated.");

        var utcNow = activatedAtUtc.ToUniversalTime();
        TransitionTo(
            AcademyAccountStatus.Active,
            utcNow,
            actor,
            (ts, a) => new AcademyAccountActivated(Id, AcademyId, a, ts));

        ActivatedAtUtc = utcNow;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status is not (AcademyAccountStatus.Active or AcademyAccountStatus.Locked))
            throw new DomainRuleViolationException($"An Academy account in the {Status} state cannot be suspended.");

        var utcNow = suspendedAtUtc.ToUniversalTime();
        TransitionTo(
            AcademyAccountStatus.Suspended,
            utcNow,
            actor,
            (ts, a) => new AcademyAccountSuspended(Id, AcademyId, a, ts));

        SuspendedAtUtc = utcNow;
    }

    public void Lock(DateTimeOffset lockedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyAccountStatus.Active)
            throw new DomainRuleViolationException($"An Academy account in the {Status} state cannot be locked.");

        var utcNow = lockedAtUtc.ToUniversalTime();
        TransitionTo(
            AcademyAccountStatus.Locked,
            utcNow,
            actor,
            (ts, a) => new AcademyAccountLocked(Id, AcademyId, a, ts));
    }

    public void ClearLockout(DateTimeOffset unlockedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        // Clearing a lockout must never override an administrative suspension (Academy Lifecycle §3.5)
        if (Status != AcademyAccountStatus.Locked)
            throw new DomainRuleViolationException($"Cannot clear lockout on an Academy account in the {Status} state.");

        var utcNow = unlockedAtUtc.ToUniversalTime();
        TransitionTo(
            AcademyAccountStatus.Active,
            utcNow,
            actor,
            (ts, a) => new AcademyAccountReactivated(Id, AcademyId, a, ts));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status != AcademyAccountStatus.Suspended)
            throw new DomainRuleViolationException($"An Academy account in the {Status} state cannot be reactivated.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        TransitionTo(
            AcademyAccountStatus.Active,
            utcNow,
            actor,
            (ts, a) => new AcademyAccountReactivated(Id, AcademyId, a, ts));
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (Status == AcademyAccountStatus.Deactivated)
            throw new DomainRuleViolationException("A deactivated Academy account cannot be deactivated again.");

        var utcNow = deactivatedAtUtc.ToUniversalTime();
        TransitionTo(
            AcademyAccountStatus.Deactivated,
            utcNow,
            actor,
            (ts, a) => new AcademyAccountDeactivated(Id, AcademyId, a, ts));

        DeactivatedAtUtc = utcNow;
    }

    private void TransitionTo(
        AcademyAccountStatus status,
        DateTimeOffset occurredOnUtc,
        ActorReference actor,
        Func<DateTimeOffset, ActorReference, AcademyAccountDomainEvent> createEvent)
    {
        var nextVersion = checked(SecurityStampVersion + 1);
        var ev = createEvent(occurredOnUtc, actor);

        SetModifiedAudit(occurredOnUtc, actor);
        Status = status;
        SecurityStampVersion = nextVersion;
        RaiseDomainEvent(ev);
    }

    private static void EnsureAcademyActor(ActorReference actor, Guid academyId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Academy || actor.ContextId != academyId)
            throw new DomainRuleViolationException("Academy IAM operations require an actor belonging to the same Academy context.");
    }
}
