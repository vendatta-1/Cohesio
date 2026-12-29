using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators.Events;

namespace Cohesio.IAM.Domain.Platform.Operators;

/// <summary>
/// Represents a Cohesio platform operator identity and lifecycle in the Control Plane.
/// </summary>
public sealed class PlatformOperator : AggregateRoot<PlatformOperatorId>
{
    // EF Core constructor
    private PlatformOperator() : base(default)
    {
        DisplayName = string.Empty;
    }

    private PlatformOperator(
        PlatformOperatorId id,
        PlatformIdentityUserId identityUserId,
        string displayName)
        : base(id)
    {
        IdentityUserId = identityUserId;
        DisplayName = displayName;
        Status = PlatformOperatorStatus.PendingActivation;
    }

    public PlatformIdentityUserId IdentityUserId { get; private set; }
    public string DisplayName { get; private set; }
    public PlatformOperatorStatus Status { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    public DateTimeOffset? DeactivatedAtUtc { get; private set; }
    public long SecurityVersion { get; private set; }

    public bool IsEligibleForAuthorization => Status == PlatformOperatorStatus.Active;

    public static PlatformOperator Create(
        PlatformOperatorId id,
        PlatformIdentityUserId identityUserId,
        string displayName,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Platform operator ID cannot be empty.", nameof(id));
        if (identityUserId.IsEmpty)
            throw new ArgumentException("Platform Identity user ID cannot be empty.", nameof(identityUserId));

        var normalizedName = NormalizeDisplayName(displayName);
        EnsurePlatformActor(createdBy);

        var utcNow = createdAtUtc.ToUniversalTime();
        var platformOperator = new PlatformOperator(id, identityUserId, normalizedName);
        platformOperator.SetCreatedAudit(utcNow, createdBy);
        platformOperator.RaiseDomainEvent(
            new PlatformOperatorCreated(id, identityUserId, createdBy, utcNow));

        return platformOperator;
    }

    public void UpdateDisplayName(string displayName, DateTimeOffset updatedAtUtc, ActorReference updatedBy)
    {
        EnsurePlatformActor(updatedBy);

        if (Status == PlatformOperatorStatus.Deactivated)
            throw new DomainRuleViolationException("A deactivated Platform Operator cannot be updated.");

        var normalizedName = NormalizeDisplayName(displayName);
        DisplayName = normalizedName;
        SetModifiedAudit(updatedAtUtc.ToUniversalTime(), updatedBy);
    }

    public void Activate(DateTimeOffset activatedAtUtc, ActorReference activatedBy)
    {
        EnsureStatus(PlatformOperatorStatus.PendingActivation, "activated");
        var utcNow = activatedAtUtc.ToUniversalTime();

        TransitionTo(
            PlatformOperatorStatus.Active,
            utcNow,
            activatedBy,
            (occurredOnUtc, actor) => new PlatformOperatorActivated(Id, actor, occurredOnUtc));

        ActivatedAtUtc = utcNow;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, ActorReference suspendedBy)
    {
        EnsureStatus(PlatformOperatorStatus.Active, "suspended");
        var utcNow = suspendedAtUtc.ToUniversalTime();

        TransitionTo(
            PlatformOperatorStatus.Suspended,
            utcNow,
            suspendedBy,
            (occurredOnUtc, actor) => new PlatformOperatorSuspended(Id, actor, occurredOnUtc));

        SuspendedAtUtc = utcNow;
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference reactivatedBy)
    {
        EnsureStatus(PlatformOperatorStatus.Suspended, "reactivated");
        var utcNow = reactivatedAtUtc.ToUniversalTime();

        TransitionTo(
            PlatformOperatorStatus.Active,
            utcNow,
            reactivatedBy,
            (occurredOnUtc, actor) => new PlatformOperatorReactivated(Id, actor, occurredOnUtc));
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference deactivatedBy)
    {
        if (Status == PlatformOperatorStatus.Deactivated)
            throw new DomainRuleViolationException("A deactivated Platform Operator cannot be deactivated again.");

        var utcNow = deactivatedAtUtc.ToUniversalTime();

        TransitionTo(
            PlatformOperatorStatus.Deactivated,
            utcNow,
            deactivatedBy,
            (occurredOnUtc, actor) => new PlatformOperatorDeactivated(Id, actor, occurredOnUtc));

        DeactivatedAtUtc = utcNow;
    }

    private void TransitionTo(
        PlatformOperatorStatus status,
        DateTimeOffset occurredOnUtc,
        ActorReference actor,
        Func<DateTimeOffset, ActorReference, PlatformOperatorDomainEvent> createEvent)
    {
        EnsurePlatformActor(actor);

        var nextSecurityVersion = checked(SecurityVersion + 1);
        var domainEvent = createEvent(occurredOnUtc, actor);

        SetModifiedAudit(occurredOnUtc, actor);
        Status = status;
        SecurityVersion = nextSecurityVersion;
        RaiseDomainEvent(domainEvent);
    }

    private void EnsureStatus(PlatformOperatorStatus expectedStatus, string operation)
    {
        if (Status != expectedStatus)
            throw new DomainRuleViolationException(
                $"A Platform Operator in the {Status} state cannot be {operation}.");
    }

    private static string NormalizeDisplayName(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        var trimmed = displayName.Trim();
        if (trimmed.Length > 200)
            throw new DomainRuleViolationException("Platform Operator display name cannot exceed 200 characters.");
        return trimmed;
    }

    private static void EnsurePlatformActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Platform IAM operations require a Platform-context actor.");
    }
}
