namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Defines ASP.NET Core rate-limiting policy names applied to public IAM authentication
/// and recovery endpoints to mitigate credential stuffing, brute-force, and email-flooding attacks.
/// </summary>
public static class IamRateLimitPolicies
{
    /// <summary>
    /// Rate-limiting policy applied to public primary authentication endpoints
    /// (sign-in, external login, MFA verification, and session refresh).
    /// </summary>
    public const string PublicAuth = "Cohesio.IAM.PublicAuth";

    /// <summary>
    /// Stricter rate-limiting policy applied to high-sensitivity recovery and registration endpoints
    /// (forgot-password, password reset, student self-registration, and email verification).
    /// </summary>
    public const string PasswordRecovery = "Cohesio.IAM.PasswordRecovery";
}
