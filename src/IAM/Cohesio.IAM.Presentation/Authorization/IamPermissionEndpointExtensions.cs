using Cohesio.IAM.Application.Authentication;
using Microsoft.AspNetCore.Builder;

namespace Cohesio.IAM.Presentation.Authorization;

/// <summary>
/// Fluent Minimal API endpoint metadata extensions enforcing server-side Cohesio catalog permissions
/// via <see cref="IamAuthorizationPolicies"/> and <c>IamPermissionAuthorizationHandler</c>.
/// </summary>
public static class IamPermissionEndpointExtensions
{
    /// <summary>Requires the caller to hold the specified Platform IAM catalog permission.</summary>
    public static TBuilder RequirePlatformPermission<TBuilder>(this TBuilder builder, string permissionCode)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(IamAuthorizationPolicies.PlatformPermission(permissionCode));

    /// <summary>Requires the caller to hold the specified Tenant IAM catalog permission.</summary>
    public static TBuilder RequireTenantPermission<TBuilder>(this TBuilder builder, string permissionCode)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(IamAuthorizationPolicies.TenantPermission(permissionCode));

    /// <summary>Requires the caller to hold the specified Academy IAM catalog permission.</summary>
    public static TBuilder RequireAcademyPermission<TBuilder>(this TBuilder builder, string permissionCode)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(IamAuthorizationPolicies.AcademyPermission(permissionCode));
}
