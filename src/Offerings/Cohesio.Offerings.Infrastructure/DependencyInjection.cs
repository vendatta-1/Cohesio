using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Infrastructure.Persistence;
using Cohesio.Offerings.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Offerings.Infrastructure;

/// <summary>Registers EF Core persistence, repositories, UoW, Outbox/Inbox, and cross-module contracts for Course Offerings.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Offerings Infrastructure services routed per-request via <see cref="IAcademyDatabaseResolver"/>.</summary>
    public static IServiceCollection AddOfferingsInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<OfferingsDbContext>((sp, options) =>
        {
            var resolver = sp.GetRequiredService<IAcademyDatabaseResolver>();
            var connectionString = resolver.GetRequiredConnectionString();

            options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", OfferingsDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddScoped<IOfferingsRepository, OfferingsRepository>();
        services.AddScoped<IOfferingsUnitOfWork, OfferingsUnitOfWork>();
        services.AddScoped<IOfferingCohortReader, OfferingCohortReader>();
        services.AddOutboxAndInbox<OfferingsDbContext>();
        return services;
    }
}
