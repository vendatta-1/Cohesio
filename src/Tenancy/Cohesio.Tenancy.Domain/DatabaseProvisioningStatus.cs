namespace Cohesio.Tenancy.Domain;

/// <summary>Provisioning lifecycle status of an Academy's operational database registration.</summary>
public enum DatabaseProvisioningStatus
{
    Pending = 0,
    Ready = 1,
    Failed = 2
}
