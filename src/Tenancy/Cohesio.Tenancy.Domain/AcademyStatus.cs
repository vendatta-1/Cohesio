namespace Cohesio.Tenancy.Domain;

/// <summary>Operational lifecycle status of an <see cref="Academy"/>.</summary>
public enum AcademyStatus
{
    Provisioning = 0,
    Active = 1,
    Suspended = 2,
    Archived = 3
}
