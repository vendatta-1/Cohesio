using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Cohesio.Tenancy.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Tenancy.Infrastructure;

/// <summary>Registers Tenancy Infrastructure persistence, repositories, UoW, Outbox/Inbox, and Branch validation.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddTenancyInfrastructure(
        this IServiceCollection services,
        string controlPlaneConnectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(controlPlaneConnectionString);

        services.AddDbContext<TenancyDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                    controlPlaneConnectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", TenancyDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddScoped<ITenancyRepository, TenancyRepository>();
        services.AddScoped<ITenancyUnitOfWork, TenancyUnitOfWork>();
        services.AddScoped<IAcademyBranchValidator, TenancyAcademyBranchValidator>();
        services.AddScoped<IAcademyTenantLookup, TenancyAcademyTenantLookup>();
        services.AddOutboxAndInbox<TenancyDbContext>();

        return services;
    }
}
