using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Infrastructure.Persistence;
using Cohesio.Catalog.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Catalog.Infrastructure;

/// <summary>Registers EF Core persistence, repositories, UoW, Outbox/Inbox, and cross-module contracts for Catalog &amp; Curriculum.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Catalog Infrastructure services routed per-request via <see cref="IAcademyDatabaseResolver"/>.</summary>
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<CatalogDbContext>((sp, options) =>
        {
            var resolver = sp.GetRequiredService<IAcademyDatabaseResolver>();
            var connectionString = resolver.GetRequiredConnectionString();

            options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", CatalogDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
        services.AddScoped<ICatalogVersionReader, CatalogVersionReader>();
        services.AddOutboxAndInbox<CatalogDbContext>();
        return services;
    }
}
