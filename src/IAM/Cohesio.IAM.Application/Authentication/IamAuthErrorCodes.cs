namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Stable, strongly typed machine-readable authentication error codes shared across Platform, Tenant, and Academy IAM.
/// </summary>
public static class IamAuthErrorCodes
{
    public static readonly IamAuthErrorCode InvalidCredentials = new("IamAuth.InvalidCredentials");
    public static readonly IamAuthErrorCode AccountLocked = new("IamAuth.AccountLocked");
    public static readonly IamAuthErrorCode MfaRequired = new("IamAuth.MfaRequired");
    public static readonly IamAuthErrorCode MfaInvalid = new("IamAuth.MfaInvalid");
    public static readonly IamAuthErrorCode ChallengeInvalidOrExpired = new("IamAuth.ChallengeExpired");
    public static readonly IamAuthErrorCode RefreshTokenInvalid = new("IamAuth.RefreshTokenInvalid");
    public static readonly IamAuthErrorCode RefreshTokenReplayDetected = new("IamAuth.RefreshTokenReplayDetected");
    public static readonly IamAuthErrorCode SessionNotFound = new("IamAuth.SessionNotFound");
    public static readonly IamAuthErrorCode PasswordPolicyFailed = new("IamAuth.PasswordPolicyFailed");
    public static readonly IamAuthErrorCode ResetTokenInvalid = new("IamAuth.ResetTokenInvalid");
    public static readonly IamAuthErrorCode EmailVerificationInvalid = new("IamAuth.EmailVerificationInvalid");
    public static readonly IamAuthErrorCode EmailNotVerified = new("IamAuth.EmailNotVerified");
    public static readonly IamAuthErrorCode PlanLimitExceeded = new("IamAuth.PlanLimitExceeded");
    public static readonly IamAuthErrorCode ExternalEmailUnverified = new("IamAuth.ExternalEmailUnverified");
    public static readonly IamAuthErrorCode ExternalLoginNotLinked = new("IamAuth.ExternalLoginNotLinked");
    public static readonly IamAuthErrorCode ExternalLoginAlreadyLinked = new("IamAuth.ExternalLoginConflict");
    public static readonly IamAuthErrorCode ExternalProviderDisabled = new("IamAuth.ExternalProviderDisabled");
    public static readonly IamAuthErrorCode ExternalTokenInvalid = new("IamAuth.ExternalTokenInvalid");
    public static readonly IamAuthErrorCode ExternalStateInvalid = new("IamAuth.ExternalStateInvalid");
    public static readonly IamAuthErrorCode MembershipRequired = new("IamAuth.MembershipRequired");
    public static readonly IamAuthErrorCode MfaEnrollmentInvalid = new("IamAuth.MfaEnrollmentInvalid");
}
