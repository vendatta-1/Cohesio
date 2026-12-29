namespace Cohesio.IAM.Domain.Tenant.Delegations;

public enum TenantAuthorizationDelegationStatus
{
    Pending = 1,
    Active = 2,
    Suspended = 3,
    Revoked = 4,
    Expired = 5
}
