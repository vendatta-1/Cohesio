namespace Cohesio.IAM.Domain.Academy.Scopes;

/// <summary>
/// Authorization scope types owned exclusively by Academy IAM (Platform and Tenant are excluded).
/// </summary>
public enum AcademyScopeType
{
    Academy = 1,
    Branch = 2,
    Resource = 3
}
