namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Categorizes outbound security notifications generated during authentication workflows.
/// </summary>
public enum AuthNotificationType
{
    /// <summary>Single-use password reset token delivery.</summary>
    PasswordReset = 1,

    /// <summary>Single-use email ownership verification token delivery.</summary>
    EmailVerification = 2,

    /// <summary>Security alert such as password change, MFA change, or refresh token replay detection.</summary>
    SecurityAlert = 3
}
