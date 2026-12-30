namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Configuration options governing IAM transactional email templates and development diagnostics.
/// </summary>
public sealed class AuthEmailOptions
{
    /// <summary>Configuration section path.</summary>
    public const string SectionName = "Cohesio:Iam:Email";

    /// <summary>Gets or sets the base frontend URL used to build verification and password-reset links.</summary>
    public string FrontendBaseUrl { get; set; } = "http://localhost:5080";

    /// <summary>
    /// Gets or sets whether raw notification tokens are also emitted to structured logs in Development.
    /// Must remain <c>false</c> in Production.
    /// </summary>
    public bool LogTokensInDevelopment { get; set; }
}
