using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Billing.Domain;

/// <summary>Control Plane aggregate root representing a Tenant's commercial subscription (ADR-0014).</summary>
public sealed class Subscription : AuditableGuidEntity
{
    private Subscription() : base(Guid.Empty)
    {
    }

    private Subscription(Guid id, Guid tenantId, Guid currentPlanVersionId, SubscriptionStatus status, DateTimeOffset startedAtUtc, DateTimeOffset currentPeriodStartUtc, DateTimeOffset currentPeriodEndUtc) : base(id)
    {
        TenantId = tenantId;
        CurrentPlanVersionId = currentPlanVersionId;
        Status = status;
        StartedAtUtc = startedAtUtc;
        CurrentPeriodStartUtc = currentPeriodStartUtc;
        CurrentPeriodEndUtc = currentPeriodEndUtc;
        ConcurrencyVersion = 1;
    }

    public Guid TenantId { get; private set; }
    public Guid CurrentPlanVersionId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset CurrentPeriodStartUtc { get; private set; }
    public DateTimeOffset CurrentPeriodEndUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates a new active or trialing <see cref="Subscription"/>.</summary>
    public static Subscription Create(Guid id, Guid tenantId, Guid planVersionId, BillingInterval interval, DateTimeOffset nowUtc, ActorReference actor, bool startAsTrial = false)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty || planVersionId == Guid.Empty)
            throw new DomainRuleViolationException("SubscriptionId, TenantId, and PlanVersionId are required.");

        var utc = nowUtc.ToUniversalTime();
        var periodEnd = interval == BillingInterval.Yearly ? utc.AddYears(1) : utc.AddMonths(1);
        var sub = new Subscription(id, tenantId, planVersionId, startAsTrial ? SubscriptionStatus.Trialing : SubscriptionStatus.Active, utc, utc, periodEnd);
        sub.SetCreatedAudit(utc, actor);
        return sub;
    }

    /// <summary>Changes the active plan version for this subscription.</summary>
    public void ChangePlanVersion(Guid newPlanVersionId, BillingInterval interval, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (newPlanVersionId == Guid.Empty)
            throw new DomainRuleViolationException("PlanVersionId cannot be empty.");

        var utc = nowUtc.ToUniversalTime();
        CurrentPlanVersionId = newPlanVersionId;
        Status = SubscriptionStatus.Active;
        CurrentPeriodStartUtc = utc;
        CurrentPeriodEndUtc = interval == BillingInterval.Yearly ? utc.AddYears(1) : utc.AddMonths(1);
        ConcurrencyVersion++;
        SetModifiedAudit(utc, actor);
    }
}
