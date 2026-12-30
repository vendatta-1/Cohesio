using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// End-to-end tests for <see cref="PlatformAuthenticationService"/> covering primary sign-in,
/// domain lifecycle gating, refresh token rotation and replay-attack family revocation,
/// TOTP MFA enrollment and recovery-code verification, and password reset session revocation.
/// </summary>
public sealed class PlatformAuthenticationServiceTests
{
    private static (ServiceProvider Provider, MutableTestClock Clock, CapturingAuthNotificationDispatcher Dispatcher) BuildHost()
    {
        var clock = new MutableTestClock(DateTimeOffset.UtcNow);
        var dispatcher = new CapturingAuthNotificationDispatcher();
        var dbName = $"platform-auth-{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<IAuthNotificationDispatcher>(dispatcher);

        services.AddDbContext<PlatformIamDbContext>(options =>
            options.UseInMemoryDatabase(dbName));

        services.AddIdentityCore<PlatformIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Lockout.MaxFailedAccessAttempts = 3;
            })
            .AddEntityFrameworkStores<PlatformIamDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<IamJwtOptions>(o =>
        {
            o.Platform.SigningKey = "platform-test-secret-signing-key-at-least-32-bytes!";
            o.Tenant.SigningKey = "tenant-test-secret-signing-key-at-least-32-bytes!!!";
            o.Academy.SigningKey = "academy-test-secret-signing-key-at-least-32-bytes!!";
        });

        services.AddSingleton<ICacheService, InMemoryTestCacheService>();
        services.AddSingleton<ITokenRevocationStore, RedisTokenRevocationStore>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPlatformOperatorRepository, PlatformOperatorRepository>();
        services.AddScoped<IPlatformRoleRepository, PlatformRoleRepository>();
        services.AddScoped<IPlatformRoleAssignmentRepository, PlatformRoleAssignmentRepository>();
        services.AddScoped<IPlatformAuthenticationService, PlatformAuthenticationService>();

        return (services.BuildServiceProvider(), clock, dispatcher);
    }

    private static async Task<(PlatformIdentityUser User, PlatformOperator Operator)> SeedOperatorAsync(
        IServiceScope scope,
        DateTimeOffset nowUtc,
        string email,
        string password,
        bool activate = true)
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<PlatformIdentityUser>>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformIamDbContext>();

        var user = new PlatformIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = "Platform Admin"
        };

        var create = await userManager.CreateAsync(user, password);
        Assert.True(create.Succeeded);

        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);
        var platformOperator = PlatformOperator.Create(
            PlatformOperatorId.New(),
            new PlatformIdentityUserId(user.Id),
            "Platform Admin",
            nowUtc,
            actor);

        if (activate)
            platformOperator.Activate(nowUtc, actor);

        db.Operators.Add(platformOperator);
        await db.SaveChangesAsync();

        return (user, platformOperator);
    }

    [Fact]
    public async Task SignIn_succeeds_for_active_operator_and_denies_pending_or_wrong_password()
    {
        var (provider, clock, _) = BuildHost();
        using var scope = provider.CreateScope();

        await SeedOperatorAsync(scope, clock.UtcNow, "active@cohesio.io", "Str0ng!PlatformPass1", activate: true);
        await SeedOperatorAsync(scope, clock.UtcNow, "pending@cohesio.io", "Str0ng!PlatformPass1", activate: false);

        var auth = scope.ServiceProvider.GetRequiredService<IPlatformAuthenticationService>();

        var ok = await auth.SignInAsync("active@cohesio.io", "Str0ng!PlatformPass1", "TestAgent", "127.0.0.1");
        Assert.True(ok.IsSuccess);
        Assert.Equal(AuthStatus.Authenticated, ok.Value.Status);
        Assert.NotNull(ok.Value.Tokens);
        Assert.NotEmpty(ok.Value.Tokens!.AccessToken);
        Assert.NotEmpty(ok.Value.Tokens.RefreshToken);

        var pendingFail = await auth.SignInAsync("pending@cohesio.io", "Str0ng!PlatformPass1", null, null);
        Assert.True(pendingFail.IsFailure);
        Assert.Equal(IamAuthErrorCodes.InvalidCredentials.Value, pendingFail.Error.Code);

        var wrongPassword = await auth.SignInAsync("active@cohesio.io", "Wrong!Password123", null, null);
        Assert.True(wrongPassword.IsFailure);
        Assert.Equal(IamAuthErrorCodes.InvalidCredentials.Value, wrongPassword.Error.Code);
    }

    [Fact]
    public async Task Refresh_rotates_token_and_replay_attack_revokes_entire_token_family()
    {
        var (provider, clock, _) = BuildHost();
        using var scope = provider.CreateScope();

        await SeedOperatorAsync(scope, clock.UtcNow, "rotate@cohesio.io", "Str0ng!PlatformPass1", activate: true);
        var auth = scope.ServiceProvider.GetRequiredService<IPlatformAuthenticationService>();

        var signIn = await auth.SignInAsync("rotate@cohesio.io", "Str0ng!PlatformPass1", "Agent1", "10.0.0.1");
        var firstRefresh = signIn.Value.Tokens!.RefreshToken;

        var rotated = await auth.RefreshSessionAsync(firstRefresh, "Agent1", "10.0.0.1");
        Assert.True(rotated.IsSuccess);
        var secondRefresh = rotated.Value.RefreshToken;
        Assert.NotEqual(firstRefresh, secondRefresh);

        // Replay the already-rotated first refresh token -> must detect replay, revoke the whole family,
        // push instant Redis revocation, and dispatch a SecurityAlert!
        var replay = await auth.RefreshSessionAsync(firstRefresh, "Attacker", "192.0.2.99");
        Assert.True(replay.IsFailure);
        Assert.Equal(IamAuthErrorCodes.RefreshTokenReplayDetected.Value, replay.Error.Code);

        // Even the newer second refresh token from the same compromised family MUST now be rejected!
        var compromisedFollowUp = await auth.RefreshSessionAsync(secondRefresh, "Agent1", "10.0.0.1");
        Assert.True(compromisedFollowUp.IsFailure);
        Assert.Equal(IamAuthErrorCodes.RefreshTokenInvalid.Value, compromisedFollowUp.Error.Code);
    }

    [Fact]
    public async Task Replay_attack_dispatches_security_alert_and_eviction_caps_concurrent_sessions()
    {
        var (provider, clock, dispatcher) = BuildHost();
        using var scope = provider.CreateScope();

        var (_, platformOperator) = await SeedOperatorAsync(scope, clock.UtcNow, "cap@cohesio.io", "Str0ng!PlatformPass1");
        var auth = scope.ServiceProvider.GetRequiredService<IPlatformAuthenticationService>();
        var revocationStore = scope.ServiceProvider.GetRequiredService<ITokenRevocationStore>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformIamDbContext>();

        // Create 6 sessions (default MaxConcurrentSessions = 5) -> oldest session must be evicted in DB & Redis
        string? oldestRefresh = null;
        for (var i = 0; i < 6; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(10));
            var res = await auth.SignInAsync("cap@cohesio.io", "Str0ng!PlatformPass1", $"Device-{i}", "10.0.0.1");
            Assert.True(res.IsSuccess);
            if (i == 0)
                oldestRefresh = res.Value.Tokens!.RefreshToken;
        }

        var sessions = await db.AuthSessions
            .Where(s => s.PlatformOperatorId == platformOperator.Id.Value)
            .OrderBy(s => s.IssuedAtUtc)
            .ToListAsync();

        Assert.Equal(6, sessions.Count);
        Assert.NotNull(sessions[0].RevokedAtUtc);
        Assert.Equal(5, sessions.Count(s => s.RevokedAtUtc == null));
        Assert.True(await revocationStore.IsTokenRevokedAsync(
            IdentityContext.Platform,
            sessions[0].Id,
            platformOperator.Id.Value,
            sessions[0].IssuedAtUtc));

        // Oldest evicted refresh token cannot be used
        var evictedRefresh = await auth.RefreshSessionAsync(oldestRefresh!, "Device-0", "10.0.0.1");
        Assert.True(evictedRefresh.IsFailure);

        // Rotate newest session and replay -> SecurityAlert dispatched
        var newestSignIn = await auth.SignInAsync("cap@cohesio.io", "Str0ng!PlatformPass1", "ReplayDevice", "10.0.0.2");
        var r1 = newestSignIn.Value.Tokens!.RefreshToken;
        var r2 = await auth.RefreshSessionAsync(r1, "ReplayDevice", "10.0.0.2");
        Assert.True(r2.IsSuccess);

        var replay = await auth.RefreshSessionAsync(r1, "Attacker", "198.51.100.7");
        Assert.True(replay.IsFailure);
        Assert.Contains(dispatcher.Messages, m => m.Type == AuthNotificationType.SecurityAlert);
    }

    [Fact]
    public async Task ProvisionOperator_creates_identity_and_domain_operator_ready_for_signin()
    {
        var (provider, _, dispatcher) = BuildHost();
        using var scope = provider.CreateScope();

        var auth = scope.ServiceProvider.GetRequiredService<IPlatformAuthenticationService>();
        var adminActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

        var provisioned = await auth.ProvisionOperatorAsync(
            "new.ops@cohesio.io",
            "New Ops",
            "Provisioned!Pass2026",
            activateImmediately: true,
            adminActor);

        Assert.True(provisioned.IsSuccess);
        Assert.Single(dispatcher.Messages);
        Assert.Equal(AuthNotificationType.EmailVerification, dispatcher.Messages[0].Type);

        var preVerify = await auth.SignInAsync("new.ops@cohesio.io", "Provisioned!Pass2026", "Scalar", "127.0.0.1");
        Assert.True(preVerify.IsFailure);
        Assert.Equal(IamAuthErrorCodes.EmailNotVerified.Value, preVerify.Error.Code);

        var verify = await auth.VerifyEmailAsync("new.ops@cohesio.io", dispatcher.Messages[0].Token!);
        Assert.True(verify.IsSuccess);

        var signIn = await auth.SignInAsync("new.ops@cohesio.io", "Provisioned!Pass2026", "Scalar", "127.0.0.1");
        Assert.True(signIn.IsSuccess);
        Assert.Equal(provisioned.Value, signIn.Value.ActorId);
    }

    [Fact]
    public async Task Mfa_enrollment_triggers_challenge_on_signin_and_verifies_with_recovery_code()
    {
        var (provider, clock, _) = BuildHost();
        using var scope = provider.CreateScope();

        var (user, platformOperator) = await SeedOperatorAsync(scope, clock.UtcNow, "mfa@cohesio.io", "Str0ng!PlatformPass1");
        var auth = scope.ServiceProvider.GetRequiredService<IPlatformAuthenticationService>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<PlatformIdentityUser>>();

        var enroll = await auth.BeginMfaEnrollmentAsync(platformOperator.Id.Value);
        Assert.True(enroll.IsSuccess);
        Assert.StartsWith("otpauth://totp/", enroll.Value.AuthenticatorUri);

        var totpCode = ComputeTotpCode(enroll.Value.SharedKey);
        var confirm = await auth.ConfirmMfaEnrollmentAsync(platformOperator.Id.Value, totpCode);
        Assert.True(confirm.IsSuccess);
        Assert.NotEmpty(confirm.Value.RecoveryCodes);

        var signIn = await auth.SignInAsync("mfa@cohesio.io", "Str0ng!PlatformPass1", "Browser", "127.0.0.1");
        Assert.True(signIn.IsSuccess);
        Assert.Equal(AuthStatus.MfaRequired, signIn.Value.Status);
        Assert.NotNull(signIn.Value.MfaChallengeId);
        Assert.Null(signIn.Value.Tokens);

        var recoveryCode = confirm.Value.RecoveryCodes.First();
        var verified = await auth.VerifyMfaAsync(signIn.Value.MfaChallengeId!, recoveryCode, isRecoveryCode: true, "Browser", "127.0.0.1");
        Assert.True(verified.IsSuccess);
        Assert.Equal(AuthStatus.Authenticated, verified.Value.Status);
        Assert.Equal(AuthAssuranceLevel.Aal2, verified.Value.Assurance);
        Assert.NotNull(verified.Value.Tokens);
    }

    [Fact]
    public async Task Forgot_and_reset_password_uses_hashed_single_use_short_lived_tokens_and_revokes_sessions()
    {
        var (provider, clock, dispatcher) = BuildHost();
        using var scope = provider.CreateScope();

        await SeedOperatorAsync(scope, clock.UtcNow, "reset@cohesio.io", "Str0ng!PlatformPass1");
        var auth = scope.ServiceProvider.GetRequiredService<IPlatformAuthenticationService>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformIamDbContext>();

        var signIn = await auth.SignInAsync("reset@cohesio.io", "Str0ng!PlatformPass1", null, null);
        var activeRefresh = signIn.Value.Tokens!.RefreshToken;

        // Non-existent email still returns success (anti-enumeration)
        var missingResult = await auth.ForgotPasswordAsync("nobody@cohesio.io");
        Assert.True(missingResult.IsSuccess);
        Assert.Empty(dispatcher.Messages);

        // Request first reset token, then request a second one -> first must be revoked
        Assert.True((await auth.ForgotPasswordAsync("reset@cohesio.io")).IsSuccess);
        var firstToken = dispatcher.Messages[0].Token!;

        Assert.True((await auth.ForgotPasswordAsync("reset@cohesio.io")).IsSuccess);
        var secondToken = dispatcher.Messages[1].Token!;
        Assert.NotEqual(firstToken, secondToken);

        // Raw token must never be persisted in DB (only SHA-256 hash)
        var storedHashes = await db.PasswordResetTokens.Select(x => x.TokenHash).ToListAsync();
        Assert.DoesNotContain(firstToken, storedHashes);
        Assert.DoesNotContain(secondToken, storedHashes);

        // Superseded first token is rejected
        var supersededReset = await auth.ResetPasswordAsync(firstToken, "BrandNew!Pass2026");
        Assert.True(supersededReset.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ResetTokenInvalid.Value, supersededReset.Error.Code);

        // Second token succeeds without passing email
        var resetResult = await auth.ResetPasswordAsync(secondToken, "BrandNew!Pass2026");
        Assert.True(resetResult.IsSuccess);

        // Replaying the consumed second token fails (strict single-use)
        var replayReset = await auth.ResetPasswordAsync(secondToken, "Another!Pass2026");
        Assert.True(replayReset.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ResetTokenInvalid.Value, replayReset.Error.Code);

        // Prior refresh token must be revoked after password reset
        var staleRefresh = await auth.RefreshSessionAsync(activeRefresh, null, null);
        Assert.True(staleRefresh.IsFailure);

        // New password works
        var signInNew = await auth.SignInAsync("reset@cohesio.io", "BrandNew!Pass2026", null, null);
        Assert.True(signInNew.IsSuccess);

        // Expiration check driven by IClock (15 min default TTL)
        Assert.True((await auth.ForgotPasswordAsync("reset@cohesio.io")).IsSuccess);
        var expiringToken = dispatcher.Messages[2].Token!;
        clock.Advance(TimeSpan.FromMinutes(16));

        var expiredReset = await auth.ResetPasswordAsync(expiringToken, "Expired!Pass2026");
        Assert.True(expiredReset.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ResetTokenInvalid.Value, expiredReset.Error.Code);
    }

    private static string ComputeTotpCode(string formattedBase32Key)
    {
        var keyBytes = DecodeBase32(formattedBase32Key);
        var timestep = (ulong)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var counterBytes = BitConverter.GetBytes(timestep);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        using var hmac = new HMACSHA1(keyBytes);
        var hash = hmac.ComputeHash(counterBytes);
        var offset = hash[^1] & 0x0F;
        var binaryCode =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        return (binaryCode % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] DecodeBase32(string base32)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var cleaned = base32.Replace(" ", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();
        var output = new byte[cleaned.Length * 5 / 8];
        int buffer = 0, bitsLeft = 0, index = 0;

        foreach (var c in cleaned)
        {
            var value = alphabet.IndexOf(c);
            if (value < 0)
                continue;

            buffer = (buffer << 5) | value;
            bitsLeft += 5;

            if (bitsLeft >= 8)
            {
                output[index++] = (byte)((buffer >> (bitsLeft - 8)) & 0xFF);
                bitsLeft -= 8;
            }
        }

        return output;
    }
}
