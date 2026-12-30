namespace Cohesio.Billing.Domain;

/// <summary>Commercial lifecycle status of a Tenant's <see cref="Subscription"/>.</summary>
public enum SubscriptionStatus
{
    Trialing = 1,
    Active = 2,
    PastDue = 3,
    Cancelled = 4,
    Expired = 5
}
