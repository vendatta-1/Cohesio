namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Root configuration section for third-party external identity providers (Google OIDC &amp; GitHub OAuth 2.0).
/// </summary>
public sealed class ExternalAuthOptions
{
    /// <summary>Configuration section path.</summary>
    public const string SectionName = "Cohesio:Iam:ExternalAuth";

    /// <summary>Gets or sets the lifetime in minutes of server-issued OAuth CSRF state nonces.</summary>
    public int OAuthStateLifetimeMinutes { get; set; } = 10;

    /// <summary>Gets or sets Google OIDC verification settings.</summary>
    public GoogleExternalAuthOptions Google { get; set; } = new();

    /// <summary>Gets or sets GitHub OAuth 2.0 code-exchange settings.</summary>
    public GitHubExternalAuthOptions GitHub { get; set; } = new();
}
