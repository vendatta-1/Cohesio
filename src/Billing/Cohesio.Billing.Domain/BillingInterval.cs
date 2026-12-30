namespace Cohesio.Billing.Domain;

/// <summary>Recurring billing cadence for a published <see cref="PlanVersion"/>.</summary>
public enum BillingInterval
{
    Monthly = 1,
    Yearly = 2
}
