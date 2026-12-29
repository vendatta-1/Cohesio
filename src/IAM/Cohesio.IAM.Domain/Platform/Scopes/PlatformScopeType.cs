namespace Cohesio.IAM.Domain.Platform.Scopes;

/// <summary>
/// Authorization scope types owned exclusively by Platform IAM.
/// </summary>
public enum PlatformScopeType
{
    Platform = 1,
    Tenant = 2,
    Academy = 3,
    Resource = 4
}
