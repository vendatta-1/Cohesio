using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Infrastructure port responsible for Tenant Administration IAM authentication, external login verification
/// (Google/GitHub), TOTP MFA, JWT and rotatable refresh-token session management, Tenant context binding,
/// password recovery/change, and session revocation backed by the isolated Tenant Identity store (<c>tenant_iam</c>).
/// </summary>
public interface ITenantAuthenticationService
{
    /// <summary>
    /// Verifies Tenant Account credentials against ASP.NET Core Identity and domain status,
    /// optionally binding an initial <paramref name="requestedTenantId"/> when the account holds an active membership.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> SignInAsync(
        string email,
        string password,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Authenticates an existing Tenant Account using verified external provider claims (Google OIDC or GitHub OAuth)
    /// matched strictly by immutable provider subject identifier.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> SignInWithExternalProviderAsync(
        ExternalIdentityClaimsDto claims,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Links an external authentication provider identity (Google/GitHub) to the authenticated Tenant Account.
    /// </summary>
    Task<Result> LinkExternalLoginAsync(
        Guid accountId,
        ExternalIdentityClaimsDto claims,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Completes a pending Tenant MFA challenge using a TOTP code or single-use recovery code.
    /// </summary>
    Task<Result<AuthSignInOutcomeDto>> VerifyMfaAsync(
        string challengeId,
        string code,
        bool isRecoveryCode,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates a Tenant refresh token, enforces replay detection across the token family,
    /// and optionally switches the active <paramref name="requestedTenantId"/> if an active membership exists.
    /// </summary>
    Task<Result<AuthTokenPairDto>> RefreshSessionAsync(
        string refreshToken,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes one or all active sessions belonging to the authenticated Tenant Account.
    /// </summary>
    Task<Result> SignOutAsync(
        Guid accountId,
        Guid? sessionId,
        bool revokeAllSessions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves safe profile and membership summary metadata for the currently authenticated Tenant Account.
    /// </summary>
    Task<Result<TenantCurrentAccountDto>> GetCurrentAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates password recovery with anti-enumeration semantics, dispatching a single-use reset token out-of-band.
    /// </summary>
    Task<Result> ForgotPasswordAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets a Tenant Account's password using a short-lived, single-use opaque reset token
    /// verified by SHA-256 hash, then rotates the security stamp and invalidates active sessions.
    /// </summary>
    Task<Result> ResetPasswordAsync(
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the authenticated Tenant Account's password after proving current password knowledge.
    /// </summary>
    Task<Result> ChangePasswordAsync(
        Guid accountId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins TOTP MFA enrollment for the authenticated Tenant Account.
    /// </summary>
    Task<Result<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms TOTP MFA enrollment and returns single-display recovery codes.
    /// </summary>
    Task<Result<MfaRecoveryCodesDto>> ConfirmMfaEnrollmentAsync(
        Guid accountId,
        string verificationCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Disables TOTP MFA for the authenticated Tenant Account after verifying password and second-factor proof.
    /// </summary>
    Task<Result> DisableMfaAsync(
        Guid accountId,
        string currentPassword,
        string verificationCode,
        bool isRecoveryCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists safe session metadata for the authenticated Tenant Account.
    /// </summary>
    Task<Result<IReadOnlyList<AuthSessionDto>>> ListSessionsAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes a specific session belonging to the authenticated Tenant Account.
    /// </summary>
    Task<Result> RevokeSessionAsync(
        Guid accountId,
        Guid sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies a Tenant Account's email address using a single-use Identity confirmation token
    /// and activates pending account and memberships when eligible.
    /// </summary>
    Task<Result> VerifyEmailAsync(
        string email,
        string token,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure(IamAuthErrors.EmailVerificationInvalid()));

    /// <summary>
    /// Re-issues a single-use email confirmation token for an unconfirmed Tenant Account with anti-enumeration semantics.
    /// </summary>
    Task<Result> ResendEmailVerificationAsync(
        string email,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success());

    /// <summary>
    /// Atomically provisions a new <c>TenantIdentityUser</c>, <c>TenantAccount</c>, and optional initial <c>TenantMembership</c>.
    /// </summary>
    Task<Result<Guid>> ProvisionAccountAsync(
        string email,
        string displayName,
        string initialPassword,
        Guid? initialTenantId,
        bool activateImmediately,
        ActorReference actor,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ensures the Tenant IAM permission catalog and system-defined <c>tenant_admin</c> role exist,
    /// provisions a Tenant administrator account with membership in <paramref name="tenantId"/>,
    /// assigns <c>tenant_admin</c> scoped to that Tenant, and optionally dispatches a verification email.
    /// </summary>
    Task<Result<Guid>> BootstrapAdministratorAsync(
        Guid tenantId,
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference initiator,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure<Guid>(IamAuthErrors.InvalidCredentials()));

    /// <summary>
    /// Lists active administrators holding the system-defined <c>tenant_admin</c> role in <paramref name="tenantId"/>.
    /// </summary>
    Task<Result<IReadOnlyList<TenantAdministratorDto>>> ListAdministratorsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success<IReadOnlyList<TenantAdministratorDto>>(Array.Empty<TenantAdministratorDto>()));
}
