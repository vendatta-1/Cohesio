using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// End-to-end tests for <see cref="TenantAuthenticationService"/> verifying active Tenant membership binding,
/// authorized Tenant switching on refresh, and Google/GitHub immutable subject matching rules.
/// </summary>
public sealed class TenantAuthenticationServiceTests
{
    private static (ServiceProvider Provider, MutableTestClock Clock) BuildHost()
    {
        var clock = new MutableTestClock(DateTimeOffset.UtcNow);
        var dbName = $"tenant-auth-{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<IAuthNotificationDispatcher, CapturingAuthNotificationDispatcher>();

        services.AddDbContext<TenantIamDbContext>(options =>
            options.UseInMemoryDatabase(dbName));

        services.AddIdentityCore<TenantIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
            })
            .AddEntityFrameworkStores<TenantIamDbContext>()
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
        services.AddScoped<ITenantAccountRepository, TenantAccountRepository>();
        services.AddScoped<ITenantMembershipRepository, TenantMembershipRepository>();
        services.AddScoped<ITenantAuthenticationService, TenantAuthenticationService>();

        return (services.BuildServiceProvider(), clock);
    }

    [Fact]
    public async Task SignIn_binds_active_tenant_membership_and_refresh_enforces_tenant_membership_on_switch()
    {
        var (provider, clock) = BuildHost();
        using var scope = provider.CreateScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<TenantIdentityUser>>();
        var db = scope.ServiceProvider.GetRequiredService<TenantIamDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<ITenantAuthenticationService>();

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var unauthorizedTenant = Guid.NewGuid();

        var user = new TenantIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = "admin@tenant.io",
            Email = "admin@tenant.io",
            EmailConfirmed = true
        };
        Assert.True((await userManager.CreateAsync(user, "TenantPass!2026")).Succeeded);

        var platformActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);
        var account = TenantAccount.Create(TenantAccountId.New(), new TenantIdentityUserId(user.Id), "Tenant Admin", "admin@tenant.io", clock.UtcNow, platformActor);
        account.Activate(clock.UtcNow, platformActor);

        var membershipA = TenantMembership.Create(TenantMembershipId.New(), account.Id, tenantA, clock.UtcNow, platformActor);
        membershipA.Activate(clock.UtcNow, platformActor);

        var membershipB = TenantMembership.Create(TenantMembershipId.New(), account.Id, tenantB, clock.UtcNow, platformActor);
        membershipB.Activate(clock.UtcNow, platformActor);

        db.Accounts.Add(account);
        db.Memberships.AddRange(membershipA, membershipB);
        await db.SaveChangesAsync();

        var signIn = await auth.SignInAsync("admin@tenant.io", "TenantPass!2026", tenantA, null, null);
        Assert.True(signIn.IsSuccess);
        Assert.Equal(tenantA, signIn.Value.ContextId);

        // Switching to unauthorizedTenant must be rejected
        var deniedSwitch = await auth.RefreshSessionAsync(signIn.Value.Tokens!.RefreshToken, unauthorizedTenant, null, null);
        Assert.True(deniedSwitch.IsFailure);
        Assert.Equal(IamAuthErrorCodes.MembershipRequired.Value, deniedSwitch.Error.Code);

        // Switching to tenantB (where active membership exists) succeeds
        var allowedSwitch = await auth.RefreshSessionAsync(signIn.Value.Tokens.RefreshToken, tenantB, null, null);
        Assert.True(allowedSwitch.IsSuccess);
    }

    [Fact]
    public async Task External_login_requires_verified_email_and_matches_immutable_provider_subject()
    {
        var (provider, clock) = BuildHost();
        using var scope = provider.CreateScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<TenantIdentityUser>>();
        var db = scope.ServiceProvider.GetRequiredService<TenantIamDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<ITenantAuthenticationService>();

        var tenantId = Guid.NewGuid();
        var user = new TenantIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = "ext@tenant.io",
            Email = "ext@tenant.io",
            EmailConfirmed = true
        };
        Assert.True((await userManager.CreateAsync(user, "TenantPass!2026")).Succeeded);

        var platformActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);
        var account = TenantAccount.Create(TenantAccountId.New(), new TenantIdentityUserId(user.Id), "Ext Admin", "ext@tenant.io", clock.UtcNow, platformActor);
        account.Activate(clock.UtcNow, platformActor);
        var membership = TenantMembership.Create(TenantMembershipId.New(), account.Id, tenantId, clock.UtcNow, platformActor);
        membership.Activate(clock.UtcNow, platformActor);

        db.Accounts.Add(account);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        var unverified = new ExternalIdentityClaimsDto(ExternalAuthProvider.Google, "google-sub-123", "ext@tenant.io", EmailVerified: false, "Ext Admin");
        var unverifiedLink = await auth.LinkExternalLoginAsync(account.Id.Value, unverified);
        Assert.True(unverifiedLink.IsFailure);
        Assert.Equal(IamAuthErrorCodes.ExternalEmailUnverified.Value, unverifiedLink.Error.Code);

        var verified = unverified with { EmailVerified = true };
        var link = await auth.LinkExternalLoginAsync(account.Id.Value, verified);
        Assert.True(link.IsSuccess);

        var extSignIn = await auth.SignInWithExternalProviderAsync(verified, tenantId, null, null);
        Assert.True(extSignIn.IsSuccess);
        Assert.Equal(account.Id.Value, extSignIn.Value.ActorId);
        Assert.Equal(tenantId, extSignIn.Value.ContextId);
    }

    [Fact]
    public async Task ProvisionAccount_creates_identity_domain_account_and_initial_membership_for_signin()
    {
        var (provider, _) = BuildHost();
        using var scope = provider.CreateScope();

        var dispatcher = (CapturingAuthNotificationDispatcher)scope.ServiceProvider.GetRequiredService<IAuthNotificationDispatcher>();
        var auth = scope.ServiceProvider.GetRequiredService<ITenantAuthenticationService>();
        var tenantId = Guid.NewGuid();
        var platformActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

        var provisioned = await auth.ProvisionAccountAsync(
            "owner@acme.io",
            "Acme Owner",
            "TenantProv!2026",
            initialTenantId: tenantId,
            activateImmediately: true,
            platformActor);

        Assert.True(provisioned.IsSuccess);
        Assert.Single(dispatcher.Messages);
        Assert.Equal(AuthNotificationType.EmailVerification, dispatcher.Messages[0].Type);

        var preVerify = await auth.SignInAsync("owner@acme.io", "TenantProv!2026", tenantId, "Browser", "127.0.0.1");
        Assert.True(preVerify.IsFailure);
        Assert.Equal(IamAuthErrorCodes.EmailNotVerified.Value, preVerify.Error.Code);

        var verify = await auth.VerifyEmailAsync("owner@acme.io", dispatcher.Messages[0].Token!);
        Assert.True(verify.IsSuccess);

        var signIn = await auth.SignInAsync("owner@acme.io", "TenantProv!2026", tenantId, "Browser", "127.0.0.1");
        Assert.True(signIn.IsSuccess);
        Assert.Equal(provisioned.Value, signIn.Value.ActorId);
        Assert.Equal(tenantId, signIn.Value.ContextId);
    }
}
