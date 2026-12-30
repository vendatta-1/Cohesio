using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure.DomainEvents;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;
using Cohesio.IAM.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// End-to-end tests for <see cref="AcademyAuthenticationService"/> covering anti-enumeration student
/// self-registration, email verification activating account and membership, Academy-scoped login,
/// and password change revoking active sessions.
/// </summary>
public sealed class AcademyAuthenticationServiceTests
{
    private static (ServiceProvider Provider, MutableTestClock Clock, CapturingAuthNotificationDispatcher Dispatcher) BuildHost()
    {
        var clock = new MutableTestClock(DateTimeOffset.UtcNow);
        var dispatcher = new CapturingAuthNotificationDispatcher();
        var dbName = $"academy-auth-{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<IAuthNotificationDispatcher>(dispatcher);
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        services.AddDbContext<AcademyIamDbContext>(options =>
            options.UseInMemoryDatabase(dbName));

        services.AddIdentityCore<AcademyIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<AcademyIamDbContext>()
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
        services.AddScoped<IAcademyIamUnitOfWork, AcademyIamUnitOfWork>();
        services.AddScoped<IAcademyAccountRepository, AcademyAccountRepository>();
        services.AddScoped<IAcademyMembershipRepository, AcademyMembershipRepository>();
        services.AddScoped<IAcademyAuthenticationService, AcademyAuthenticationService>();

        return (services.BuildServiceProvider(), clock, dispatcher);
    }

    [Fact]
    public async Task Student_registration_email_verification_login_and_password_change_flow_works_end_to_end()
    {
        var (provider, _, dispatcher) = BuildHost();
        using var scope = provider.CreateScope();

        var academyId = Guid.NewGuid();
        var auth = scope.ServiceProvider.GetRequiredService<IAcademyAuthenticationService>();

        var reg1 = await auth.RegisterStudentAsync(academyId, "student@academy.edu", "StudentPass1", "Sara Student");
        Assert.True(reg1.IsSuccess);
        Assert.True(reg1.Value.RequiresEmailVerification);

        // Duplicate registration returns identical safe response (anti-enumeration)
        var regDuplicate = await auth.RegisterStudentAsync(academyId, "student@academy.edu", "StudentPass1", "Sara Student");
        Assert.True(regDuplicate.IsSuccess);
        Assert.Single(dispatcher.Messages);

        // Login BEFORE email verification must fail with EmailNotVerified
        var preVerifyLogin = await auth.LoginAsync(academyId, "student@academy.edu", "StudentPass1", null, null);
        Assert.True(preVerifyLogin.IsFailure);
        Assert.Equal(IamAuthErrorCodes.EmailNotVerified.Value, preVerifyLogin.Error.Code);

        // Verify email using dispatched single-use token
        var verificationToken = dispatcher.Messages[0].Token!;
        var verify = await auth.VerifyEmailAsync(academyId, "student@academy.edu", verificationToken);
        Assert.True(verify.IsSuccess);

        // Login AFTER email verification succeeds and binds AcademyId
        var login = await auth.LoginAsync(academyId, "student@academy.edu", "StudentPass1", "MobileApp", "10.1.1.5");
        Assert.True(login.IsSuccess);
        Assert.Equal(AuthStatus.Authenticated, login.Value.Status);
        Assert.Equal(academyId, login.Value.ContextId);
        Assert.NotNull(login.Value.ActorId);

        // Change password revokes prior refresh token
        var oldRefresh = login.Value.Tokens!.RefreshToken;
        var changePwd = await auth.ChangePasswordAsync(academyId, login.Value.ActorId!.Value, "StudentPass1", "NewStudentPass2");
        Assert.True(changePwd.IsSuccess);

        var staleRefresh = await auth.RefreshSessionAsync(academyId, oldRefresh, null, null);
        Assert.True(staleRefresh.IsFailure);

        var relogin = await auth.LoginAsync(academyId, "student@academy.edu", "NewStudentPass2", null, null);
        Assert.True(relogin.IsSuccess);
    }

    [Fact]
    public async Task ProvisionAccount_creates_active_academy_staff_account_ready_for_login()
    {
        var (provider, _, dispatcher) = BuildHost();
        using var scope = provider.CreateScope();

        var academyId = Guid.NewGuid();
        var auth = scope.ServiceProvider.GetRequiredService<IAcademyAuthenticationService>();
        var academyActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        var provisioned = await auth.ProvisionAccountAsync(
            academyId,
            "instructor@academy.edu",
            "Dr. Instructor",
            "Instructor123",
            activateImmediately: true,
            academyActor);

        Assert.True(provisioned.IsSuccess);
        Assert.Single(dispatcher.Messages);
        Assert.Equal(AuthNotificationType.EmailVerification, dispatcher.Messages[0].Type);

        var preVerify = await auth.LoginAsync(academyId, "instructor@academy.edu", "Instructor123", "Browser", "127.0.0.1");
        Assert.True(preVerify.IsFailure);
        Assert.Equal(IamAuthErrorCodes.EmailNotVerified.Value, preVerify.Error.Code);

        var verify = await auth.VerifyEmailAsync(academyId, "instructor@academy.edu", dispatcher.Messages[0].Token!);
        Assert.True(verify.IsSuccess);

        var login = await auth.LoginAsync(academyId, "instructor@academy.edu", "Instructor123", "Browser", "127.0.0.1");
        Assert.True(login.IsSuccess);
        Assert.Equal(provisioned.Value, login.Value.ActorId);
        Assert.Equal(academyId, login.Value.ContextId);
    }
}
