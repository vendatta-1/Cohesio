namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Defines the ASP.NET Core authorization policy names used by IAM endpoints to enforce
/// identity-context-specific authentication before MediatR handlers execute fine-grained authorization.
/// </summary>
public static class IamAuthorizationPolicies
{
    /// <summary>Requires a valid Platform IAM bearer token carrying <c>cohesio:identity_context = Platform</c>.</summary>
    public const string PlatformAuthenticated = "Cohesio.IAM.PlatformAuthenticated";

    /// <summary>Requires a valid Platform IAM bearer token with multi-factor assurance (<c>amr = mfa</c>).</summary>
    public const string PlatformAal2 = "Cohesio.IAM.PlatformAal2";

    /// <summary>Requires a valid Tenant IAM bearer token carrying <c>cohesio:identity_context = Tenant</c>.</summary>
    public const string TenantAuthenticated = "Cohesio.IAM.TenantAuthenticated";

    /// <summary>Requires a valid Tenant IAM bearer token with multi-factor assurance (<c>amr = mfa</c>).</summary>
    public const string TenantAal2 = "Cohesio.IAM.TenantAal2";

    /// <summary>
    /// Requires a valid Control Plane bearer token (<c>Platform</c> or <c>Tenant</c> scheme)
    /// for Tenant administration management routes while rejecting Academy tokens.
    /// </summary>
    public const string ControlPlaneAuthenticated = "Cohesio.IAM.ControlPlaneAuthenticated";

    /// <summary>Requires a valid Academy IAM bearer token carrying <c>cohesio:identity_context = Academy</c>.</summary>
    public const string AcademyAuthenticated = "Cohesio.IAM.AcademyAuthenticated";

    /// <summary>Requires a valid Academy IAM bearer token with multi-factor assurance (<c>amr = mfa</c>).</summary>
    public const string AcademyAal2 = "Cohesio.IAM.AcademyAal2";

    /// <summary>Prefix for dynamic Platform catalog permission policies (<c>Cohesio.IAM.Permission.Platform:{code}</c>).</summary>
    public const string PlatformPermissionPrefix = "Cohesio.IAM.Permission.Platform:";

    /// <summary>Prefix for dynamic Tenant catalog permission policies (<c>Cohesio.IAM.Permission.Tenant:{code}</c>).</summary>
    public const string TenantPermissionPrefix = "Cohesio.IAM.Permission.Tenant:";

    /// <summary>Prefix for dynamic Academy catalog permission policies (<c>Cohesio.IAM.Permission.Academy:{code}</c>).</summary>
    public const string AcademyPermissionPrefix = "Cohesio.IAM.Permission.Academy:";

    /// <summary>Builds a dynamic Platform permission policy name for <paramref name="permissionCode"/>.</summary>
    public static string PlatformPermission(string permissionCode) => $"{PlatformPermissionPrefix}{permissionCode}";

    /// <summary>Builds a dynamic Tenant permission policy name for <paramref name="permissionCode"/>.</summary>
    public static string TenantPermission(string permissionCode) => $"{TenantPermissionPrefix}{permissionCode}";

    /// <summary>Builds a dynamic Academy permission policy name for <paramref name="permissionCode"/>.</summary>
    public static string AcademyPermission(string permissionCode) => $"{AcademyPermissionPrefix}{permissionCode}";
}
