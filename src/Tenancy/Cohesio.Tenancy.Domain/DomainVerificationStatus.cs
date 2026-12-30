namespace Cohesio.Tenancy.Domain;

/// <summary>Verification status of an <see cref="AcademyDomain"/> hostname.</summary>
public enum DomainVerificationStatus
{
    Pending = 0,
    Verified = 1,
    Failed = 2
}
