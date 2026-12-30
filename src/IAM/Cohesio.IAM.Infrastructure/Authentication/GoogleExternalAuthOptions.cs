namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Configuration options for server-side Google OIDC ID token verification against Google's JWKS endpoint.
/// </summary>
public sealed class GoogleExternalAuthOptions
{
    /// <summary>Gets or sets whether Google sign-in and account linking are enabled.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the expected Google OAuth 2.0 Client ID (<c>aud</c> claim).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the OpenID Connect discovery metadata URL.</summary>
    public string MetadataAddress { get; set; } = "https://accounts.google.com/.well-known/openid-configuration";

    /// <summary>Gets or sets the accepted Google token issuers.</summary>
    public string[] ValidIssuers { get; set; } = ["https://accounts.google.com", "accounts.google.com"];
}
