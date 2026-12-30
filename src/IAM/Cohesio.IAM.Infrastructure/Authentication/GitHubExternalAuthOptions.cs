using System;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Configuration options for server-side GitHub OAuth 2.0 Authorization Code (+ PKCE) exchange.
/// </summary>
public sealed class GitHubExternalAuthOptions
{
    /// <summary>Gets or sets whether GitHub sign-in and account linking are enabled.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the GitHub OAuth App Client ID.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the GitHub OAuth App Client Secret (loaded via secrets/environment).</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Gets or sets the GitHub OAuth access-token exchange endpoint.</summary>
    public string TokenEndpoint { get; set; } = "https://github.com/login/oauth/access_token";

    /// <summary>Gets or sets the GitHub API profile endpoint.</summary>
    public string UserEndpoint { get; set; } = "https://api.github.com/user";

    /// <summary>Gets or sets the GitHub API verified-emails endpoint.</summary>
    public string UserEmailsEndpoint { get; set; } = "https://api.github.com/user/emails";

    /// <summary>Gets or sets the exact allow-list of permitted OAuth redirect URIs.</summary>
    public string[] AllowedRedirectUris { get; set; } = Array.Empty<string>();
}
