using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Infrastructure port responsible for Academy-local authentication, public student self-registration,
/// email verification, external provider sign-in/linking (Google/GitHub), TOTP MFA, Academy-bound JWT
/// and rotatable refresh-token session management, password lifecycle, and session revocation
/// backed exclusively by the current Academy's isolated ASP.NET Core Identity store (<c>academy_iam</c>).
/// </summary>
public interface IAcademyAuthenticationService
{
    /// <summary>
    /// Authenticates an Academy-local account by email/username and password, validating lockout,
    /// <c>AcademyAccount.Status == Active</c>, and an eligible <c>AcademyMembership</c>.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> LoginAsync(
        Guid academyId,
        string identifier,
        string password,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Authenticates an existing Academy account using verified external provider claims (Google/GitHub)
    /// matched strictly by immutable provider subject identifier within the current Academy database.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> LoginWithExternalProviderAsync(
        Guid academyId,
        ExternalIdentityClaimsDto claims,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Links a verified external provider identity (Google/GitHub) to the authenticated Academy account.
    /// </summary>
    Task<Result> LinkExternalLoginAsync(
        Guid academyId,
        Guid accountId,
        ExternalIdentityClaimsDto claims,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new student account inside the current Academy using server-side registration rules
    /// without revealing whether the email address is already registered.
    /// </summary>
    Task<Result<AcademyStudentRegistrationResultDto>> RegisterStudentAsync(
        Guid academyId,
        string email,
        string password,
        string displayName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies an Academy account's email address using a single-use Identity confirmation token
    /// and activates a pending account when eligible.
    /// </summary>
    Task<Result> VerifyEmailAsync(
        Guid academyId,
        string email,
        string token,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Completes a pending Academy MFA challenge using a TOTP code or single-use recovery code.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> VerifyMfaAsync(
        Guid academyId,
        string challengeId,
        string code,
        bool isRecoveryCode,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates an Academy refresh token, detects replay across the token family, re-validates account
    /// and membership status, and issues a fresh Academy-scoped token pair.
    /// </summary>
    Task<Result<AuthTokenPairDto>> RefreshSessionAsync(
        Guid academyId,
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes one or all active sessions for the authenticated Academy account.
    /// </summary>
    Task<Result> LogoutAsync(
        Guid academyId,
        Guid accountId,
        Guid? sessionId,
        bool revokeAllSessions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves safe profile and membership summary metadata for the currently authenticated Academy account.
    /// </summary>
    Task<Result<AcademyCurrentAccountDto>> GetCurrentAccountAsync(
        Guid academyId,
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates Academy password recovery with anti-enumeration semantics.
    /// </summary>
    Task<Result> ForgotPasswordAsync(
        Guid academyId,
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets an Academy account's password using a short-lived, single-use opaque reset token
    /// verified by SHA-256 hash, then rotates the security stamp and revokes active sessions.
    /// </summary>
    Task<Result> ResetPasswordAsync(
        Guid academyId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the authenticated Academy account's password after verifying the current password.
    /// </summary>
    Task<Result> ChangePasswordAsync(
        Guid academyId,
        Guid accountId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins TOTP MFA enrollment for the authenticated Academy account.
    /// </summary>
    Task<Result<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(
        Guid academyId,
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms TOTP MFA enrollment and returns single-display recovery codes.
    /// </summary>
    Task<Result<MfaRecoveryCodesDto>> ConfirmMfaEnrollmentAsync(
        Guid academyId,
        Guid accountId,
        string verificationCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Disables TOTP MFA for the authenticated Academy account after password and MFA verification.
    /// </summary>
    Task<Result> DisableMfaAsync(
        Guid academyId,
        Guid accountId,
        string currentPassword,
        string verificationCode,
        bool isRecoveryCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists safe authentication session metadata for the authenticated Academy account.
    /// </summary>
    Task<Result<IReadOnlyList<AuthSessionDto>>> ListSessionsAsync(
        Guid academyId,
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes a specific session belonging to the authenticated Academy account.
    /// </summary>
    Task<Result> RevokeSessionAsync(
        Guid academyId,
        Guid accountId,
        Guid sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Re-issues a single-use email confirmation token for an unconfirmed Academy Account with anti-enumeration semantics.
    /// </summary>
    Task<Result> ResendEmailVerificationAsync(
        Guid academyId,
        string email,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success());

    /// <summary>
    /// Atomically provisions a new <c>AcademyIdentityUser</c>, <c>AcademyAccount</c>, and <c>AcademyMembership</c>.
    /// </summary>
    Task<Result<Guid>> ProvisionAccountAsync(
        Guid academyId,
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference actor,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ensures the Academy's permission catalog and protected <c>academy_admin</c> role exist,
    /// provisions an Academy administrator account with membership, assigns <c>academy_admin</c>
    /// scoped to the Academy, and optionally dispatches an email verification notification.
    /// </summary>
    Task<Result<Guid>> BootstrapAdministratorAsync(
        Guid academyId,
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference initiator,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure<Guid>(IamAuthErrors.InvalidCredentials()));

    /// <summary>
    /// Lists active administrators holding the protected <c>academy_admin</c> role in <paramref name="academyId"/>.
    /// </summary>
    Task<Result<IReadOnlyList<AcademyAdministratorDto>>> ListAdministratorsAsync(
        Guid academyId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success<IReadOnlyList<AcademyAdministratorDto>>(Array.Empty<AcademyAdministratorDto>()));
}
