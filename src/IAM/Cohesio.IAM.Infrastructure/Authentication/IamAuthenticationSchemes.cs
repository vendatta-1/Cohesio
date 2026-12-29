namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Defines the three strictly isolated ASP.NET Core authentication schemes for Cohesio IAM.
/// A token issued for one identity context must never be accepted by another context's scheme.
/// </summary>
public static class IamAuthenticationSchemes
{
    /// <summary>JWT Bearer authentication scheme accepted exclusively by Platform IAM endpoints.</summary>
    public const string PlatformBearer = "Cohesio.Platform.Bearer";

    /// <summary>JWT Bearer authentication scheme accepted exclusively by Tenant Administration IAM endpoints.</summary>
    public const string TenantBearer = "Cohesio.Tenant.Bearer";

    /// <summary>JWT Bearer authentication scheme accepted exclusively by Academy IAM endpoints.</summary>
    public const string AcademyBearer = "Cohesio.Academy.Bearer";
}
