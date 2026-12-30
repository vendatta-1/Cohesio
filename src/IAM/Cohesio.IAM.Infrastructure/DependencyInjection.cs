using System;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Authorization;
using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;
using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Cohesio.IAM.Infrastructure;

/// <summary>
/// Dependency-injection registrations for all three IAM Infrastructure persistence and authentication boundaries:
/// Platform IAM (Control Plane), Tenant IAM (Control Plane), and Academy IAM (per-Academy Data Plane).
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers Platform IAM DbContext, isolated Platform ASP.NET Core Identity store, Unit of Work,
    /// repositories, and <see cref="IPlatformAuthenticationService"/> against the Control Plane database.
    /// </summary>
    public static IServiceCollection AddPlatformIamInfrastructure(
        this IServiceCollection services,
        string controlPlaneConnectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(controlPlaneConnectionString);

        services.AddDbContext<PlatformIamDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                    controlPlaneConnectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", PlatformIamDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddIdentityCore<PlatformIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<PlatformIamDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IPlatformIamUnitOfWork, PlatformIamUnitOfWork>();
        services.AddScoped<IPlatformOperatorRepository, PlatformOperatorRepository>();
        services.AddScoped<IPlatformPermissionRepository, PlatformPermissionRepository>();
        services.AddScoped<IPlatformRoleRepository, PlatformRoleRepository>();
        services.AddScoped<IPlatformRoleAssignmentRepository, PlatformRoleAssignmentRepository>();
        services.AddScoped<IPlatformAuthorizationDelegationRepository, PlatformAuthorizationDelegationRepository>();
        services.AddScoped<IPlatformAuthenticationService, PlatformAuthenticationService>();
        services.AddKeyedIdempotencyStore<PlatformIamDbContext>(IdempotencyScope.Platform);
        services.AddOutboxAndInbox<PlatformIamDbContext>();

        return services;
    }

    /// <summary>
    /// Registers Tenant IAM DbContext, isolated Tenant ASP.NET Core Identity store, Unit of Work,
    /// repositories, and <see cref="ITenantAuthenticationService"/> against the Control Plane database.
    /// </summary>
    public static IServiceCollection AddTenantIamInfrastructure(
        this IServiceCollection services,
        string controlPlaneConnectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(controlPlaneConnectionString);

        services.AddDbContext<TenantIamDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                    controlPlaneConnectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", TenantIamDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddIdentityCore<TenantIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<TenantIamDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<ITenantIamUnitOfWork, TenantIamUnitOfWork>();
        services.AddScoped<ITenantAccountRepository, TenantAccountRepository>();
        services.AddScoped<ITenantMembershipRepository, TenantMembershipRepository>();
        services.AddScoped<ITenantPermissionRepository, TenantPermissionRepository>();
        services.AddScoped<ITenantRoleRepository, TenantRoleRepository>();
        services.AddScoped<ITenantRoleAssignmentRepository, TenantRoleAssignmentRepository>();
        services.AddScoped<ITenantAuthorizationDelegationRepository, TenantAuthorizationDelegationRepository>();
        services.AddScoped<ITenantAuthenticationService, TenantAuthenticationService>();
        services.AddKeyedIdempotencyStore<TenantIamDbContext>(IdempotencyScope.Tenant);
        services.AddOutboxAndInbox<TenantIamDbContext>();

        return services;
    }

    /// <summary>
    /// Registers Academy IAM DbContext, isolated Academy ASP.NET Core Identity store, Unit of Work,
    /// repositories, and <see cref="IAcademyAuthenticationService"/> using the request-scoped
    /// <see cref="IAcademyConnectionStringProvider"/> so every Academy connects only to its own isolated database.
    /// </summary>
    public static IServiceCollection AddAcademyIamInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<AcademyIamDbContext>((sp, options) =>
        {
            var connectionProvider = sp.GetRequiredService<IAcademyConnectionStringProvider>();
            var connectionString = connectionProvider.GetRequiredConnectionString();

            options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", AcademyIamDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddIdentityCore<AcademyIdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AcademyIamDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IAcademyIamUnitOfWork, AcademyIamUnitOfWork>();
        services.AddScoped<IAcademyAccountRepository, AcademyAccountRepository>();
        services.AddScoped<IAcademyMembershipRepository, AcademyMembershipRepository>();
        services.AddScoped<IAcademyPermissionRepository, AcademyPermissionRepository>();
        services.AddScoped<IAcademyRoleRepository, AcademyRoleRepository>();
        services.AddScoped<IAcademyRoleAssignmentRepository, AcademyRoleAssignmentRepository>();
        services.AddScoped<IAcademyAuthorizationDelegationRepository, AcademyAuthorizationDelegationRepository>();
        services.AddScoped<IAcademyAuthenticationService, AcademyAuthenticationService>();
        services.AddKeyedIdempotencyStore<AcademyIamDbContext>(IdempotencyScope.Academy);
        services.AddOutboxAndInbox<AcademyIamDbContext>();

        return services;
    }

    /// <summary>
    /// Registers the three strictly separated JWT Bearer authentication schemes
    /// (<see cref="IamAuthenticationSchemes.PlatformBearer"/>, <see cref="IamAuthenticationSchemes.TenantBearer"/>,
    /// and <see cref="IamAuthenticationSchemes.AcademyBearer"/>), context-bound ASP.NET Core authorization policies,
    /// <see cref="IJwtTokenService"/>, and the default <see cref="IAuthNotificationDispatcher"/>.
    /// </summary>
    public static IServiceCollection AddIamAuthentication(
        this IServiceCollection services,
        Action<IamJwtOptions> configureOptions,
        Action<ExternalAuthOptions>? configureExternalAuth = null,
        Action<AuthEmailOptions>? configureAuthEmail = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureOptions);

        var jwtOptions = new IamJwtOptions();
        configureOptions(jwtOptions);

        services.Configure(configureOptions);
        if (configureExternalAuth is not null)
            services.Configure(configureExternalAuth);
        if (configureAuthEmail is not null)
            services.Configure(configureAuthEmail);

        services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromMinutes(30);
        });
        services.AddHttpClient(ExternalIdentityVerifier.GitHubHttpClientName);
        services.AddHttpClient(ExternalIdentityVerifier.GoogleOidcHttpClientName);
        services.TryAddSingleton<IJwtTokenService, JwtTokenService>();
        services.TryAddScoped<AuthEmailTemplateRenderer>();
        services.AddScoped<IOutboxMessageProcessor, AuthNotificationOutboxProcessor>();
        services.TryAddScoped<IAuthNotificationDispatcher, OutboxAuthNotificationDispatcher>();
        services.TryAddScoped<IExternalIdentityVerifier, ExternalIdentityVerifier>();
        services.TryAddSingleton<ITokenRevocationStore>(sp =>
        {
            var cache = sp.GetService<ICacheService>();
            return cache is not null
                ? new RedisTokenRevocationStore(cache)
                : new NullTokenRevocationStore();
        });
        services.AddSingleton<IAuthorizationPolicyProvider, IamPermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, IamPermissionAuthorizationHandler>();

        services.AddRateLimiter(rateLimiterOptions =>
        {
            rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            rateLimiterOptions.AddPolicy(IamRateLimitPolicies.PublicAuth, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            rateLimiterOptions.AddPolicy(IamRateLimitPolicies.PasswordRecovery, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(5),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });

        services.AddAuthentication()
            .AddJwtBearer(IamAuthenticationSchemes.PlatformBearer, options => ConfigureJwtBearer(options, jwtOptions.Platform, IdentityContext.Platform))
            .AddJwtBearer(IamAuthenticationSchemes.TenantBearer, options => ConfigureJwtBearer(options, jwtOptions.Tenant, IdentityContext.Tenant))
            .AddJwtBearer(IamAuthenticationSchemes.AcademyBearer, options => ConfigureJwtBearer(options, jwtOptions.Academy, IdentityContext.Academy));

        services.AddAuthorizationBuilder()
            .AddPolicy(IamAuthorizationPolicies.PlatformAuthenticated, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.PlatformBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(ActorClaimTypes.IdentityContext, IdentityContext.Platform.ToString());
            })
            .AddPolicy(IamAuthorizationPolicies.PlatformAal2, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.PlatformBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(ActorClaimTypes.IdentityContext, IdentityContext.Platform.ToString());
                policy.RequireClaim("amr", "mfa");
            })
            .AddPolicy(IamAuthorizationPolicies.TenantAuthenticated, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.TenantBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(ActorClaimTypes.IdentityContext, IdentityContext.Tenant.ToString());
            })
            .AddPolicy(IamAuthorizationPolicies.TenantAal2, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.TenantBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(ActorClaimTypes.IdentityContext, IdentityContext.Tenant.ToString());
                policy.RequireClaim("amr", "mfa");
            })
            .AddPolicy(IamAuthorizationPolicies.ControlPlaneAuthenticated, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.PlatformBearer, IamAuthenticationSchemes.TenantBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(
                    ActorClaimTypes.IdentityContext,
                    IdentityContext.Platform.ToString(),
                    IdentityContext.Tenant.ToString());
            })
            .AddPolicy(IamAuthorizationPolicies.AcademyAuthenticated, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.AcademyBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(ActorClaimTypes.IdentityContext, IdentityContext.Academy.ToString());
            })
            .AddPolicy(IamAuthorizationPolicies.AcademyAal2, policy =>
            {
                policy.AddAuthenticationSchemes(IamAuthenticationSchemes.AcademyBearer);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(ActorClaimTypes.IdentityContext, IdentityContext.Academy.ToString());
                policy.RequireClaim("amr", "mfa");
            });

        return services;
    }

    private static void ConfigureJwtBearer(
        JwtBearerOptions options,
        IamContextJwtOptions contextOptions,
        IdentityContext expectedContext)
    {
        if (string.IsNullOrWhiteSpace(contextOptions.SigningKey) ||
            Encoding.UTF8.GetByteCount(contextOptions.SigningKey) < 32)
        {
            throw new InvalidOperationException("Each IAM JWT context must configure a signing key of at least 32 UTF-8 bytes.");
        }

        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = contextOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = contextOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(contextOptions.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var revocationStore = ctx.HttpContext.RequestServices.GetService<ITokenRevocationStore>();
                if (revocationStore is null || ctx.Principal is null)
                    return;

                var sidRaw = ctx.Principal.FindFirst("sid")?.Value;
                var actorIdRaw = ctx.Principal.FindFirst(ActorClaimTypes.ActorId)?.Value;
                var iatRaw = ctx.Principal.FindFirst(JwtRegisteredClaimNames.Iat)?.Value;

                Guid.TryParse(sidRaw, out var sessionId);
                Guid.TryParse(actorIdRaw, out var actorId);
                var issuedAtUtc = long.TryParse(iatRaw, out var unixIat)
                    ? DateTimeOffset.FromUnixTimeSeconds(unixIat)
                    : DateTimeOffset.MinValue;

                var isRevoked = await revocationStore.IsTokenRevokedAsync(
                    expectedContext,
                    sessionId,
                    actorId,
                    issuedAtUtc,
                    ctx.HttpContext.RequestAborted);

                if (isRevoked)
                    ctx.Fail("Access token has been revoked.");
            }
        };
    }
}
