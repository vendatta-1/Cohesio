using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Authentication;

/// <summary>
/// Implements <see cref="IPlatformAuthenticationService"/> against the isolated Platform ASP.NET Core Identity store
/// and <see cref="PlatformIamDbContext"/>, enforcing lockout, domain operator eligibility, TOTP MFA,
/// refresh token rotation with token-family replay detection, and out-of-band security token dispatch.
/// </summary>
public sealed class PlatformAuthenticationService(
    UserManager<PlatformIdentityUser> userManager,
    PlatformIamDbContext dbContext,
    IPlatformOperatorRepository operatorRepository,
    IPlatformRoleAssignmentRepository roleAssignmentRepository,
    IPlatformRoleRepository roleRepository,
    IJwtTokenService jwtTokenService,
    ITokenRevocationStore tokenRevocationStore,
    IAuthNotificationDispatcher notificationDispatcher,
    IClock clock) : IPlatformAuthenticationService
{
    private static readonly string[] TotpAndRecoveryMethods = ["totp", "recovery_code"];

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> SignInAsync(
        string email,
        string password,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        if (await userManager.IsLockedOutAsync(user))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.AccountLocked());

        var passwordValid = await userManager.CheckPasswordAsync(user, password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            if (await userManager.IsLockedOutAsync(user))
                return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.AccountLocked());

            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());
        }

        if (!user.EmailConfirmed)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.EmailNotVerified());

        var platformOperator = await operatorRepository.GetByIdentityUserIdAsync(
            new PlatformIdentityUserId(user.Id),
            cancellationToken);

        if (platformOperator is null || platformOperator.Status != PlatformOperatorStatus.Active)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        await userManager.ResetAccessFailedCountAsync(user);

        if (await userManager.GetTwoFactorEnabledAsync(user))
        {
            var rawChallengeId = jwtTokenService.GenerateOpaqueToken(32);
            var challengeHash = jwtTokenService.HashToken(rawChallengeId);
            var nowUtc = clock.UtcNow;
            var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Platform);

            dbContext.MfaChallenges.Add(new PlatformMfaChallenge
            {
                Id = Guid.NewGuid(),
                ChallengeTokenHash = challengeHash,
                PlatformOperatorId = platformOperator.Id.Value,
                IdentityUserId = user.Id,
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

        var tokens = await CreateSessionAndTokensAsync(
            platformOperator.Id.Value,
            user.Id,
            AuthAssuranceLevel.Aal1,
            tokenFamilyId: Guid.NewGuid(),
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
            ActorId: platformOperator.Id.Value,
            ContextId: null));
    }

    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> VerifyMfaAsync(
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
            .FirstOrDefaultAsync(x => x.ChallengeTokenHash == challengeHash, cancellationToken);

        if (challenge is null || challenge.ConsumedAtUtc is not null || challenge.ExpiresAtUtc <= nowUtc)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ChallengeInvalidOrExpired());

        var user = await userManager.FindByIdAsync(challenge.IdentityUserId.ToString("D"));
        if (user is null || await userManager.IsLockedOutAsync(user))
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(challenge.PlatformOperatorId),
            cancellationToken);

        if (platformOperator is null || platformOperator.Status != PlatformOperatorStatus.Active)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.InvalidCredentials());

        bool verified;

        if (isRecoveryCode)
        {
            var redeemResult = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code.Trim());
            verified = redeemResult.Succeeded;
        }
        else
        {
            verified = await userManager.VerifyTwoFactorTokenAsync(
                user,
                userManager.Options.Tokens.AuthenticatorTokenProvider,
                NormalizeCode(code));
        }

        if (!verified)
        {
            await userManager.AccessFailedAsync(user);
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.MfaInvalid());
        }

        challenge.ConsumedAtUtc = nowUtc;
        await userManager.ResetAccessFailedCountAsync(user);

        var tokens = await CreateSessionAndTokensAsync(
            platformOperator.Id.Value,
            user.Id,
            AuthAssuranceLevel.Aal2,
            tokenFamilyId: Guid.NewGuid(),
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
            ActorId: platformOperator.Id.Value,
            ContextId: null));
    }

    /// <inheritdoc />
    public async Task<Result<AuthTokenPairDto>> RefreshSessionAsync(
        string refreshToken,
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

        // Replay detection: reusing an already-rotated token compromises the entire token family.
        if (existingSession.RevokedAtUtc is not null)
        {
            if (existingSession.ReplacedBySessionId is not null)
            {
                await RevokeTokenFamilyAsync(existingSession.TokenFamilyId, existingSession.PlatformOperatorId, nowUtc, cancellationToken);
                return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenReplayDetected());
            }

            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());
        }

        if (existingSession.ExpiresAtUtc <= nowUtc)
            return Result.Failure<AuthTokenPairDto>(IamAuthErrors.RefreshTokenInvalid());

        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(existingSession.PlatformOperatorId),
            cancellationToken);

        if (platformOperator is null || platformOperator.Status != PlatformOperatorStatus.Active)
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

        var newTokens = await RotateSessionAndTokensAsync(
            existingSession,
            userAgent,
            ipAddress,
            nowUtc,
            cancellationToken);

        return Result.Success(newTokens);
    }

    /// <inheritdoc />
    public async Task<Result> SignOutAsync(
        Guid operatorId,
        Guid? sessionId,
        bool revokeAllSessions,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;

        if (revokeAllSessions || !sessionId.HasValue)
        {
            await RevokeAllOperatorSessionsAsync(operatorId, nowUtc, cancellationToken);
            return Result.Success();
        }

        var session = await dbContext.AuthSessions
            .FirstOrDefaultAsync(x => x.Id == sessionId.Value && x.PlatformOperatorId == operatorId, cancellationToken);

        if (session is null)
            return Result.Failure(IamAuthErrors.SessionNotFound());

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = nowUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Platform, session.Id, AccessTokenTtl(), cancellationToken);
        }

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<PlatformCurrentOperatorDto>> GetCurrentOperatorAsync(
        Guid operatorId,
        CancellationToken cancellationToken = default)
    {
        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(operatorId),
            cancellationToken);

        if (platformOperator is null)
            return Result.Failure<PlatformCurrentOperatorDto>(PlatformIamErrors.OperatorNotFound(operatorId));

        var user = await userManager.FindByIdAsync(platformOperator.IdentityUserId.Value.ToString("D"));
        var email = user?.Email ?? string.Empty;
        var mfaEnabled = user is not null && await userManager.GetTwoFactorEnabledAsync(user);

        var nowUtc = clock.UtcNow;
        var assignments = await roleAssignmentRepository.GetByOperatorIdAsync(platformOperator.Id, cancellationToken);
        var activeRoleIds = assignments
            .Where(a => a.IsEffectiveAt(nowUtc))
            .Select(a => a.RoleId)
            .Distinct()
            .ToArray();

        var permissionCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (activeRoleIds.Length > 0)
        {
            var roles = await roleRepository.GetByIdsAsync(activeRoleIds, cancellationToken);
            var permissionIds = roles
                .Where(r => r.Status == PlatformRoleStatus.Active)
                .SelectMany(r => r.Permissions)
                .Select(p => p.PermissionId)
                .Distinct()
                .ToArray();

            if (permissionIds.Length > 0)
            {
                var permissions = await dbContext.Permissions
                    .AsNoTracking()
                    .Where(p => permissionIds.Contains(p.Id))
                    .ToListAsync(cancellationToken);

                foreach (var permission in permissions.Where(p => p.IsActive))
                    permissionCodes.Add(permission.Code.Value);
            }
        }

        return Result.Success(new PlatformCurrentOperatorDto(
            platformOperator.Id.Value,
            platformOperator.IdentityUserId.Value,
            email,
            platformOperator.Status,
            mfaEnabled,
            permissionCodes.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray()));
    }

    /// <inheritdoc />
    public async Task<Result> ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return Result.Success();

        if (!user.EmailConfirmed)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.EmailNotVerified());

        var platformOperator = await operatorRepository.GetByIdentityUserIdAsync(
            new PlatformIdentityUserId(user.Id),
            cancellationToken);

        if (platformOperator is null || platformOperator.Status == PlatformOperatorStatus.Deactivated)
            return Result.Success();

        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Platform);

        // Invalidate any prior unused reset tokens so only the latest request remains valid.
        var existingTokens = await dbContext.PasswordResetTokens
            .Where(x => x.PlatformOperatorId == platformOperator.Id.Value && x.ConsumedAtUtc == null && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var prior in existingTokens)
            prior.RevokedAtUtc = nowUtc;

        var rawResetToken = jwtTokenService.GenerateOpaqueToken(48);
        var expiresAtUtc = nowUtc.AddMinutes(contextOptions.PasswordResetTokenLifetimeMinutes);

        dbContext.PasswordResetTokens.Add(new PlatformPasswordResetToken
        {
            Id = Guid.NewGuid(),
            TokenHash = jwtTokenService.HashToken(rawResetToken),
            PlatformOperatorId = platformOperator.Id.Value,
            IdentityUserId = user.Id,
            IssuedAtUtc = nowUtc,
            ExpiresAtUtc = expiresAtUtc
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        await notificationDispatcher.DispatchAsync(
            new AuthNotificationMessage(
                IdentityContext.Platform,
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

        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(record.PlatformOperatorId),
            cancellationToken);

        if (platformOperator is null || platformOperator.Status == PlatformOperatorStatus.Deactivated)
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
        await RevokeAllOperatorSessionsAsync(platformOperator.Id.Value, nowUtc, cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result> ChangePasswordAsync(
        Guid operatorId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(operatorId),
            cancellationToken);

        if (platformOperator is null)
            return Result.Failure(PlatformIamErrors.OperatorNotFound(operatorId));

        var user = await userManager.FindByIdAsync(platformOperator.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(PlatformIamErrors.OperatorNotFound(operatorId));

        var changeResult = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!changeResult.Succeeded)
            return Result.Failure(MapIdentityPasswordError(changeResult, IamAuthErrors.InvalidCredentials()));

        await userManager.UpdateSecurityStampAsync(user);
        await RevokeAllOperatorSessionsAsync(operatorId, clock.UtcNow, cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(
        Guid operatorId,
        CancellationToken cancellationToken = default)
    {
        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(operatorId),
            cancellationToken);

        if (platformOperator is null)
            return Result.Failure<MfaEnrollmentDto>(PlatformIamErrors.OperatorNotFound(operatorId));

        var user = await userManager.FindByIdAsync(platformOperator.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure<MfaEnrollmentDto>(PlatformIamErrors.OperatorNotFound(operatorId));

        var key = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            key = await userManager.GetAuthenticatorKeyAsync(user);
        }

        var dto = jwtTokenService.FormatTotpEnrollment(
            IdentityContext.Platform,
            user.Email ?? user.UserName ?? operatorId.ToString("D"),
            key!);

        return Result.Success(dto);
    }

    /// <inheritdoc />
    public async Task<Result<MfaRecoveryCodesDto>> ConfirmMfaEnrollmentAsync(
        Guid operatorId,
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(operatorId),
            cancellationToken);

        if (platformOperator is null)
            return Result.Failure<MfaRecoveryCodesDto>(PlatformIamErrors.OperatorNotFound(operatorId));

        var user = await userManager.FindByIdAsync(platformOperator.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure<MfaRecoveryCodesDto>(PlatformIamErrors.OperatorNotFound(operatorId));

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
        Guid operatorId,
        string currentPassword,
        string verificationCode,
        bool isRecoveryCode,
        CancellationToken cancellationToken = default)
    {
        var platformOperator = await operatorRepository.GetByIdAsync(
            new PlatformOperatorId(operatorId),
            cancellationToken);

        if (platformOperator is null)
            return Result.Failure(PlatformIamErrors.OperatorNotFound(operatorId));

        var user = await userManager.FindByIdAsync(platformOperator.IdentityUserId.Value.ToString("D"));
        if (user is null)
            return Result.Failure(PlatformIamErrors.OperatorNotFound(operatorId));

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
        Guid operatorId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = clock.UtcNow;
        var sessions = await dbContext.AuthSessions
            .AsNoTracking()
            .Where(x => x.PlatformOperatorId == operatorId)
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
        Guid operatorId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await dbContext.AuthSessions
            .FirstOrDefaultAsync(x => x.Id == sessionId && x.PlatformOperatorId == operatorId, cancellationToken);

        if (session is null)
            return Result.Failure(IamAuthErrors.SessionNotFound());

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = clock.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Platform, session.Id, AccessTokenTtl(), cancellationToken);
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

        var platformOperator = await operatorRepository.GetByIdentityUserIdAsync(
            new PlatformIdentityUserId(user.Id),
            cancellationToken);

        if (platformOperator is null)
            return Result.Failure(IamAuthErrors.EmailVerificationInvalid());

        if (platformOperator.Status == PlatformOperatorStatus.PendingActivation)
        {
            var nowUtc = clock.UtcNow;
            var systemActor = new ActorReference(platformOperator.Id.Value, ActorType.System, IdentityContext.Platform);
            platformOperator.Activate(nowUtc, systemActor);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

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
                IdentityContext.Platform,
                AuthNotificationType.EmailVerification,
                user.Email,
                verificationToken,
                clock.UtcNow.AddHours(24),
                ContextId: null),
            cancellationToken);

        return Result.Success();
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> ProvisionOperatorAsync(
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
            return Result.Failure<Guid>(PlatformIamErrors.DomainRuleViolation($"A Platform operator with email '{normalizedEmail}' already exists."));

        var identityUser = new PlatformIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = displayName.Trim(),
            EmailConfirmed = !requireEmailConfirmation
        };

        var createResult = await userManager.CreateAsync(identityUser, initialPassword);
        if (!createResult.Succeeded)
            return Result.Failure<Guid>(MapIdentityPasswordError(createResult, PlatformIamErrors.DomainRuleViolation("Failed to provision Platform identity user.")));

        var nowUtc = clock.UtcNow;
        var platformOperator = PlatformOperator.Create(
            PlatformOperatorId.New(),
            new PlatformIdentityUserId(identityUser.Id),
            displayName.Trim(),
            nowUtc,
            actor);

        if (activateImmediately && !requireEmailConfirmation)
            platformOperator.Activate(nowUtc, actor);

        await operatorRepository.AddAsync(platformOperator, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (requireEmailConfirmation)
        {
            var verificationToken = await userManager.GenerateEmailConfirmationTokenAsync(identityUser);
            await notificationDispatcher.DispatchAsync(
                new AuthNotificationMessage(
                    IdentityContext.Platform,
                    AuthNotificationType.EmailVerification,
                    normalizedEmail,
                    verificationToken,
                    nowUtc.AddHours(24),
                    ContextId: null),
                cancellationToken);
        }

        return Result.Success(platformOperator.Id.Value);
    }

    private async Task<AuthTokenPairDto> CreateSessionAndTokensAsync(
        Guid operatorId,
        Guid identityUserId,
        AuthAssuranceLevel assurance,
        Guid tokenFamilyId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var nowUtc = clock.UtcNow;
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Platform);
        var rawRefreshToken = jwtTokenService.GenerateOpaqueToken(48);
        var refreshExpiresAtUtc = nowUtc.AddDays(contextOptions.RefreshTokenLifetimeDays);

        await EnforceConcurrentSessionLimitAsync(operatorId, contextOptions.MaxConcurrentSessions, nowUtc, cancellationToken);

        var session = new PlatformAuthSession
        {
            Id = Guid.NewGuid(),
            PlatformOperatorId = operatorId,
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
            IdentityContext.Platform,
            ActorType.Human,
            identityUserId,
            operatorId,
            session.Id,
            assurance,
            contextId: null);

        return new AuthTokenPairDto(
            accessToken,
            accessExpiresAtUtc,
            rawRefreshToken,
            refreshExpiresAtUtc,
            session.Id);
    }

    private async Task<AuthTokenPairDto> RotateSessionAndTokensAsync(
        PlatformAuthSession existingSession,
        string? userAgent,
        string? ipAddress,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var contextOptions = jwtTokenService.GetContextOptions(IdentityContext.Platform);
        var rawRefreshToken = jwtTokenService.GenerateOpaqueToken(48);
        var refreshExpiresAtUtc = nowUtc.AddDays(contextOptions.RefreshTokenLifetimeDays);
        var newSessionId = Guid.NewGuid();

        existingSession.RevokedAtUtc = nowUtc;
        existingSession.ReplacedBySessionId = newSessionId;

        var newSession = new PlatformAuthSession
        {
            Id = newSessionId,
            PlatformOperatorId = existingSession.PlatformOperatorId,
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
            IdentityContext.Platform,
            ActorType.Human,
            existingSession.IdentityUserId,
            existingSession.PlatformOperatorId,
            newSession.Id,
            existingSession.Assurance,
            contextId: null);

        return new AuthTokenPairDto(
            accessToken,
            accessExpiresAtUtc,
            rawRefreshToken,
            refreshExpiresAtUtc,
            newSession.Id);
    }

    private async Task RevokeTokenFamilyAsync(
        Guid tokenFamilyId,
        Guid operatorId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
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
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Platform, session.Id, ttl, cancellationToken);

        var platformOperator = await operatorRepository.GetByIdAsync(new PlatformOperatorId(operatorId), cancellationToken);
        if (platformOperator is not null)
        {
            var user = await userManager.FindByIdAsync(platformOperator.IdentityUserId.Value.ToString("D"));
            if (!string.IsNullOrWhiteSpace(user?.Email))
            {
                await notificationDispatcher.DispatchAsync(
                    new AuthNotificationMessage(IdentityContext.Platform, AuthNotificationType.SecurityAlert, user.Email, Token: null, ExpiresAtUtc: null, ContextId: null),
                    cancellationToken);
            }
        }
    }

    private async Task RevokeAllOperatorSessionsAsync(
        Guid operatorId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var activeSessions = await dbContext.AuthSessions
            .Where(x => x.PlatformOperatorId == operatorId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
            session.RevokedAtUtc = nowUtc;

        if (activeSessions.Count > 0)
            await dbContext.SaveChangesAsync(cancellationToken);

        await tokenRevocationStore.RevokeAllForActorAsync(IdentityContext.Platform, operatorId, nowUtc, AccessTokenTtl(), cancellationToken);
    }

    private async Task EnforceConcurrentSessionLimitAsync(
        Guid operatorId,
        int maxConcurrentSessions,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (maxConcurrentSessions <= 0)
            return;

        var activeSessions = await dbContext.AuthSessions
            .Where(x => x.PlatformOperatorId == operatorId && x.RevokedAtUtc == null && x.ExpiresAtUtc > nowUtc)
            .OrderBy(x => x.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        var excessCount = activeSessions.Count - maxConcurrentSessions + 1;
        if (excessCount <= 0)
            return;

        var ttl = AccessTokenTtl();
        foreach (var oldest in activeSessions.Take(excessCount))
        {
            oldest.RevokedAtUtc = nowUtc;
            await tokenRevocationStore.RevokeSessionAsync(IdentityContext.Platform, oldest.Id, ttl, cancellationToken);
        }
    }

    private TimeSpan AccessTokenTtl() =>
        TimeSpan.FromMinutes(jwtTokenService.GetContextOptions(IdentityContext.Platform).AccessTokenLifetimeMinutes);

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
