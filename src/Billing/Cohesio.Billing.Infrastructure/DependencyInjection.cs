using System;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.Billing.Infrastructure.Services;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Billing.Infrastructure;

/// <summary>Registers Billing Infrastructure DbContext, repositories, UoW, Outbox/Inbox, and entitlement checker.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBillingInfrastructure(
        this IServiceCollection services,
        string controlPlaneConnectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(controlPlaneConnectionString);

        services.AddDbContext<BillingDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                    controlPlaneConnectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IBillingUnitOfWork, BillingUnitOfWork>();
        services.AddScoped<ITenantEntitlementChecker, TenantEntitlementChecker>();
        services.AddOutboxAndInbox<BillingDbContext>();

        return services;
    }
}
