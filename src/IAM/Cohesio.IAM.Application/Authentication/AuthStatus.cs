namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Describes the outcome of a primary sign-in attempt across Platform, Tenant, or Academy IAM.
/// </summary>
public enum AuthStatus
{
    /// <summary>
    /// Authentication completed and a valid session and token pair were issued.
    /// </summary>
    Authenticated = 1,

    /// <summary>
    /// Primary credentials succeeded, and the caller must complete a multi-factor verification challenge.
    /// </summary>
    MfaRequired = 2,

    /// <summary>
    /// Primary credentials succeeded, but the security policy requires the actor to enroll MFA before full access.
    /// </summary>
    MfaEnrollmentRequired = 3
}
