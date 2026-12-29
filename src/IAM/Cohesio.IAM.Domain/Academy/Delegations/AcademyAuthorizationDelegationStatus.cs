namespace Cohesio.IAM.Domain.Academy.Delegations;

/// <summary>
/// Defines the lifecycle states of an <see cref="AcademyAuthorizationDelegation"/>.
/// </summary>
public enum AcademyAuthorizationDelegationStatus
{
    /// <summary>Delegation has been created and is awaiting approval or activation.</summary>
    Pending = 1,

    /// <summary>Delegation is active and authorizes eligible role assignments within its scope.</summary>
    Active = 2,

    /// <summary>Delegation is temporarily disabled.</summary>
    Suspended = 3,

    /// <summary>Delegation has been permanently withdrawn.</summary>
    Revoked = 4,

    /// <summary>Delegation validity window has ended.</summary>
    Expired = 5
}
