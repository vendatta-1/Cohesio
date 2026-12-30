namespace Cohesio.Billing.Domain;

/// <summary>Settlement status of a <see cref="BillingRecord"/>.</summary>
public enum BillingRecordStatus
{
    Unpaid = 1,
    Paid = 2,
    Voided = 3
}
