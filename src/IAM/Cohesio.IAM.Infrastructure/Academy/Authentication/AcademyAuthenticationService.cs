using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Authentication;

/// <summary>
/// Implements <see cref="IAcademyAuthenticationService"/> against one Academy's isolated ASP.NET Core Identity store
/// and <see cref="AcademyIamDbContext"/>, enforcing lockout, domain account &amp; membership eligibility,
/// anti-enumeration student registration, email verification, external login subject matching,
/// TOTP MFA, and rotatable refresh tokens with token-family replay detection.
/// </summary>
public sealed class AcademyAuthenticationService(
    UserManager<AcademyIdentityUser> userManager,
    AcademyIamDbContext dbContext,
    IAcademyAccountRepository accountRepository,
    IAcademyMembershipRepository membershipRepository,
    IAcademyIamUnitOfWork unitOfWork,
    IJwtTokenService jwtTokenService,
    ITokenRevocationStore tokenRevocationStore,
    IAuthNotificationDispatcher notificationDispatcher,
    IClock clock,
    ITenantEntitlementChecker? entitlementChecker = null,
    IAcademyTenantLookup? academyTenantLookup = null,
    IAcademyPermissionCatalogProvider? permissionCatalogProvider = null) : IAcademyAuthenticationService
{
    private static readonly string[] TotpAndRecoveryMethods = ["totp", "recovery_code"];

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> LoginAsync(
        Guid academyId,
        string identifier,
        string password,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var trimmed = identifier.Trim();
        var user = await userManager.FindByEmailAsync(trimmed)
            ?? await userManager.FindByNameAsync(trimmed);

        if (user is null)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        if (await userManager.IsLockedOutAsync(user))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.AccountLocked());

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            if (await userManager.IsLockedOutAsync(user))
                return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.AccountLocked());

            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());
        }

        if (!user.EmailConfirmed)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.EmailNotVerified());

        var eligibilityResult = await ValidateAcademyEligibilityAsync(academyId, user.Id, cancellationToken);
        if (eligibilityResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(eligibilityResult.Error);

        var account = eligibilityResult.Value;
        await userManager.ResetAccessFailedCountAsync(user);

        if (await userManager.GetTwoFactorEnabledAsync(user))
            return await CreateMfaChallengeOutcomeAsync(academyId, account.Id.Value, user.Id, cancellationToken);

        var tokens = await CreateSessionAndTokensAsync(
            academyId,
            account.Id.Value,
            user.Id,
            AuthAssuranceLevel.Aal1,
            Guid.NewGuid(),
            userAgent,
            ipAddress,
            cancellationToken);

        return Result.Success(new AuthSignInOutcomeDto(
            AuthStatus.Authenticated,
            AuthAssuranceLevel.Aal1,
            clock.UtcNow,
            tokens,
            MfaChallengeId: null,
            AvailableMfaMethods: Array.Empty<string>(),
            ActorId: account.Id.Value,
            ContextId: academyId));
    }

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> LoginWithExternalProviderAsync(
        Guid academyId,
        ExternalIdentityClaimsDto claims,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(claims.ProviderSubjectId))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ExternalLoginNotLinked());

        if (!claims.EmailVerified)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ExternalEmailUnverified());

        var providerName = claims.Provider.ToString();
        var user = await userManager.FindByLoginAsync(providerName, claims.ProviderSubjectId.Trim());
        if (user is null)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ExternalLoginNotLinked());

        if (await userManager.IsLockedOutAsync(user))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.AccountLocked());

        if (!user.EmailConfirmed)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.EmailNotVerified());

        var eligibilityResult = await ValidateAcademyEligibilityAsync(academyId, user.Id, cancellationToken);
        if (eligibilityResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(eligibilityResult.Error);

        var account = eligibilityResult.Value;

        if (await userManager.GetTwoFactorEnabledAsync(user))
            return await CreateMfaChallengeOutcomeAsync(academyId, account.Id.Value, user.Id, cancellationToken);

        var tokens = await CreateSessionAndTokensAsync(
            academyId,
            account.Id.Value,
            user.Id,
            AuthAssuranceLevel.Aal1,
            Guid.NewGuid(),
            userAgent,
            ipAddress,
            cancellationToken);

        return Result.Success(new AuthSignInOutcomeDto(
            AuthStatus.Authenticated,
            AuthAssuranceLevel.Aal1,
            clock.UtcNow,
            tokens,
            MfaChallengeId: null,
            AvailableMfaMethods: Array.Empty<string>(),
            ActorId: account.Id.Value,
            ContextId: academyId));
    }

    /// <inheritdoc />
    public async Task<Result> LinkExternalLoginAsync(
        Guid academyId,
        Guid accountId,
        ExternalIdentityClaimsDto claims,
        CancellationToken cancellationToken = default)
    {
        if (!claims.EmailVerified)
            return Result.Failure(IamAuthErrors.ExternalEmailUnverified());

        if (string.IsNullOrWhiteSpace(claims.ProviderSubjectId))
            return Result.Failure(IamAuthErrors.ExternalLoginNotLinked());

        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is null || account.AcademyId != academyId)
            return Result.Failure(AcademyIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(AcademyIamErrors.AccountNotFound(accountId));

        var providerName = claims.Provider.ToString();
        var subjectId = claims.ProviderSubjectId.Trim();
        var existingOwner = await userManager.FindByLoginAsync(providerName, subjectId);
        if (existingOwner is not null)
            return Result.Failure(IamAuthErrors.ExternalLoginAlreadyLinked());

        var addResult = await userManager.AddLoginAsync(
            user,
            new UserLoginInfo(providerName, subjectId, providerName));

        return addResult.Succeeded
            ? Result.Success()
            : Result.Failure(IamAuthErrors.ExternalLoginAlreadyLinked());
    }

    /// <inheritdoc />
    public async Task<Result<AcademyStudentRegistrationResultDto>> RegisterStudentAsync(
        Guid academyId,
        string email,
        string password,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var genericResponse = new AcademyStudentRegistrationResultDto(
            RequiresEmailVerification: true,
            Message: "If this email is eligible, a verification link has been sent to complete registration.");

        // Anti-enumeration: never reveal whether the email already exists in this Academy.
        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
            return Result.Success(genericResponse);

        var quotaResult = await CheckAcademyUserQuotaAsync(academyId, cancellationToken);
        if (quotaResult.IsFailure)
            return Result.Failure<AcademyStudentRegistrationResultDto>(quotaResult.Error);

        var identityUser = new AcademyIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            EmailConfirmed = false
        };

        var createResult = await userManager.CreateAsync(identityUser, password);
        if (!createResult.Succeeded)
        {
            var passwordError = MapIdentityPasswordError(createResult, null);
            if (passwordError is not null)
                return Result.Failure<AcademyStudentRegistrationResultDto>(passwordError);

            return Result.Success(genericResponse);
        }

        var nowUtc = clock.UtcNow;
        var accountId = AcademyAccountId.New();
        var systemActor = new ActorReference(accountId.Value, ActorType.System, IdentityContext.Academy, academyId);

        var account = AcademyAccount.Create(
            accountId,
            academyId,
            new AcademyIdentityUserId(identityUser.Id),
            normalizedEmail,
            normalizedEmail,
            nowUtc,
            systemActor);

        var membership = AcademyMembership.Create(
            AcademyMembershipId.New(),
            academyId,
            accountId,
            nowUtc,
            systemActor,
            activateImmediately: false);

        await accountRepository.AddAsync(account, cancellationToken);
        await membershipRepository.AddAsync(membership, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var verificationToken = await userManager.GenerateEmailConfirmationTokenAsync(identityUser);
        await notificationDispatcher.DispatchAsync(
            new AuthNotificationMessage(
                IdentityContext.Academy,
                AuthNotificationType.EmailVerification,
                normalizedEmail,
                verificationToken,
                nowUtc.AddHours(24),
                ContextId: academyId),
            cancellationToken);

        return Result.Success(genericResponse);
    }

    /// <inheritdoc />
    public async Task<Result> VerifyEmailAsync(
        Guid academyId,
        string email,
        string token,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var confirmResult = await userManager.ConfirmEmailAsync(user, token);
        if (!confirmResult.Succeeded)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var account = await accountRepository.GetByIdentityUserIdAsync(
            new AcademyIdentityUserId(user.Id),
            cancellationToken);

        if (account is null || account.AcademyId != academyId)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var nowUtc = clock.UtcNow;
        var systemActor = new ActorReference(account.Id.Value, ActorType.System, IdentityContext.Academy, academyId);

        if (!account.EmailConfirmed)
            account.ConfirmEmail(nowUtc, systemActor);

        if (account.Status == AcademyAccountStatus.PendingActivation)
            account.Activate(nowUtc, systemActor);

        var membership = await membershipRepository.GetByAccountIdAsync(account.Id, cancellationToken);
        if (membership is not null && membership.Status == AcademyMembershipStatus.Pending)
            membership.Activate(nowUtc, systemActor);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> VerifyMfaAsync(
        Guid academyId,
        string challengeId,
        string code,
        bool isRecoveryCode,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var challengeHash = jwtTokenService.HashToken(challengeId.Trim());

        var challenge = await dbContext.MfaChallenges
            .FirstOrDefaultAsync(x => x.ChallengeTokenHash == challengeHash && x.AcademyId == academyId, cancellationToken);

        if (challenge is null || challenge.ConsumedAtUtc is not null || challenge.ExpiresAtUtc <= nowUtc)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ChallengeInvalidOrExpired());

        var user = await userManager.FindByIdAsync(challenge.IdentityUserId.ToString("D"));
        if (user is null || await userManager.IsLockedOutAsync(user))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        if (!user.EmailConfirmed)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.EmailNotVerified());

        var eligibilityResult = await ValidateAcademyEligibilityAsync(academyId, user.Id, cancellationToken);
        if (eligibilityResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(eligibilityResult.Error);

        var verified = isRecoveryCode
            ? (await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code.Trim())).Succeeded
            : await userManager.VerifyTwoFactorTokenAsync(
                user,
                userManager.Options.Tokens.AuthenticatorTokenProvider,
                NormalizeCode(code));

        if (!verified)
        {
            await userManager.AccessFailedAsync(user);
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.MfaInvalid());
        }

        challenge.ConsumedAtUtc = nowUtc;
        await userManager.ResetAccessFailedCountAsync(user);

        var account = eligibilityResult.Value;
        var tokens = await CreateSessionAndTokensAsync(
            academyId,
            account.Id.Value,
            user.Id,
            AuthAssuranceLevel.Aal2,
            Guid.NewGuid(),
            userAgent,
            ipAddress,
            cancellationToken);

        return Result.Success(new AuthSignInOutcomeDto(
            AuthStatus.Authenticated,
            AuthAssuranceLevel.Aal2,
            nowUtc,
            tokens,
            MfaChallengeId: null,
            AvailableMfaMethods: Array.Empty<string>(),
            ActorId: account.Id.Value,
            ContextId: academyId));
    }

    /// <inheritdoc />
    public async Task<Result<AuthTokenPairDto>> RefreshSessionAsync(
        Guid academyId,
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var hash = jwtTokenService.HashToken(refreshToken.Trim());

        var existingSession = await dbContext.AuthSessions
            .FirstOrDefaultAsync(x => x.RefreshTokenHash == hash && x.AcademyId == academyId, cancellationToken);

        if (existingSession is null)
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());

        if (existingSession.RevokedAtUtc is not null)
        {
            if (existingSession.ReplacedBySessionId is not null)
            {
                await RevokeTokenFamilyAsync(existingSession.TokenFamilyId, academyId, existingSession.AcademyAccountId, nowUtc, cancellationToken);
                return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenReplayDetected());
            }

            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        if (existingSession.ExpiresAtUtc <= nowUtc)
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());

        var user = await userManager.FindByIdAsync(existingSession.IdentityUserId.ToString("D"));
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            existingSession.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        var eligibilityResult = await ValidateAcademyEligibilityAsync(academyId, user.Id, cancellationToken);
        if (eligibilityResult.IsFailure)
        {
            existingSession.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        var newTokens = await RotateSessionAndTokensAsync(
            existingSession,
            userAgent,
            ipAddress,
            nowUtc,
            cancellationToken);

        return Result.Success(newTokens);
    }

    /// <inheritdoc />
    public async Task<Result> LogoutAsync(
        Guid academyId,
        Guid accountId,
        Guid? sessionId,
        bool revokeAllSessions,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;

        if (revokeAllSessions || !sessionId.HasValue)
        {
            await RevokeAllAccountSessionsAsync(academyId, accountId, nowUtc, cancellationToken);
            return Result.Success();
        }

        var session = await dbContext.AuthSessions
            .FirstOrDefaultAsync(
                x => x.Id == sessionId.Value && x.AcademyId == academyId && x.AcademyAccountId == accountId,
                cancellationToken);

        if (session is null)
            return Result.Failure(IamAuthErrors.SessionNotFound());

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Academy, session.Id, AccessTokenTtl(), cancellationToken);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<AcademyCurrentAccountDto>> GetCurrentAccountAsync(
        Guid academyId,
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is null || account.AcademyId != academyId)
            return Result.Failure<AcademyCurrentAccountDto>(AcademyIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        var membership = await membershipRepository.GetByAccountIdAsync(account.Id, cancellationToken);

        IReadOnlyList<string> roleCodes = Array.Empty<string>();
        IReadOnlyList<string> permissionCodes = Array.Empty<string>();

        if (membership is not null && membership.IsEligibleForAuthorization)
        {
            var nowUtc = clock.UtcNow;
            var assignments = await dbContext.RoleAssignments
                .Where(a =>
                    a.AcademyId == academyId &&
                    a.MembershipId == membership.Id &&
                    a.Status == AcademyRoleAssignmentStatus.Active)
                .ToListAsync(cancellationToken);

            var activeRoleIds = assignments
                .Where(a =>
                    a.EffectiveFromUtc <= nowUtc &&
                    (!a.EffectiveUntilUtc.HasValue || a.EffectiveUntilUtc.Value > nowUtc))
                .Select(a => a.RoleId)
                .Distinct()
                .ToList();

            if (activeRoleIds.Count > 0)
            {
                var roles = await dbContext.Roles
                    .Include(r => r.Permissions)
                    .Where(r => r.AcademyId == academyId && activeRoleIds.Contains(r.Id))
                    .ToListAsync(cancellationToken);

                var activeRoles = roles.Where(r => r.IsActive).ToList();
                roleCodes = activeRoles
                    .Select(r => r.Code.Value)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                var permissionIds = activeRoles
                    .SelectMany(r => r.Permissions)
                    .Select(rp => rp.AcademyPermissionId)
                    .Distinct()
                    .ToList();

                if (permissionIds.Count > 0)
                {
                    var permissions = await dbContext.Permissions
                        .Where(p => permissionIds.Contains(p.Id))
                        .ToListAsync(cancellationToken);

                    permissionCodes = permissions
                        .Where(p => p.IsActive)
                        .Select(p => p.Code.Value)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                        .ToArray();
                }
            }
        }

        return Result.Success(new AcademyCurrentAccountDto(
            academyId,
            account.Id.Value,
            account.IdentityUserId.Value,
            user?.Email ?? account.Email ?? string.Empty,
            user?.DisplayName,
            account.Status,
            membership?.Id.Value,
            membership?.Status,
            user is not null && await userManager.GetTwoFactorEnabledAsync(user),
            roleCodes,
            permissionCodes));
    }

    /// <inheritdoc />
    public async Task<Result> ForgotPasswordAsync(
        Guid academyId,
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return Result.Success();

        var account = await accountRepository.GetByIdentityUserIdAsync(
            new AcademyIdentityUserId(user.Id),
            cancellationToken);

        if (account is null || account.AcademyId != academyId || account.Status == AcademyAccountStatus.Deactivated)
            return Result.Success();

        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Academy);

        var existingTokens = await dbContext.PasswordResetTokens
            .Where(x => x.AcademyId == academyId && x.AcademyAccountId == account.Id.Value && x.ConsumedAtUtc == null && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var prior in existingTokens)
            prior.RevokedAtUtc = nowUtc;

        var rawResetToken = jwtTokenService.GenerateOpaqueToken(48);
        var expiresAtUtc = nowUtc.AddMinutes(contextOptions.PasswordResetTokenLifetimeMinutes);

        dbContext.PasswordResetTokens.Add(new AcademyPasswordResetToken
        {
            Id = Guid.NewGuid(),
            AcademyId = academyId,
            TokenHash = jwtTokenService.HashToken(rawResetToken),
            AcademyAccountId = account.Id.Value,
            IdentityUserId = user.Id,
            IssuedAtUtc = nowUtc,
            ExpiresAtUtc = expiresAtUtc
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await notificationDispatcher.DispatchAsync(
            new AuthNotificationMessage(
                IdentityContext.Academy,
                AuthNotificationType.PasswordReset,
                user.Email ?? email.Trim(),
                rawResetToken,
                expiresAtUtc,
                ContextId: academyId),
            cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ResetPasswordAsync(
        Guid academyId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var tokenHash = jwtTokenService.HashToken(token.Trim());

        var record = await dbContext.PasswordResetTokens
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash && x.AcademyId == academyId, cancellationToken);

        if (record is null || record.ConsumedAtUtc is not null || record.RevokedAtUtc is not null || record.ExpiresAtUtc <= nowUtc)
            return Result.Failure(IamAuthErrors.ResetTokenInvalid());

        var account = await accountRepository.GetByIdAsync(
            new AcademyAccountId(record.AcademyAccountId),
            cancellationToken);

        if (account is null || account.AcademyId != academyId || account.Status == AcademyAccountStatus.Deactivated)
            return Result.Failure(IamAuthErrors.ResetTokenInvalid());

        var user = await userManager.FindByIdAsync(record.IdentityUserId.ToString("D"));
        if (user is null)
            return Result.Failure(IamAuthErrors.ResetTokenInvalid());

        var internalIdentityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, internalIdentityToken, newPassword);
        if (!result.Succeeded)
            return Result.Failure(MapIdentityPasswordError(result, IamAuthErrors.ResetTokenInvalid())!);

        record.ConsumedAtUtc = nowUtc;
        await dbContext.SaveChangesAsync(cancellationToken);

        await userManager.UpdateSecurityStampAsync(user);
        await RevokeAllAccountSessionsAsync(academyId, account.Id.Value, nowUtc, cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ChangePasswordAsync(
        Guid academyId,
        Guid accountId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is null || account.AcademyId != academyId)
            return Result.Failure(AcademyIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(AcademyIamErrors.AccountNotFound(accountId));

        var changeResult = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!changeResult.Succeeded)
            return Result.Failure(MapIdentityPasswordError(changeResult, IamAuthErrors.InvalidCredentials())!);

        await userManager.UpdateSecurityStampAsync(user);
        await RevokeAllAccountSessionsAsync(academyId, accountId, clock.UtcNow, cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(
        Guid academyId,
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is null || account.AcademyId != academyId)
            return Result.Failure<MfaEnrollmentDto>(AcademyIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure<MfaEnrollmentDto>(AcademyIamErrors.AccountNotFound(accountId));

        var key = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }

        return Result.Success(jwtTokenService.FormatTotpEnrollment(
            IdentityContext.Academy,
            user.Email ?? user.UserName ?? accountId.ToString("D"),
            key!));
    }

    /// <inheritdoc />
    public async Task<Result<MfaRecoveryCodesDto>> ConfirmMfaEnrollmentAsync(
        Guid academyId,
        Guid accountId,
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is null || account.AcademyId != academyId)
            return Result.Failure<MfaRecoveryCodesDto>(AcademyIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure<MfaRecoveryCodesDto>(AcademyIamErrors.AccountNotFound(accountId));

        var isValid = await userManager.VerifyTwoFactorTokenAsync(
            user,
            userManager.Options.Tokens.AuthenticatorTokenProvider,
            NormalizeCode(verificationCode));

        if (!isValid)
            return Result.Failure<MfaRecoveryCodesDto>(IamAuthErrors.MfaEnrollmentInvalid());

        await userManager.SetTwoFactorEnabledAsync(user, true);
        var recoveryCodes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);

        return Result.Success(new MfaRecoveryCodesDto((recoveryCodes ?? Array.Empty<string>()).ToArray()));
    }

    /// <inheritdoc />
    public async Task<Result> DisableMfaAsync(
        Guid academyId,
        Guid accountId,
        string currentPassword,
        string verificationCode,
        bool isRecoveryCode,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is null || account.AcademyId != academyId)
            return Result.Failure(AcademyIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(AcademyIamErrors.AccountNotFound(accountId));

        if (!await userManager.CheckPasswordAsync(user, currentPassword))
            return Result.Failure(IamAuthErrors.InvalidCredentials());

        var verified = isRecoveryCode
            ? (await userManager.RedeemTwoFactorRecoveryCodeAsync(user, verificationCode.Trim())).Succeeded
            : await userManager.VerifyTwoFactorTokenAsync(
                user,
                userManager.Options.Tokens.AuthenticatorTokenProvider,
                NormalizeCode(verificationCode));

        if (!verified)
            return Result.Failure(IamAuthErrors.MfaInvalid());

        await userManager.SetTwoFactorEnabledAsync(user, false);
        await userManager.ResetAuthenticatorKeyAsync(user);
        await userManager.UpdateSecurityStampAsync(user);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuthSessionDto>>> ListSessionsAsync(
        Guid academyId,
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var sessions = await dbContext.AuthSessions
            .AsNoTracking()
            .Where(x => x.AcademyId == academyId && x.AcademyAccountId == accountId)
            .OrderByDescending(x => x.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        IReadOnlyList<AuthSessionDto> dtos = sessions
            .Select(s => new AuthSessionDto(
                s.Id,
                s.IssuedAtUtc,
                s.ExpiresAtUtc,
                s.RevokedAtUtc,
                s.IsActiveAt(nowUtc),
                s.UserAgent,
                s.IpAddress,
                s.Assurance))
            .ToList();

        return Result.Success(dtos);
    }

    /// <inheritdoc />
    public async Task<Result> RevokeSessionAsync(
        Guid academyId,
        Guid accountId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await dbContext.AuthSessions
            .FirstOrDefaultAsync(
                x => x.Id == sessionId && x.AcademyId == academyId && x.AcademyAccountId == accountId,
                cancellationToken);

        if (session is null)
            return Result.Failure(IamAuthErrors.SessionNotFound());

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = clock.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Academy, session.Id, AccessTokenTtl(), cancellationToken);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ResendEmailVerificationAsync(
        Guid academyId,
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result.Success();

        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email))
            return Result.Success();

        var verificationToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await notificationDispatcher.DispatchAsync(
            new AuthNotificationMessage(
                IdentityContext.Academy,
                AuthNotificationType.EmailVerification,
                user.Email,
                verificationToken,
                clock.UtcNow.AddHours(24),
                ContextId: academyId),
            cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> ProvisionAccountAsync(
        Guid academyId,
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference actor,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(normalizedEmail) is not null)
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation($"An Academy account with email '{normalizedEmail}' already exists."));

        var quotaResult = await CheckAcademyUserQuotaAsync(academyId, cancellationToken);
        if (quotaResult.IsFailure)
            return Result.Failure<Guid>(quotaResult.Error);

        var autoActivate = activateImmediately && !requireEmailConfirmation;

        var identityUser = new AcademyIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            EmailConfirmed = !requireEmailConfirmation
        };

        var createResult = await userManager.CreateAsync(identityUser, initialPassword);
        if (!createResult.Succeeded)
            return Result.Failure<Guid>(MapIdentityPasswordError(createResult, AcademyIamErrors.DomainRuleViolation("Failed to provision Academy identity user."))!);

        var nowUtc = clock.UtcNow;
        var accountId = AcademyAccountId.New();
        var account = AcademyAccount.Create(
            accountId,
            academyId,
            new AcademyIdentityUserId(identityUser.Id),
            normalizedEmail,
            normalizedEmail,
            nowUtc,
            actor);

        if (autoActivate)
        {
            account.ConfirmEmail(nowUtc, actor);
            account.Activate(nowUtc, actor);
        }

        var membership = AcademyMembership.Create(
            AcademyMembershipId.New(),
            academyId,
            accountId,
            nowUtc,
            actor,
            activateImmediately: autoActivate);

        await accountRepository.AddAsync(account, cancellationToken);
        await membershipRepository.AddAsync(membership, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (requireEmailConfirmation)
        {
            var verificationToken = await userManager.GenerateEmailConfirmationTokenAsync(identityUser);
            await notificationDispatcher.DispatchAsync(
                new AuthNotificationMessage(
                    IdentityContext.Academy,
                    AuthNotificationType.EmailVerification,
                    normalizedEmail,
                    verificationToken,
                    nowUtc.AddHours(24),
                    ContextId: academyId),
                cancellationToken);
        }

        return Result.Success(account.Id.Value);
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> BootstrapAdministratorAsync(
        Guid academyId,
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference initiator,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var academySystemActor = new ActorReference(
            initiator.ActorId,
            ActorType.System,
            IdentityContext.Academy,
            academyId);

        var descriptors = permissionCatalogProvider?.GetAll() ?? BuildFallbackAcademyPermissions();
        var existingPermissions = await dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionByCode = existingPermissions.ToDictionary(p => p.Code.Value, StringComparer.OrdinalIgnoreCase);

        var permissionsAdded = false;
        foreach (var descriptor in descriptors)
        {
            if (permissionByCode.ContainsKey(descriptor.Code))
                continue;

            var permission = AcademyPermission.Create(
                AcademyPermissionId.New(),
                new AcademyPermissionCode(descriptor.Code),
                descriptor.Name,
                $"Academy capability '{descriptor.Code}'.",
                module: descriptor.Module,
                nowUtc,
                academySystemActor);

            dbContext.Permissions.Add(permission);
            permissionByCode[descriptor.Code] = permission;
            permissionsAdded = true;
        }

        if (permissionsAdded)
            await dbContext.SaveChangesAsync(cancellationToken);

        var roles = await dbContext.Roles
            .Include(r => r.Permissions)
            .Where(r => r.AcademyId == academyId)
            .ToListAsync(cancellationToken);

        var academyAdminRole = roles.FirstOrDefault(r => string.Equals(r.Code.Value, "academy_admin", StringComparison.OrdinalIgnoreCase));
        if (academyAdminRole is null)
        {
            academyAdminRole = AcademyRole.Create(
                AcademyRoleId.New(),
                academyId,
                new AcademyRoleCode("academy_admin"),
                "Academy Administrator",
                "Protected system-defined Academy Administrator role with full Academy IAM and LMS capabilities.",
                isSystemRole: true,
                isProtected: true,
                nowUtc,
                academySystemActor);

            dbContext.Roles.Add(academyAdminRole);
        }

        foreach (var permission in permissionByCode.Values.Where(p => p.IsActive))
        {
            if (!academyAdminRole.HasPermission(permission.Id))
                academyAdminRole.AddPermission(permission, nowUtc, academySystemActor);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var provisionResult = await ProvisionAccountAsync(
            academyId,
            email,
            displayName,
            initialPassword,
            activateImmediately,
            academySystemActor,
            requireEmailConfirmation,
            cancellationToken);

        if (provisionResult.IsFailure)
            return Result.Failure<Guid>(provisionResult.Error);

        var accountId = provisionResult.Value;
        var membership = await membershipRepository.GetByAccountIdAsync(
            new AcademyAccountId(accountId),
            cancellationToken);

        if (membership is null)
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation("Membership could not be resolved for the newly provisioned Academy administrator."));

        var assignment = AcademyRoleAssignment.Create(
            AcademyRoleAssignmentId.New(),
            academyId,
            membership.Id,
            academyAdminRole.Id,
            AcademyScope.ForAcademy(academyId),
            nowUtc,
            nowUtc,
            effectiveUntilUtc: null,
            academySystemActor,
            activateImmediately: true);

        dbContext.RoleAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(accountId);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AcademyAdministratorDto>>> ListAdministratorsAsync(
        Guid academyId,
        CancellationToken cancellationToken = default)
    {
        var roles = await dbContext.Roles
            .Where(r => r.AcademyId == academyId)
            .ToListAsync(cancellationToken);

        var adminRole = roles.FirstOrDefault(r => string.Equals(r.Code.Value, "academy_admin", StringComparison.OrdinalIgnoreCase));
        if (adminRole is null)
            return Result.Success<IReadOnlyList<AcademyAdministratorDto>>(Array.Empty<AcademyAdministratorDto>());

        var assignments = await dbContext.RoleAssignments
            .Where(a => a.AcademyId == academyId && a.RoleId == adminRole.Id && a.Status == AcademyRoleAssignmentStatus.Active)
            .ToListAsync(cancellationToken);

        if (assignments.Count == 0)
            return Result.Success<IReadOnlyList<AcademyAdministratorDto>>(Array.Empty<AcademyAdministratorDto>());

        var membershipIds = assignments.Select(a => a.MembershipId).Distinct().ToList();
        var memberships = await dbContext.Memberships
            .Where(m => m.AcademyId == academyId && membershipIds.Contains(m.Id))
            .ToListAsync(cancellationToken);

        var accountIds = memberships.Select(m => m.AcademyAccountId).Distinct().ToList();
        var accounts = await dbContext.Accounts
            .Where(a => a.AcademyId == academyId && accountIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        var identityUserIds = accounts.Select(a => a.IdentityUserId.Value).Distinct().ToList();
        var users = await dbContext.Users
            .Where(u => identityUserIds.Contains(u.Id))
            .ToListAsync(cancellationToken);

        var membershipById = memberships.ToDictionary(m => m.Id);
        var accountById = accounts.ToDictionary(a => a.Id);
        var userById = users.ToDictionary(u => u.Id);

        var results = new List<AcademyAdministratorDto>();
        foreach (var assignment in assignments.OrderByDescending(a => a.AssignedAtUtc))
        {
            if (!membershipById.TryGetValue(assignment.MembershipId, out var membership))
                continue;
            if (!accountById.TryGetValue(membership.AcademyAccountId, out var account))
                continue;

            userById.TryGetValue(account.IdentityUserId.Value, out var identityUser);
            results.Add(new AcademyAdministratorDto(
                AccountId: account.Id.Value,
                AcademyId: academyId,
                Email: identityUser?.Email ?? account.Email ?? string.Empty,
                DisplayName: identityUser?.DisplayName,
                EmailConfirmed: identityUser?.EmailConfirmed ?? account.EmailConfirmed,
                AccountStatus: account.Status,
                MembershipStatus: membership.Status,
                RoleCode: adminRole.Code.Value,
                RoleName: adminRole.Name,
                AssignedAtUtc: assignment.AssignedAtUtc));
        }

        return Result.Success<IReadOnlyList<AcademyAdministratorDto>>(results);
    }

    private static IReadOnlyList<AcademyPermissionDescriptor> BuildFallbackAcademyPermissions() =>
        typeof(AcademyPermissionCatalog)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => new AcademyPermissionDescriptor((string)f.GetRawConstantValue()!, f.Name, "iam"))
            .ToList();

    private async Task<Result> CheckAcademyUserQuotaAsync(Guid academyId, CancellationToken cancellationToken)
    {
        if (entitlementChecker is null || academyTenantLookup is null)
            return Result.Success();

        var tenantId = await academyTenantLookup.GetTenantIdForAcademyAsync(academyId, cancellationToken);
        if (!tenantId.HasValue)
            return Result.Success();

        var currentCount = await dbContext.Accounts
            .CountAsync(a => a.AcademyId == academyId && a.Status != AcademyAccountStatus.Deactivated, cancellationToken);

        if (!await entitlementChecker.CanCreateUserAsync(tenantId.Value, currentCount, cancellationToken))
            return Result.Failure(IamAuthErrors.PlanLimitExceeded("Current subscription plan user/account limit has been reached. Upgrade your plan to add more accounts."));

        return Result.Success();
    }

    private async Task<Result<AcademyAccount>> ValidateAcademyEligibilityAsync(
        Guid academyId,
        Guid identityUserId,
        CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdentityUserIdAsync(
            new AcademyIdentityUserId(identityUserId),
            cancellationToken);

        if (account is null || account.AcademyId != academyId || !account.IsEligibleForAuthentication)
            return Result.Failure<AcademyAccount>(IamAuthErrors.InvalidCredentials());

        var membership = await membershipRepository.GetByAccountIdAsync(account.Id, cancellationToken);
        if (membership is null || !membership.IsEligibleForAuthorization)
            return Result.Failure<AcademyAccount>(IamAuthErrors.MembershipRequired());

        return Result.Success(account);
    }

    private async Task<Result<AuthSignInOutcomeDto>> CreateMfaChallengeOutcomeAsync(
        Guid academyId,
        Guid accountId,
        Guid identityUserId,
        CancellationToken cancellationToken)
    {
        var rawChallengeId = jwtTokenService.GenerateOpaqueToken(32);
        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Academy);

        dbContext.MfaChallenges.Add(new AcademyMfaChallenge
        {
            Id = Guid.NewGuid(),
            AcademyId = academyId,
            ChallengeTokenHash = jwtTokenService.HashToken(rawChallengeId),
            AcademyAccountId = accountId,
            IdentityUserId = identityUserId,
            IssuedAtUtc = nowUtc,
            ExpiresAtUtc = nowUtc.AddMinutes(contextOptions.MfaChallengeLifetimeMinutes)
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new AuthSignInOutcomeDto(
            AuthStatus.MfaRequired,
            Assurance: null,
            AuthenticatedAtUtc: null,
            Tokens: null,
            MfaChallengeId: rawChallengeId,
            AvailableMfaMethods: TotpAndRecoveryMethods,
            ActorId: null,
            ContextId: null));
    }

    private async Task<AuthTokenPairDto> CreateSessionAndTokensAsync(
        Guid academyId,
        Guid accountId,
        Guid identityUserId,
        AuthAssuranceLevel assurance,
        Guid tokenFamilyId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Academy);
        var rawRefreshToken = jwtTokenService.GenerateOpaqueToken(48);
        var refreshExpiresAtUtc = nowUtc.AddDays(contextOptions.RefreshTokenLifetimeDays);

        await EnforceConcurrentSessionLimitAsync(academyId, accountId, contextOptions.MaxConcurrentSessions, nowUtc, cancellationToken);

        var session = new AcademyAuthSession
        {
            Id = Guid.NewGuid(),
            AcademyId = academyId,
            AcademyAccountId = accountId,
            IdentityUserId = identityUserId,
            TokenFamilyId = tokenFamilyId,
            RefreshTokenHash = jwtTokenService.HashToken(rawRefreshToken),
            Assurance = assurance,
            IssuedAtUtc = nowUtc,
            ExpiresAtUtc = refreshExpiresAtUtc,
            UserAgent = userAgent,
            IpAddress = ipAddress
        };

        dbContext.AuthSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, accessExpiresAtUtc) = jwtTokenService.IssueAccessToken(
            IdentityContext.Academy,
            ActorType.Human,
            identityUserId,
            accountId,
            session.Id,
            assurance,
            contextId: academyId);

        return new AuthTokenPairDto(
            accessToken,
            accessExpiresAtUtc,
            rawRefreshToken,
            refreshExpiresAtUtc,
            session.Id);
    }

    private async Task<AuthTokenPairDto> RotateSessionAndTokensAsync(
        AcademyAuthSession existingSession,
        string? userAgent,
        string? ipAddress,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Academy);
        var rawRefreshToken = jwtTokenService.GenerateOpaqueToken(48);
        var refreshExpiresAtUtc = nowUtc.AddDays(contextOptions.RefreshTokenLifetimeDays);
        var newSessionId = Guid.NewGuid();

        existingSession.RevokedAtUtc = nowUtc;
        existingSession.ReplacedBySessionId = newSessionId;

        var newSession = new AcademyAuthSession
        {
            Id = newSessionId,
            AcademyId = existingSession.AcademyId,
            AcademyAccountId = existingSession.AcademyAccountId,
            IdentityUserId = existingSession.IdentityUserId,
            TokenFamilyId = existingSession.TokenFamilyId,
            RefreshTokenHash = jwtTokenService.HashToken(rawRefreshToken),
            Assurance = existingSession.Assurance,
            IssuedAtUtc = nowUtc,
            ExpiresAtUtc = refreshExpiresAtUtc,
            UserAgent = userAgent ?? existingSession.UserAgent,
            IpAddress = ipAddress ?? existingSession.IpAddress
        };

        dbContext.AuthSessions.Add(newSession);
        await dbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, accessExpiresAtUtc) = jwtTokenService.IssueAccessToken(
            IdentityContext.Academy,
            ActorType.Human,
            existingSession.IdentityUserId,
            existingSession.AcademyAccountId,
            newSession.Id,
            existingSession.Assurance,
            contextId: existingSession.AcademyId);

        return new AuthTokenPairDto(
            accessToken,
            accessExpiresAtUtc,
            rawRefreshToken,
            refreshExpiresAtUtc,
            newSession.Id);
    }

    private async Task RevokeTokenFamilyAsync(Guid tokenFamilyId, Guid academyId, Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var familySessions = await dbContext.AuthSessions
            .Where(x => x.TokenFamilyId == tokenFamilyId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in familySessions)
            session.RevokedAtUtc = nowUtc;

        if (familySessions.Count > 0)
            await dbContext.SaveChangesAsync(cancellationToken);

        var ttl = AccessTokenTtl();
        foreach (var session in familySessions)
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Academy, session.Id, ttl, cancellationToken);

        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(accountId), cancellationToken);
        if (account is not null)
        {
            var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
            if (!string.IsNullOrWhiteSpace(user?.Email))
            {
                await notificationDispatcher.DispatchAsync(
                    new AuthNotificationMessage(IdentityContext.Academy, AuthNotificationType.SecurityAlert, user.Email, Token: null, ExpiresAtUtc: null, ContextId: academyId),
                    cancellationToken);
            }
        }
    }

    private async Task RevokeAllAccountSessionsAsync(
        Guid academyId,
        Guid accountId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var activeSessions = await dbContext.AuthSessions
            .Where(x => x.AcademyId == academyId && x.AcademyAccountId == accountId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
            session.RevokedAtUtc = nowUtc;

        if (activeSessions.Count > 0)
            await dbContext.SaveChangesAsync(cancellationToken);

        await tokenRevocationStore.RevokeAllForActorAsync(IdentityContext.Academy, accountId, nowUtc, AccessTokenTtl(), cancellationToken);
    }

    private async Task EnforceConcurrentSessionLimitAsync(Guid academyId, Guid accountId, int maxConcurrentSessions, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        if (maxConcurrentSessions <= 0)
            return;

        var activeSessions = await dbContext.AuthSessions
            .Where(x => x.AcademyId == academyId && x.AcademyAccountId == accountId && x.RevokedAtUtc == null && x.ExpiresAtUtc > nowUtc)
            .OrderBy(x => x.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        var excessCount = activeSessions.Count - maxConcurrentSessions + 1;
        if (excessCount <= 0)
            return;

        var ttl = AccessTokenTtl();
        foreach (var oldest in activeSessions.Take(excessCount))
        {
            oldest.RevokedAtUtc = nowUtc;
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Academy, oldest.Id, ttl, cancellationToken);
        }
    }

    private TimeSpan AccessTokenTtl() =>
        TimeSpan.FromMinutes(jwtTokenService.GetContextOptions(IdentityContext.Academy).AccessTokenLifetimeMinutes);

    private static string NormalizeCode(string code) =>
        code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Trim();

    private static Error? MapIdentityPasswordError(IdentityResult result, Error? fallback)
    {
        var passwordErrors = result.Errors
            .Where(e => e.Code.StartsWith("Password", StringComparison.OrdinalIgnoreCase))
            .Select(e => e.Description)
            .ToArray();

        return passwordErrors.Length > 0
            ? IamAuthErrors.PasswordPolicyFailed(string.Join(" ", passwordErrors))
            : fallback;
    }
}
