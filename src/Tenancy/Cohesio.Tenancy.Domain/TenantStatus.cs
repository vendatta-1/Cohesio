namespace Cohesio.Tenancy.Domain;

/// <summary>Operational lifecycle status of a customer <see cref="Tenant"/> organization.</summary>
public enum TenantStatus
{
    Active = 1,
    Suspended = 2,
    Archived = 3
}
