namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Defines the ASP.NET Core authorization policy names used by IAM endpoints to enforce
/// identity-context-specific authentication before MediatR handlers execute fine-grained authorization.
/// </summary>
public static class IamAuthorizationPolicies
{
    /// <summary>Requires a valid Platform IAM bearer token carrying <c>cohesio:identity_context = Platform</c>.</summary>
    public const string PlatformAuthenticated = "Cohesio.IAM.PlatformAuthenticated";

    /// <summary>Requires a valid Tenant IAM bearer token carrying <c>cohesio:identity_context = Tenant</c>.</summary>
    public const string TenantAuthenticated = "Cohesio.IAM.TenantAuthenticated";

    /// <summary>
    /// Requires a valid Control Plane bearer token (<c>Platform</c> or <c>Tenant</c> scheme)
    /// for Tenant administration management routes while rejecting Academy tokens.
    /// </summary>
    public const string ControlPlaneAuthenticated = "Cohesio.IAM.ControlPlaneAuthenticated";

    /// <summary>Requires a valid Academy IAM bearer token carrying <c>cohesio:identity_context = Academy</c>.</summary>
    public const string AcademyAuthenticated = "Cohesio.IAM.AcademyAuthenticated";
}
