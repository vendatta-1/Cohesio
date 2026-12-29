using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Accounts.Events;

namespace Cohesio.IAM.Domain.Tenant.Accounts;

/// <summary>
/// Represents a customer-side administrative identity in the Control Plane.
/// A TenantAccount does not automatically belong to any Tenant without an active TenantMembership.
/// </summary>
public sealed class TenantAccount : AggregateRoot<TenantAccountId>
{
    private TenantAccount() : base(default)
    {
        DisplayName = string.Empty;
        ContactEmail = string.Empty;
    }

    private TenantAccount(
        TenantAccountId id,
        TenantIdentityUserId identityUserId,
        string displayName,
        string contactEmail)
        : base(id)
    {
        IdentityUserId = identityUserId;
        DisplayName = displayName;
        ContactEmail = contactEmail;
        Status = TenantAccountStatus.PendingActivation;
    }

    public TenantIdentityUserId IdentityUserId { get; private set; }
    public string DisplayName { get; private set; }
    public string ContactEmail { get; private set; }
    public TenantAccountStatus Status { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    public DateTimeOffset? DeactivatedAtUtc { get; private set; }
    public long SecurityVersion { get; private set; }

    public bool IsEligibleForAuthentication => Status == TenantAccountStatus.Active;

    public static TenantAccount Create(
        TenantAccountId id,
        TenantIdentityUserId identityUserId,
        string displayName,
        string contactEmail,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Tenant account ID cannot be empty.", nameof(id));
        if (identityUserId.IsEmpty)
            throw new ArgumentException("Tenant Identity user ID cannot be empty.", nameof(identityUserId));

        EnsureAuthorizedActor(createdBy);
        var normalizedName = NormalizeRequired(displayName, "Display name", 200);
        var normalizedEmail = NormalizeEmail(contactEmail);

        var utcNow = createdAtUtc.ToUniversalTime();
        var account = new TenantAccount(id, identityUserId, normalizedName, normalizedEmail);
        account.SetCreatedAudit(utcNow, createdBy);
        account.RaiseDomainEvent(new TenantAccountCreated(id, identityUserId, createdBy, utcNow));

        return account;
    }

    public void UpdateProfile(string displayName, string contactEmail, DateTimeOffset updatedAtUtc, ActorReference actor)
    {
        EnsureAuthorizedActor(actor);

        if (Status == TenantAccountStatus.Deactivated)
            throw new DomainRuleViolationException("A deactivated Tenant Account cannot be updated.");

        DisplayName = NormalizeRequired(displayName, "Display name", 200);
        ContactEmail = NormalizeEmail(contactEmail);
        SetModifiedAudit(updatedAtUtc.ToUniversalTime(), actor);
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference actor)
    {
        EnsureStatus(TenantAccountStatus.PendingActivation, "activated");
        var utcNow = activatedAtUtc.ToUniversalTime();

        TransitionTo(
            TenantAccountStatus.Active,
            utcNow,
            actor,
            (occurredOnUtc, a) => new TenantAccountActivated(Id, a, occurredOnUtc));

        ActivatedAtUtc = utcNow;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference actor)
    {
        EnsureStatus(TenantAccountStatus.Active, "suspended");
        var utcNow = suspendedAtUtc.ToUniversalTime();

        TransitionTo(
            TenantAccountStatus.Suspended,
            utcNow,
            actor,
            (occurredOnUtc, a) => new TenantAccountSuspended(Id, a, occurredOnUtc));

        SuspendedAtUtc = utcNow;
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureStatus(TenantAccountStatus.Suspended, "reactivated");
        var utcNow = reactivatedAtUtc.ToUniversalTime();

        TransitionTo(
            TenantAccountStatus.Active,
            utcNow,
            actor,
            (occurredOnUtc, a) => new TenantAccountReactivated(Id, a, occurredOnUtc));
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference actor)
    {
        if (Status == TenantAccountStatus.Deactivated)
            throw new DomainRuleViolationException("A deactivated Tenant Account cannot be deactivated again.");

        var utcNow = deactivatedAtUtc.ToUniversalTime();

        TransitionTo(
            TenantAccountStatus.Deactivated,
            utcNow,
            actor,
            (occurredOnUtc, a) => new TenantAccountDeactivated(Id, a, occurredOnUtc));

        DeactivatedAtUtc = utcNow;
    }

    private void TransitionTo(
        TenantAccountStatus targetStatus,
        DateTimeOffset occurredOnUtc,
        ActorReference actor,
        Func<DateTimeOffset, ActorReference, TenantAccountDomainEvent> createEvent)
    {
        EnsureAuthorizedActor(actor);

        var nextSecurityVersion = checked(SecurityVersion + 1);
        var domainEvent = createEvent(occurredOnUtc, actor);

        SetModifiedAudit(occurredOnUtc, actor);
        Status = targetStatus;
        SecurityVersion = nextSecurityVersion;
        RaiseDomainEvent(domainEvent);
    }

    private void EnsureStatus(TenantAccountStatus expected, string operation)
    {
        if (Status != expected)
            throw new DomainRuleViolationException($"A Tenant Account in the {Status} state cannot be {operation}.");
    }

    private static string NormalizeRequired(string value, string fieldName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainRuleViolationException($"{fieldName} cannot exceed {maxLength} characters.");
        return trimmed;
    }

    private static string NormalizeEmail(string email)
    {
        var trimmed = NormalizeRequired(email, "Contact email", 256).ToLowerInvariant();
        if (!trimmed.Contains('@') || trimmed.StartsWith('@') || trimmed.EndsWith('@'))
            throw new DomainRuleViolationException("Contact email must be a valid email address.");
        return trimmed;
    }

    private static void EnsureAuthorizedActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext == IdentityContext.Academy)
            throw new DomainRuleViolationException("Academy-context actors cannot manage Tenant IAM accounts.");
    }
}
