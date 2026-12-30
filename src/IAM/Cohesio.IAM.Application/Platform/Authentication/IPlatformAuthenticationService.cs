using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Infrastructure port responsible for Platform Operator credential verification, TOTP MFA,
/// JWT and rotatable refresh-token session issuance, password lifecycle, and session revocation
/// backed by the isolated Platform ASP.NET Core Identity store (<c>platform_iam</c>).
/// </summary>
public interface IPlatformAuthenticationService
{
    /// <summary>
    /// Verifies Platform Operator primary credentials against ASP.NET Core Identity and the
    /// <c>PlatformOperator</c> domain lifecycle status, returning either a token pair or an MFA challenge.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> SignInAsync(
        string email,
        string password,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Completes a pending Platform MFA challenge using either a TOTP code or a single-use recovery code.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> VerifyMfaAsync(
        string challengeId,
        string code,
        bool isRecoveryCode,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates a Platform refresh token, enforces replay detection across the token family,
    /// re-validates operator eligibility, and returns a fresh token pair.
    /// </summary>
    Task<Result<AuthTokenPairDto>> RefreshSessionAsync(
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes either a single Platform session or all active sessions belonging to the authenticated operator.
    /// </summary>
    Task<Result> SignOutAsync(
        Guid operatorId,
        Guid? sessionId,
        bool revokeAllSessions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves safe profile and informational permission metadata for the currently authenticated Platform Operator.
    /// </summary>
    Task<Result<PlatformCurrentOperatorDto>> GetCurrentOperatorAsync(
        Guid operatorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates password recovery by generating a single-use reset token and dispatching it out-of-band.
    /// Always returns success to avoid email enumeration.
    /// </summary>
    Task<Result> ForgotPasswordAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets a Platform Operator's password using a short-lived, single-use opaque reset token
    /// verified by SHA-256 hash, then rotates the security stamp and revokes all active sessions.
    /// </summary>
    Task<Result> ResetPasswordAsync(
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the authenticated Platform Operator's password after verifying the current password,
    /// rotating the security stamp and revoking existing sessions.
    /// </summary>
    Task<Result> ChangePasswordAsync(
        Guid operatorId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates or retrieves an authenticator shared key and <c>otpauth://</c> URI to enroll TOTP MFA.
    /// </summary>
    Task<Result<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(
        Guid operatorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms TOTP enrollment using a valid authenticator code and returns single-display recovery codes.
    /// </summary>
    Task<Result<MfaRecoveryCodesDto>> ConfirmMfaEnrollmentAsync(
        Guid operatorId,
        string verificationCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Disables TOTP MFA for a Platform Operator after verifying the current password and a valid TOTP or recovery code.
    /// </summary>
    Task<Result> DisableMfaAsync(
        Guid operatorId,
        string currentPassword,
        string verificationCode,
        bool isRecoveryCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists safe session metadata for the authenticated Platform Operator.
    /// </summary>
    Task<Result<IReadOnlyList<AuthSessionDto>>> ListSessionsAsync(
        Guid operatorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes a specific session belonging to the authenticated Platform Operator.
    /// </summary>
    Task<Result> RevokeSessionAsync(
        Guid operatorId,
        Guid sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies a Platform Operator's email address using a single-use Identity confirmation token
    /// and activates a pending operator when eligible.
    /// </summary>
    Task<Result> VerifyEmailAsync(
        string email,
        string token,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure(IamAuthErrors.EmailVerificationInvalid()));

    /// <summary>
    /// Re-issues a single-use email confirmation token for an unconfirmed Platform Operator with anti-enumeration semantics.
    /// </summary>
    Task<Result> ResendEmailVerificationAsync(
        string email,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success());

    /// <summary>
    /// Atomically provisions a new <c>PlatformIdentityUser</c> with hashed credentials and a linked
    /// <c>PlatformOperator</c> domain aggregate.
    /// </summary>
    Task<Result<Guid>> ProvisionOperatorAsync(
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference actor,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default);
}
