using System;
using Cohesio.Billing.Domain;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Xunit;

namespace Cohesio.Billing.Domain.Tests;

/// <summary>Unit tests for Subscription &amp; Billing domain aggregates and invariants.</summary>
public sealed class BillingDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly ActorReference PlatformActor = new(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

    [Fact]
    public void Subscription_sets_billing_period_and_supports_plan_version_upgrade()
    {
        var tenantId = Guid.NewGuid();
        var v1Id = Guid.NewGuid();
        var v2Id = Guid.NewGuid();

        var sub = Subscription.Create(Guid.NewGuid(), tenantId, v1Id, BillingInterval.Monthly, Now, PlatformActor, startAsTrial: true);
        Assert.Equal(SubscriptionStatus.Trialing, sub.Status);
        Assert.Equal(Now.AddMonths(1), sub.CurrentPeriodEndUtc);

        sub.ChangePlanVersion(v2Id, BillingInterval.Yearly, Now.AddDays(5), PlatformActor);
        Assert.Equal(SubscriptionStatus.Active, sub.Status);
        Assert.Equal(v2Id, sub.CurrentPlanVersionId);
        Assert.Equal(Now.AddDays(5).AddYears(1), sub.CurrentPeriodEndUtc);
        Assert.Throws<DomainRuleViolationException>(() => sub.ChangePlanVersion(Guid.Empty, BillingInterval.Monthly, Now, PlatformActor));
    }

    [Fact]
    public void Payment_and_BillingRecord_track_settlement_cleanly()
    {
        var tenantId = Guid.NewGuid();
        var subId = Guid.NewGuid();
        var invoice = BillingRecord.Create(Guid.NewGuid(), tenantId, subId, 49.00m, "USD", Now, PlatformActor);
        Assert.Equal(BillingRecordStatus.Unpaid, invoice.Status);

        var payment = Payment.CreateConfirmed(Guid.NewGuid(), tenantId, subId, invoice.Id, 49.00m, "USD", "Stripe", "pi_123", Now, PlatformActor);
        invoice.MarkPaid(Now, PlatformActor);

        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal(BillingRecordStatus.Paid, invoice.Status);
    }
}
