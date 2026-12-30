using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Billing.Domain;

/// <summary>Provider-independent payment outcome record tied to a Tenant subscription and billing record (ADR-0016).</summary>
public sealed class Payment : AuditableGuidEntity
{
    private Payment() : base(Guid.Empty)
    {
        Currency = "USD";
        Provider = "Manual";
        ProviderReference = string.Empty;
    }

    private Payment(Guid id, Guid tenantId, Guid subscriptionId, Guid billingRecordId, decimal amount, string currency, string provider, string providerReference, DateTimeOffset confirmedAtUtc) : base(id)
    {
        TenantId = tenantId;
        SubscriptionId = subscriptionId;
        BillingRecordId = billingRecordId;
        Amount = amount;
        Currency = currency;
        Provider = provider;
        ProviderReference = providerReference;
        Status = PaymentStatus.Succeeded;
        ConfirmedAtUtc = confirmedAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid SubscriptionId { get; private set; }
    public Guid BillingRecordId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public string Provider { get; private set; }
    public string ProviderReference { get; private set; }
    public PaymentStatus Status { get; private set; }
    public DateTimeOffset? ConfirmedAtUtc { get; private set; }

    /// <summary>Records a confirmed payment settlement.</summary>
    public static Payment CreateConfirmed(Guid id, Guid tenantId, Guid subscriptionId, Guid billingRecordId, decimal amount, string currency, string provider, string providerReference, DateTimeOffset nowUtc, ActorReference actor)
    {
        var utc = nowUtc.ToUniversalTime();
        var payment = new Payment(id, tenantId, subscriptionId, billingRecordId, amount, currency, string.IsNullOrWhiteSpace(provider) ? "Manual" : provider.Trim(), string.IsNullOrWhiteSpace(providerReference) ? $"ref_{id:N}" : providerReference.Trim(), utc);
        payment.SetCreatedAudit(utc, actor);
        return payment;
    }
}
