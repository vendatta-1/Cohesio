using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Billing.Domain;

/// <summary>Financial charge / invoice record associated with a Tenant subscription period.</summary>
public sealed class BillingRecord : AuditableGuidEntity
{
    private BillingRecord() : base(Guid.Empty)
    {
        Currency = "USD";
    }

    private BillingRecord(Guid id, Guid tenantId, Guid subscriptionId, decimal amount, string currency, DateTimeOffset issuedAtUtc, DateTimeOffset dueAtUtc) : base(id)
    {
        TenantId = tenantId;
        SubscriptionId = subscriptionId;
        Amount = amount;
        Currency = currency;
        IssuedAtUtc = issuedAtUtc;
        DueAtUtc = dueAtUtc;
        Status = amount == 0 ? BillingRecordStatus.Paid : BillingRecordStatus.Unpaid;
        SettledAtUtc = amount == 0 ? issuedAtUtc : null;
    }

    public Guid TenantId { get; private set; }
    public Guid SubscriptionId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public BillingRecordStatus Status { get; private set; }
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public DateTimeOffset DueAtUtc { get; private set; }
    public DateTimeOffset? SettledAtUtc { get; private set; }

    /// <summary>Creates a new billing record for a subscription charge.</summary>
    public static BillingRecord Create(Guid id, Guid tenantId, Guid subscriptionId, decimal amount, string currency, DateTimeOffset nowUtc, ActorReference actor)
    {
        var utc = nowUtc.ToUniversalTime();
        var record = new BillingRecord(id, tenantId, subscriptionId, amount, currency, utc, utc.AddDays(14));
        record.SetCreatedAudit(utc, actor);
        return record;
    }

    /// <summary>Marks this billing record as paid.</summary>
    public void MarkPaid(DateTimeOffset nowUtc, ActorReference actor)
    {
        var utc = nowUtc.ToUniversalTime();
        Status = BillingRecordStatus.Paid;
        SettledAtUtc = utc;
        SetModifiedAudit(utc, actor);
    }
}
