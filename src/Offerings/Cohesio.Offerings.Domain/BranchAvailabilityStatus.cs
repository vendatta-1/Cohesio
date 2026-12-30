namespace Cohesio.Offerings.Domain;

/// <summary>Governance status of whether a Branch is authorized to offer a Course.</summary>
public enum BranchAvailabilityStatus
{
    PendingApproval = 0,
    Approved = 1,
    Rejected = 2,
    Revoked = 3
}
