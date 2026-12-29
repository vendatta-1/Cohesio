namespace Cohesio.IAM.Domain.Tenant.Scopes;

/// <summary>
/// Authorization scope types owned exclusively by Tenant IAM (Platform and Branch are excluded).
/// </summary>
public enum TenantScopeType
{
    Tenant = 1,
    Academy = 2,
    Resource = 3
}
