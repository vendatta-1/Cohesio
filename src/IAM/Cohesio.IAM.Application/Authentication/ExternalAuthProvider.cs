namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Identifies the supported external authentication providers governed by the Cohesio External Authentication Provider Standard.
/// </summary>
public enum ExternalAuthProvider
{
    /// <summary>
    /// Google OpenID Connect external authentication provider (matched using the immutable <c>sub</c> identifier).
    /// </summary>
    Google = 1,

    /// <summary>
    /// GitHub OAuth external authentication provider (matched using the immutable numeric GitHub user identifier).
    /// </summary>
    GitHub = 2
}
