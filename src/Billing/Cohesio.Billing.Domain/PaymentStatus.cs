namespace Cohesio.Billing.Domain;

/// <summary>Outcome status of a provider-independent <see cref="Payment"/> record.</summary>
public enum PaymentStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
    Refunded = 3
}
