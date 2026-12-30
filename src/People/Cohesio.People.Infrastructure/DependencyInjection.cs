using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Infrastructure.Persistence;
using Cohesio.People.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.People.Infrastructure;

/// <summary>Registers EF Core persistence, repositories, UoW, Outbox/Inbox, and cross-module contracts for People.</summary>
public static class DependencyInjection
{
    /// <summary>Adds People Infrastructure services routed per-request via <see cref="IAcademyDatabaseResolver"/>.</summary>
    public static IServiceCollection AddPeopleInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<PeopleDbContext>((sp, options) =>
        {
            var resolver = sp.GetRequiredService<IAcademyDatabaseResolver>();
            var connectionString = resolver.GetRequiredConnectionString();

            options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", PeopleDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddScoped<IPeopleRepository, PeopleRepository>();
        services.AddScoped<IPeopleUnitOfWork, PeopleUnitOfWork>();
        services.AddScoped<IPeopleInstructorChecker, PeopleInstructorChecker>();
        services.AddOutboxAndInbox<PeopleDbContext>();
        return services;
    }
}
