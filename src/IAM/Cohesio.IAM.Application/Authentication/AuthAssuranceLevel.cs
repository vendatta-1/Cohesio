namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Represents the NIST-aligned authentication assurance level achieved by an authenticated IAM session.
/// </summary>
public enum AuthAssuranceLevel
{
    /// <summary>
    /// Single-factor authentication (for example, primary password or verified external identity provider login).
    /// </summary>
    Aal1 = 1,

    /// <summary>
    /// Multi-factor authentication completed using a second factor such as TOTP or a single-use recovery code.
    /// </summary>
    Aal2 = 2
}
