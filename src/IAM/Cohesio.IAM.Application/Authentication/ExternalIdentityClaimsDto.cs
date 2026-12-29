namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Verified identity assertion received from an external authentication provider callback (Google OIDC or GitHub OAuth).
/// </summary>
/// <param name="Provider">The external provider that authenticated the user.</param>
/// <param name="ProviderSubjectId">Immutable provider-specific subject identifier (Google <c>sub</c> or GitHub numeric user ID).</param>
/// <param name="Email">Optional primary email reported by the provider.</param>
/// <param name="EmailVerified">Indicates whether the external provider explicitly verified ownership of <paramref name="Email"/>.</param>
/// <param name="DisplayName">Optional human-readable display name reported by the provider.</param>
public sealed record ExternalIdentityClaimsDto(
    ExternalAuthProvider Provider,
    string ProviderSubjectId,
    string? Email,
    bool EmailVerified,
    string? DisplayName);
