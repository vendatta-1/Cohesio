namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// JWT signing, validation, lifetime, and MFA enforcement settings for a single isolated IAM identity context.
/// </summary>
public sealed class IamContextJwtOptions
{
    /// <summary>JWT <c>iss</c> claim identifying this specific Cohesio identity context.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>JWT <c>aud</c> claim restricting token acceptance strictly to this context's API audience.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Symmetric signing key (minimum 32 UTF-8 bytes) used exclusively for this identity context.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Short-lived access token lifetime in minutes (defaults to 15 minutes per security standard).</summary>
    public int AccessTokenLifetimeMinutes { get; set; } = 15;

    /// <summary>Rotatable refresh token session lifetime in days (defaults to 7 days).</summary>
    public int RefreshTokenLifetimeDays { get; set; } = 7;

    /// <summary>Pending MFA challenge expiration window in minutes (defaults to 5 minutes).</summary>
    public int MfaChallengeLifetimeMinutes { get; set; } = 5;

    /// <summary>Short-lived single-use password reset token lifetime in minutes (defaults to 15 minutes).</summary>
    public int PasswordResetTokenLifetimeMinutes { get; set; } = 15;

    /// <summary>Maximum number of concurrent active sessions allowed per account before oldest sessions are evicted (defaults to 5).</summary>
    public int MaxConcurrentSessions { get; set; } = 5;

    /// <summary>Display issuer name embedded in <c>otpauth://totp</c> authenticator enrollment URIs.</summary>
    public string TotpIssuer { get; set; } = "Cohesio";
}
