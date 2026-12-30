using System;
using Cohesio.Billing.Domain;

namespace Cohesio.Billing.Application.Invoices;

/// <summary>Read model representing a Tenant billing invoice.</summary>
public sealed record BillingRecordDto(Guid Id, Guid SubscriptionId, decimal Amount, string Currency, BillingRecordStatus Status, DateTimeOffset IssuedAtUtc, DateTimeOffset DueAtUtc, DateTimeOffset? SettledAtUtc)
{
    public static BillingRecordDto FromEntity(BillingRecord b) => new(b.Id, b.SubscriptionId, b.Amount, b.Currency, b.Status, b.IssuedAtUtc, b.DueAtUtc, b.SettledAtUtc);
}
