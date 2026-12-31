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
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Application.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Authentication;

/// <summary>
/// Implements <see cref="ITenantAuthenticationService"/> against the isolated Tenant ASP.NET Core Identity store
/// and <see cref="TenantIamDbContext"/>, enforcing domain account status, active Tenant membership binding,
/// Google/GitHub immutable subject matching, TOTP MFA, and rotatable refresh tokens with replay detection.
/// </summary>
public sealed class TenantAuthenticationService(
    UserManager<TenantIdentityUser> userManager,
    TenantIamDbContext dbContext,
    ITenantAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    IJwtTokenService jwtTokenService,
    ITokenRevocationStore tokenRevocationStore,
    IAuthNotificationDispatcher notificationDispatcher,
    IClock clock,
    ITenantEntitlementChecker? entitlementChecker = null) : ITenantAuthenticationService
{
    private static readonly string[] TotpAndRecoveryMethods = ["totp", "recovery_code"];

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> SignInAsync(
        string email,
        string password,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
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

        var account = await accountRepository.GetByIdentityUserIdAsync(
            new TenantIdentityUserId(user.Id),
            cancellationToken);

        if (account is null || account.Status != TenantAccountStatus.Active)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        var tenantIdResult = await ResolveActiveTenantIdAsync(account.Id, requestedTenantId, cancellationToken);
        if (tenantIdResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(tenantIdResult.Error);

        await userManager.ResetAccessFailedCountAsync(user);

        if (await userManager.GetTwoFactorEnabledAsync(user))
            return await CreateMfaChallengeOutcomeAsync(account.Id.Value, user.Id, tenantIdResult.Value, cancellationToken);

        var tokens = await CreateSessionAndTokensAsync(
            account.Id.Value,
            user.Id,
            tenantIdResult.Value,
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
            ContextId: tenantIdResult.Value));
    }

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> SignInWithExternalProviderAsync(
        ExternalIdentityClaimsDto claims,
        Guid? requestedTenantId,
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

        var account = await accountRepository.GetByIdentityUserIdAsync(
            new TenantIdentityUserId(user.Id),
            cancellationToken);

        if (account is null || account.Status != TenantAccountStatus.Active)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        var tenantIdResult = await ResolveActiveTenantIdAsync(account.Id, requestedTenantId, cancellationToken);
        if (tenantIdResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(tenantIdResult.Error);

        if (await userManager.GetTwoFactorEnabledAsync(user))
            return await CreateMfaChallengeOutcomeAsync(account.Id.Value, user.Id, tenantIdResult.Value, cancellationToken);

        var tokens = await CreateSessionAndTokensAsync(
            account.Id.Value,
            user.Id,
            tenantIdResult.Value,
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
            ContextId: tenantIdResult.Value));
    }

    /// <inheritdoc />
    public async Task<Result> LinkExternalLoginAsync(
        Guid accountId,
        ExternalIdentityClaimsDto claims,
        CancellationToken cancellationToken = default)
    {
        if (!claims.EmailVerified)
            return Result.Failure(IamAuthErrors.ExternalEmailUnverified());

        if (string.IsNullOrWhiteSpace(claims.ProviderSubjectId))
            return Result.Failure(IamAuthErrors.ExternalLoginNotLinked());

        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(accountId));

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
    public async Task<Result<AuthSignInOutcomeDto>> VerifyMfaAsync(
        string challengeId,
        string code,
        bool isRecoveryCode,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var challengeHash = jwtTokenService.HashToken(challengeId.Trim());

        var challenge = await dbContext.MfaChallenges
            .FirstOrDefaultAsync(x => x.ChallengeTokenHash == challengeHash, cancellationToken);

        if (challenge is null || challenge.ConsumedAtUtc is not null || challenge.ExpiresAtUtc <= nowUtc)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ChallengeInvalidOrExpired());

        var user = await userManager.FindByIdAsync(challenge.IdentityUserId.ToString("D"));
        if (user is null || await userManager.IsLockedOutAsync(user))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        var account = await accountRepository.GetByIdAsync(
            new TenantAccountId(challenge.TenantAccountId),
            cancellationToken);

        if (account is null || account.Status != TenantAccountStatus.Active)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        var tenantIdResult = await ResolveActiveTenantIdAsync(
            account.Id,
            requestedTenantId ?? challenge.RequestedTenantId,
            cancellationToken);

        if (tenantIdResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(tenantIdResult.Error);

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

        var tokens = await CreateSessionAndTokensAsync(
            account.Id.Value,
            user.Id,
            tenantIdResult.Value,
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
            ContextId: tenantIdResult.Value));
    }

    /// <inheritdoc />
    public async Task<Result<AuthTokenPairDto>> RefreshSessionAsync(
        string refreshToken,
        Guid? requestedTenantId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var hash = jwtTokenService.HashToken(refreshToken.Trim());

        var existingSession = await dbContext.AuthSessions
            .FirstOrDefaultAsync(x => x.RefreshTokenHash == hash, cancellationToken);

        if (existingSession is null)
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());

        if (existingSession.RevokedAtUtc is not null)
        {
            if (existingSession.ReplacedBySessionId is not null)
            {
                await RevokeTokenFamilyAsync(existingSession.TokenFamilyId, existingSession.TenantAccountId, nowUtc, cancellationToken);
                return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenReplayDetected());
            }

            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        if (existingSession.ExpiresAtUtc <= nowUtc)
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());

        var account = await accountRepository.GetByIdAsync(
            new TenantAccountId(existingSession.TenantAccountId),
            cancellationToken);

        if (account is null || account.Status != TenantAccountStatus.Active)
        {
            existingSession.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        var user = await userManager.FindByIdAsync(existingSession.IdentityUserId.ToString("D"));
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            existingSession.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        var targetTenantResult = await ResolveActiveTenantIdAsync(
            account.Id,
            requestedTenantId ?? existingSession.ActiveTenantId,
            cancellationToken);

        if (targetTenantResult.IsFailure)
            return Result.Failure<AuthTokenPairDto>(targetTenantResult.Error);

        var newTokens = await RotateSessionAndTokensAsync(
            existingSession,
            targetTenantResult.Value,
            userAgent,
            ipAddress,
            nowUtc,
            cancellationToken);

        return Result.Success(newTokens);
    }

    /// <inheritdoc />
    public async Task<Result> SignOutAsync(
        Guid accountId,
        Guid? sessionId,
        bool revokeAllSessions,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;

        if (revokeAllSessions || !sessionId.HasValue)
        {
            await RevokeAllAccountSessionsAsync(accountId, nowUtc, cancellationToken);
            return Result.Success();
        }

        var session = await dbContext.AuthSessions
            .FirstOrDefaultAsync(x => x.Id == sessionId.Value && x.TenantAccountId == accountId, cancellationToken);

        if (session is null)
            return Result.Failure(IamAuthErrors.SessionNotFound());

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Tenant, session.Id, AccessTokenTtl(), cancellationToken);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<TenantCurrentAccountDto>> GetCurrentAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is null)
            return Result.Failure<TenantCurrentAccountDto>(TenantIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        var memberships = await membershipRepository.GetByAccountIdAsync(account.Id, cancellationToken);

        return Result.Success(new TenantCurrentAccountDto(
            account.Id.Value,
            account.IdentityUserId.Value,
            user?.Email ?? string.Empty,
            account.Status,
            user is not null && await userManager.GetTwoFactorEnabledAsync(user),
            memberships.Select(TenantMembershipDto.FromEntity).ToArray()));
    }

    /// <inheritdoc />
    public async Task<Result> ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return Result.Success();

        if (!user.EmailConfirmed)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.EmailNotVerified());

        var account = await accountRepository.GetByIdentityUserIdAsync(
            new TenantIdentityUserId(user.Id),
            cancellationToken);

        if (account is null || account.Status == TenantAccountStatus.Deactivated)
            return Result.Success();

        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Tenant);

        var existingTokens = await dbContext.PasswordResetTokens
            .Where(x => x.TenantAccountId == account.Id.Value && x.ConsumedAtUtc == null && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var prior in existingTokens)
            prior.RevokedAtUtc = nowUtc;

        var rawResetToken = jwtTokenService.GenerateOpaqueToken(48);
        var expiresAtUtc = nowUtc.AddMinutes(contextOptions.PasswordResetTokenLifetimeMinutes);

        dbContext.PasswordResetTokens.Add(new TenantPasswordResetToken
        {
            Id = Guid.NewGuid(),
            TokenHash = jwtTokenService.HashToken(rawResetToken),
            TenantAccountId = account.Id.Value,
            IdentityUserId = user.Id,
            IssuedAtUtc = nowUtc,
            ExpiresAtUtc = expiresAtUtc
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await notificationDispatcher.DispatchAsync(
            new AuthNotificationMessage(
                IdentityContext.Tenant,
                AuthNotificationType.PasswordReset,
                user.Email ?? email.Trim(),
                rawResetToken,
                expiresAtUtc,
                ContextId: null),
            cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ResetPasswordAsync(
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var tokenHash = jwtTokenService.HashToken(token.Trim());

        var record = await dbContext.PasswordResetTokens
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        if (record is null || record.ConsumedAtUtc is not null || record.RevokedAtUtc is not null || record.ExpiresAtUtc <= nowUtc)
            return Result.Failure(IamAuthErrors.ResetTokenInvalid());

        var account = await accountRepository.GetByIdAsync(
            new TenantAccountId(record.TenantAccountId),
            cancellationToken);

        if (account is null || account.Status == TenantAccountStatus.Deactivated)
            return Result.Failure(IamAuthErrors.ResetTokenInvalid());

        var user = await userManager.FindByIdAsync(record.IdentityUserId.ToString("D"));
        if (user is null)
            return Result.Failure(IamAuthErrors.ResetTokenInvalid());

        var internalIdentityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, internalIdentityToken, newPassword);
        if (!result.Succeeded)
            return Result.Failure(MapIdentityPasswordError(result, IamAuthErrors.ResetTokenInvalid()));

        record.ConsumedAtUtc = nowUtc;
        await dbContext.SaveChangesAsync(cancellationToken);

        await userManager.UpdateSecurityStampAsync(user);
        await RevokeAllAccountSessionsAsync(account.Id.Value, nowUtc, cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ChangePasswordAsync(
        Guid accountId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(accountId));

        var changeResult = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!changeResult.Succeeded)
            return Result.Failure(MapIdentityPasswordError(changeResult, IamAuthErrors.InvalidCredentials()));

        await userManager.UpdateSecurityStampAsync(user);
        await RevokeAllAccountSessionsAsync(accountId, clock.UtcNow, cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is null)
            return Result.Failure<MfaEnrollmentDto>(TenantIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure<MfaEnrollmentDto>(TenantIamErrors.AccountNotFound(accountId));

        var key = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }

        return Result.Success(jwtTokenService.FormatTotpEnrollment(
            IdentityContext.Tenant,
            user.Email ?? user.UserName ?? accountId.ToString("D"),
            key!));
    }

    /// <inheritdoc />
    public async Task<Result<MfaRecoveryCodesDto>> ConfirmMfaEnrollmentAsync(
        Guid accountId,
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is null)
            return Result.Failure<MfaRecoveryCodesDto>(TenantIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure<MfaRecoveryCodesDto>(TenantIamErrors.AccountNotFound(accountId));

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
        Guid accountId,
        string currentPassword,
        string verificationCode,
        bool isRecoveryCode,
        CancellationToken cancellationToken = default)
    {
        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(accountId));

        var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(accountId));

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
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var sessions = await dbContext.AuthSessions
            .AsNoTracking()
            .Where(x => x.TenantAccountId == accountId)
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
        Guid accountId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await dbContext.AuthSessions
            .FirstOrDefaultAsync(x => x.Id == sessionId && x.TenantAccountId == accountId, cancellationToken);

        if (session is null)
            return Result.Failure(IamAuthErrors.SessionNotFound());

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = clock.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Tenant, session.Id, AccessTokenTtl(), cancellationToken);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> VerifyEmailAsync(
        string email,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var confirmResult = await userManager.ConfirmEmailAsync(user, token.Trim());
        if (!confirmResult.Succeeded)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var account = await accountRepository.GetByIdentityUserIdAsync(
            new TenantIdentityUserId(user.Id),
            cancellationToken);

        if (account is null)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        var nowUtc = clock.UtcNow;
        var systemActor = new ActorReference(account.Id.Value, ActorType.System, IdentityContext.Platform);

        if (account.Status == TenantAccountStatus.PendingActivation)
            account.Activate(nowUtc, systemActor);

        var memberships = await membershipRepository.GetByAccountIdAsync(account.Id, cancellationToken);
        foreach (var membership in memberships.Where(m => m.Status == TenantMembershipStatus.Pending))
        {
            var tenantSystemActor = new ActorReference(account.Id.Value, ActorType.System, IdentityContext.Tenant, membership.TenantId);
            membership.Activate(nowUtc, tenantSystemActor);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ResendEmailVerificationAsync(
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
                IdentityContext.Tenant,
                AuthNotificationType.EmailVerification,
                user.Email,
                verificationToken,
                clock.UtcNow.AddHours(24),
                ContextId: null),
            cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> ProvisionAccountAsync(
        string email,
        string displayName,
        string initialPassword,
        Guid? initialTenantId,
        bool activateImmediately,
        ActorReference actor,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(normalizedEmail) is not null)
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation($"A Tenant account with email '{normalizedEmail}' already exists."));

        if (initialTenantId.HasValue && initialTenantId.Value != Guid.Empty && entitlementChecker is not null)
        {
            var currentCount = await dbContext.Memberships
                .CountAsync(m => m.TenantId == initialTenantId.Value && m.Status != TenantMembershipStatus.Revoked, cancellationToken);
            if (!await entitlementChecker.CanCreateUserAsync(initialTenantId.Value, currentCount, cancellationToken))
                return Result.Failure<Guid>(IamAuthErrors.PlanLimitExceeded("Current subscription plan user/account limit has been reached. Upgrade your plan to add more accounts."));
        }

        var identityUser = new TenantIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            EmailConfirmed = !requireEmailConfirmation
        };

        var createResult = await userManager.CreateAsync(identityUser, initialPassword);
        if (!createResult.Succeeded)
            return Result.Failure<Guid>(MapIdentityPasswordError(createResult, TenantIamErrors.DomainRuleViolation("Failed to provision Tenant identity user.")));

        var nowUtc = clock.UtcNow;
        var account = TenantAccount.Create(
            TenantAccountId.New(),
            new TenantIdentityUserId(identityUser.Id),
            displayName.Trim(),
            normalizedEmail,
            nowUtc,
            actor);

        if (activateImmediately && !requireEmailConfirmation)
            account.Activate(nowUtc, actor);

        await accountRepository.AddAsync(account, cancellationToken);

        if (initialTenantId.HasValue && initialTenantId.Value != Guid.Empty)
        {
            var membership = TenantMembership.Create(
                TenantMembershipId.New(),
                account.Id,
                initialTenantId.Value,
                nowUtc,
                actor);

            if (activateImmediately && !requireEmailConfirmation)
                membership.Activate(nowUtc, actor);

            await membershipRepository.AddAsync(membership, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (requireEmailConfirmation)
        {
            var verificationToken = await userManager.GenerateEmailConfirmationTokenAsync(identityUser);
            await notificationDispatcher.DispatchAsync(
                new AuthNotificationMessage(
                    IdentityContext.Tenant,
                    AuthNotificationType.EmailVerification,
                    normalizedEmail,
                    verificationToken,
                    nowUtc.AddHours(24),
                    ContextId: initialTenantId),
                cancellationToken);
        }

        return Result.Success(account.Id.Value);
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> BootstrapAdministratorAsync(
        Guid tenantId,
        string email,
        string displayName,
        string initialPassword,
        bool activateImmediately,
        ActorReference initiator,
        bool requireEmailConfirmation = true,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var platformSystemActor = new ActorReference(initiator.ActorId, ActorType.System, IdentityContext.Platform);

        var existingPermissions = await dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionByCode = existingPermissions.ToDictionary(p => p.Code.Value, StringComparer.OrdinalIgnoreCase);

        var constants = typeof(TenantPermissionCatalog)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (Name: f.Name, Code: (string)f.GetRawConstantValue()!))
            .ToList();

        var permissionsAdded = false;
        foreach (var (name, code) in constants)
        {
            if (permissionByCode.ContainsKey(code))
                continue;

            var segments = code.Split('.', StringSplitOptions.RemoveEmptyEntries);
            var category = segments.Length >= 2 && segments[0].Equals("tenant", StringComparison.OrdinalIgnoreCase)
                ? segments[1]
                : (segments.Length > 0 ? segments[0] : "tenant");

            var permission = TenantPermission.Create(
                TenantPermissionId.New(),
                new TenantPermissionCode(code),
                name,
                $"Tenant capability '{code}'.",
                category,
                nowUtc,
                platformSystemActor);

            dbContext.Permissions.Add(permission);
            permissionByCode[code] = permission;
            permissionsAdded = true;
        }

        if (permissionsAdded)
            await dbContext.SaveChangesAsync(cancellationToken);

        var roles = await dbContext.Roles
            .Include(r => r.Permissions)
            .ToListAsync(cancellationToken);

        var tenantAdminRole = roles.FirstOrDefault(r =>
            string.Equals(r.Code.Value, "tenant_admin", StringComparison.OrdinalIgnoreCase) &&
            r.Origin == TenantRoleOrigin.SystemDefined);

        if (tenantAdminRole is null)
        {
            tenantAdminRole = TenantRole.CreateSystemDefined(
                TenantRoleId.New(),
                new TenantRoleCode("tenant_admin"),
                "Tenant Administrator",
                "System-defined Tenant Administrator role with full Tenant IAM catalog capabilities.",
                nowUtc,
                platformSystemActor);

            dbContext.Roles.Add(tenantAdminRole);
        }

        foreach (var permission in permissionByCode.Values.Where(p => p.IsActive))
        {
            if (!tenantAdminRole.HasPermission(permission.Id))
                tenantAdminRole.AddPermission(permission, nowUtc, platformSystemActor);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var provisionResult = await ProvisionAccountAsync(
            email,
            displayName,
            initialPassword,
            initialTenantId: tenantId,
            activateImmediately,
            platformSystemActor,
            requireEmailConfirmation,
            cancellationToken);

        if (provisionResult.IsFailure)
            return Result.Failure<Guid>(provisionResult.Error);

        var accountId = provisionResult.Value;
        var accountDomainId = new TenantAccountId(accountId);
        var membership = await dbContext.Memberships
            .FirstOrDefaultAsync(m => m.TenantAccountId == accountDomainId && m.TenantId == tenantId, cancellationToken);

        if (membership is null)
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation("Membership could not be resolved for the newly provisioned Tenant administrator."));

        var assignment = TenantRoleAssignment.Create(
            TenantRoleAssignmentId.New(),
            tenantId,
            membership.Id,
            tenantAdminRole.Id,
            TenantScope.ForTenant(tenantId),
            nowUtc,
            nowUtc,
            effectiveUntilUtc: null,
            platformSystemActor,
            activateImmediately: true);

        dbContext.RoleAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(accountId);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TenantAdministratorDto>>> ListAdministratorsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var roles = await dbContext.Roles.ToListAsync(cancellationToken);
        var adminRole = roles.FirstOrDefault(r =>
            string.Equals(r.Code.Value, "tenant_admin", StringComparison.OrdinalIgnoreCase) &&
            r.Origin == TenantRoleOrigin.SystemDefined);

        if (adminRole is null)
            return Result.Success<IReadOnlyList<TenantAdministratorDto>>(Array.Empty<TenantAdministratorDto>());

        var assignments = await dbContext.RoleAssignments
            .Where(a => a.TenantId == tenantId && a.RoleId == adminRole.Id && a.Status == TenantRoleAssignmentStatus.Active)
            .ToListAsync(cancellationToken);

        if (assignments.Count == 0)
            return Result.Success<IReadOnlyList<TenantAdministratorDto>>(Array.Empty<TenantAdministratorDto>());

        var membershipIds = assignments.Select(a => a.MembershipId).Distinct().ToList();
        var memberships = await dbContext.Memberships
            .Where(m => m.TenantId == tenantId && membershipIds.Contains(m.Id))
            .ToListAsync(cancellationToken);

        var accountIds = memberships.Select(m => m.TenantAccountId).Distinct().ToList();
        var accounts = await dbContext.Accounts
            .Where(a => accountIds.Contains(a.Id))
            .ToListAsync(cancellationToken);

        var identityUserIds = accounts.Select(a => a.IdentityUserId.Value).Distinct().ToList();
        var users = await dbContext.Users
            .Where(u => identityUserIds.Contains(u.Id))
            .ToListAsync(cancellationToken);

        var membershipById = memberships.ToDictionary(m => m.Id);
        var accountById = accounts.ToDictionary(a => a.Id);
        var userById = users.ToDictionary(u => u.Id);

        var results = new List<TenantAdministratorDto>();
        foreach (var assignment in assignments.OrderByDescending(a => a.AssignedAtUtc))
        {
            if (!membershipById.TryGetValue(assignment.MembershipId, out var membership))
                continue;
            if (!accountById.TryGetValue(membership.TenantAccountId, out var account))
                continue;

            userById.TryGetValue(account.IdentityUserId.Value, out var identityUser);
            results.Add(new TenantAdministratorDto(
                AccountId: account.Id.Value,
                TenantId: tenantId,
                Email: identityUser?.Email ?? account.ContactEmail ?? string.Empty,
                DisplayName: identityUser?.DisplayName ?? account.DisplayName,
                EmailConfirmed: identityUser?.EmailConfirmed ?? false,
                AccountStatus: account.Status,
                MembershipStatus: membership.Status,
                RoleCode: adminRole.Code.Value,
                RoleName: adminRole.Name,
                AssignedAtUtc: assignment.AssignedAtUtc));
        }

        return Result.Success<IReadOnlyList<TenantAdministratorDto>>(results);
    }

    private async Task<Result<Guid>> ResolveActiveTenantIdAsync(
        TenantAccountId accountId,
        Guid? requestedTenantId,
        CancellationToken cancellationToken)
    {
        var memberships = await membershipRepository.GetByAccountIdAsync(accountId, cancellationToken);
        var activeMemberships = memberships
            .Where(m => m.Status == TenantMembershipStatus.Active)
            .ToList();

        if (activeMemberships.Count == 0)
            return Result.Failure<Guid>(IamAuthErrors.MembershipRequired());

        if (requestedTenantId.HasValue && requestedTenantId.Value != Guid.Empty)
        {
            var matched = activeMemberships.FirstOrDefault(m => m.TenantId == requestedTenantId.Value);
            return matched is not null
                ? Result.Success(matched.TenantId)
                : Result.Failure<Guid>(IamAuthErrors.MembershipRequired());
        }

        return Result.Success(activeMemberships[0].TenantId);
    }

    private async Task<Result<AuthSignInOutcomeDto>> CreateMfaChallengeOutcomeAsync(
        Guid accountId,
        Guid identityUserId,
        Guid resolvedTenantId,
        CancellationToken cancellationToken)
    {
        var rawChallengeId = jwtTokenService.GenerateOpaqueToken(32);
        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Tenant);

        dbContext.MfaChallenges.Add(new TenantMfaChallenge
        {
            Id = Guid.NewGuid(),
            ChallengeTokenHash = jwtTokenService.HashToken(rawChallengeId),
            TenantAccountId = accountId,
            IdentityUserId = identityUserId,
            RequestedTenantId = resolvedTenantId,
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
        Guid accountId,
        Guid identityUserId,
        Guid activeTenantId,
        AuthAssuranceLevel assurance,
        Guid tokenFamilyId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Tenant);
        var rawRefreshToken = jwtTokenService.GenerateOpaqueToken(48);
        var refreshExpiresAtUtc = nowUtc.AddDays(contextOptions.RefreshTokenLifetimeDays);

        await EnforceConcurrentSessionLimitAsync(accountId, contextOptions.MaxConcurrentSessions, nowUtc, cancellationToken);

        var session = new TenantAuthSession
        {
            Id = Guid.NewGuid(),
            TenantAccountId = accountId,
            IdentityUserId = identityUserId,
            ActiveTenantId = activeTenantId,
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
            IdentityContext.Tenant,
            ActorType.Human,
            identityUserId,
            accountId,
            session.Id,
            assurance,
            contextId: activeTenantId);

        return new AuthTokenPairDto(
            accessToken,
            accessExpiresAtUtc,
            rawRefreshToken,
            refreshExpiresAtUtc,
            session.Id);
    }

    private async Task<AuthTokenPairDto> RotateSessionAndTokensAsync(
        TenantAuthSession existingSession,
        Guid activeTenantId,
        string? userAgent,
        string? ipAddress,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Tenant);
        var rawRefreshToken = jwtTokenService.GenerateOpaqueToken(48);
        var refreshExpiresAtUtc = nowUtc.AddDays(contextOptions.RefreshTokenLifetimeDays);
        var newSessionId = Guid.NewGuid();

        existingSession.RevokedAtUtc = nowUtc;
        existingSession.ReplacedBySessionId = newSessionId;

        var newSession = new TenantAuthSession
        {
            Id = newSessionId,
            TenantAccountId = existingSession.TenantAccountId,
            IdentityUserId = existingSession.IdentityUserId,
            ActiveTenantId = activeTenantId,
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
            IdentityContext.Tenant,
            ActorType.Human,
            existingSession.IdentityUserId,
            existingSession.TenantAccountId,
            newSession.Id,
            existingSession.Assurance,
            contextId: activeTenantId);

        return new AuthTokenPairDto(
            accessToken,
            accessExpiresAtUtc,
            rawRefreshToken,
            refreshExpiresAtUtc,
            newSession.Id);
    }

    private async Task RevokeTokenFamilyAsync(Guid tokenFamilyId, Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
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
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Tenant, session.Id, ttl, cancellationToken);

        var account = await accountRepository.GetByIdAsync(new TenantAccountId(accountId), cancellationToken);
        if (account is not null)
        {
            var user = await userManager.FindByIdAsync(account.IdentityUserId.Value.ToString("D"));
            if (!string.IsNullOrWhiteSpace(user?.Email))
            {
                await notificationDispatcher.DispatchAsync(
                    new AuthNotificationMessage(IdentityContext.Tenant, AuthNotificationType.SecurityAlert, user.Email, Token: null, ExpiresAtUtc: null, ContextId: null),
                    cancellationToken);
            }
        }
    }

    private async Task RevokeAllAccountSessionsAsync(Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var activeSessions = await dbContext.AuthSessions
            .Where(x => x.TenantAccountId == accountId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
            session.RevokedAtUtc = nowUtc;

        if (activeSessions.Count > 0)
            await dbContext.SaveChangesAsync(cancellationToken);

        await tokenRevocationStore.RevokeAllForActorAsync(IdentityContext.Tenant, accountId, nowUtc, AccessTokenTtl(), cancellationToken);
    }

    private async Task EnforceConcurrentSessionLimitAsync(Guid accountId, int maxConcurrentSessions, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        if (maxConcurrentSessions <= 0)
            return;

        var activeSessions = await dbContext.AuthSessions
            .Where(x => x.TenantAccountId == accountId && x.RevokedAtUtc == null && x.ExpiresAtUtc > nowUtc)
            .OrderBy(x => x.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        var excessCount = activeSessions.Count - maxConcurrentSessions + 1;
        if (excessCount <= 0)
            return;

        var ttl = AccessTokenTtl();
        foreach (var oldest in activeSessions.Take(excessCount))
        {
            oldest.RevokedAtUtc = nowUtc;
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Tenant, oldest.Id, ttl, cancellationToken);
        }
    }

    private TimeSpan AccessTokenTtl() =>
        TimeSpan.FromMinutes(jwtTokenService.GetContextOptions(IdentityContext.Tenant).AccessTokenLifetimeMinutes);

    private static string NormalizeCode(string code) =>
        code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Trim();

    private static Error MapIdentityPasswordError(IdentityResult result, Error fallback)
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
