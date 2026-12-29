namespace Cohesio.IAM.Domain.Platform.Delegations;

public enum PlatformAuthorizationDelegationStatus
{
    Pending = 1,
    Active = 2,
    Suspended = 3,
    Revoked = 4,
    Expired = 5
}
