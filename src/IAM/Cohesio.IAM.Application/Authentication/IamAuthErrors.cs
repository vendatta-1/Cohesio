using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Standardized authentication <see cref="Error"/> factories designed to prevent account enumeration
/// and avoid leaking credential, token, or internal security state details.
/// </summary>
public static class IamAuthErrors
{
    /// <summary>Returns a generic 401 failure used for unknown accounts, bad passwords, or inactive accounts during public sign-in.</summary>
    public static Error InvalidCredentials() =>
        Error.Unauthorized(IamAuthErrorCodes.InvalidCredentials, "Authentication failed. Check your credentials and try again.");

    /// <summary>Returns a 401 failure when an account has reached its lockout threshold.</summary>
    public static Error AccountLocked() =>
        Error.Unauthorized(IamAuthErrorCodes.AccountLocked, "Authentication is temporarily unavailable due to security lockout.");

    /// <summary>Returns a 401 failure when an MFA code or recovery code is invalid.</summary>
    public static Error MfaInvalid() =>
        Error.Unauthorized(IamAuthErrorCodes.MfaInvalid, "The supplied multi-factor verification code is invalid.");

    /// <summary>Returns a 401 failure when an MFA challenge does not exist, has expired, or has already been consumed.</summary>
    public static Error ChallengeInvalidOrExpired() =>
        Error.Unauthorized(IamAuthErrorCodes.ChallengeInvalidOrExpired, "The authentication challenge is invalid or has expired.");

    /// <summary>Returns a 401 failure when a refresh token is invalid, expired, or revoked.</summary>
    public static Error RefreshTokenInvalid() =>
        Error.Unauthorized(IamAuthErrorCodes.RefreshTokenInvalid, "The session refresh token is invalid or has expired.");

    /// <summary>Returns a 401 failure when a previously rotated refresh token is replayed, revoking the token family.</summary>
    public static Error RefreshTokenReplayDetected() =>
        Error.Unauthorized(IamAuthErrorCodes.RefreshTokenReplayDetected, "Session security violation detected. Please sign in again.");

    /// <summary>Returns a 404 failure when a requested session does not belong to the caller or does not exist.</summary>
    public static Error SessionNotFound() =>
        Error.NotFound(IamAuthErrorCodes.SessionNotFound, "The specified authentication session was not found.");

    /// <summary>Returns a 400 validation failure when ASP.NET Core Identity password complexity rules fail.</summary>
    public static Error PasswordPolicyFailed(string detail) =>
        Error.Validation(IamAuthErrorCodes.PasswordPolicyFailed, detail);

    /// <summary>Returns a 400 validation failure when a password reset token is invalid or expired.</summary>
    public static Error ResetTokenInvalid() =>
        Error.Validation(IamAuthErrorCodes.ResetTokenInvalid, "The password reset request is invalid or has expired.");

    /// <summary>Returns a 400 validation failure when an email verification token is invalid or expired.</summary>
    public static Error EmailVerificationInvalid() =>
        Error.Validation(IamAuthErrorCodes.EmailVerificationInvalid, "The email verification token is invalid or has expired.");

    /// <summary>Returns a 403 failure when an external identity provider did not verify the supplied email address.</summary>
    public static Error ExternalEmailUnverified() =>
        Error.Forbidden(IamAuthErrorCodes.ExternalEmailUnverified, "The external authentication provider did not supply a verified email address.");

    /// <summary>Returns a 401 failure when an external login is not linked to an eligible account.</summary>
    public static Error ExternalLoginNotLinked() =>
        Error.Unauthorized(IamAuthErrorCodes.ExternalLoginNotLinked, "No eligible account is linked to this external identity.");

    /// <summary>Returns a 409 conflict when an external provider subject is already linked to another account.</summary>
    public static Error ExternalLoginAlreadyLinked() =>
        Error.Conflict(IamAuthErrorCodes.ExternalLoginAlreadyLinked, "This external identity is already linked to an account.");

    /// <summary>Returns a 400 validation failure when an external identity provider is disabled or not configured.</summary>
    public static Error ExternalProviderDisabled(ExternalAuthProvider provider) =>
        Error.Validation(IamAuthErrorCodes.ExternalProviderDisabled, $"External authentication provider '{provider}' is not enabled.");

    /// <summary>Returns a 401 failure when an external ID token or OAuth authorization code cannot be cryptographically verified.</summary>
    public static Error ExternalTokenInvalid() =>
        Error.Unauthorized(IamAuthErrorCodes.ExternalTokenInvalid, "The external identity assertion or authorization code is invalid or expired.");

    /// <summary>Returns a 400 validation failure when an OAuth CSRF state nonce is missing, expired, or mismatched.</summary>
    public static Error ExternalStateInvalid() =>
        Error.Validation(IamAuthErrorCodes.ExternalStateInvalid, "The OAuth state parameter is invalid or has expired.");

    /// <summary>Returns a 403 failure when the authenticated user has no active membership in the requested Tenant or Academy context.</summary>
    public static Error MembershipRequired() =>
        Error.Forbidden(IamAuthErrorCodes.MembershipRequired, "An active membership is required for the requested context.");

    /// <summary>Returns a 400 validation failure when an MFA enrollment confirmation code does not match the pending authenticator key.</summary>
    public static Error MfaEnrollmentInvalid() =>
        Error.Validation(IamAuthErrorCodes.MfaEnrollmentInvalid, "The authenticator verification code is invalid.");

    /// <summary>Returns a 403 failure when an account has not confirmed its email address yet.</summary>
    public static Error EmailNotVerified() =>
        Error.Forbidden(IamAuthErrorCodes.EmailNotVerified, "Please confirm your email address before signing in. Check your inbox or request a new verification email.");

    /// <summary>Returns a 403 failure when provisioning another account would exceed the Tenant's active Billing plan user limit.</summary>
    public static Error PlanLimitExceeded(string detail) =>
        Error.Forbidden(IamAuthErrorCodes.PlanLimitExceeded, detail);
}
