using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.Learning.Infrastructure;

/// <summary>Registers EF Core persistence, repositories, UoW, and Outbox/Inbox for Learning &amp; Enrollment.</summary>
public static class DependencyInjection
{
    /// <summary>Adds Learning Infrastructure services routed per-request via <see cref="IAcademyDatabaseResolver"/>.</summary>
    public static IServiceCollection AddLearningInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<LearningDbContext>((sp, options) =>
        {
            var resolver = sp.GetRequiredService<IAcademyDatabaseResolver>();
            var connectionString = resolver.GetRequiredConnectionString();

            options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", LearningDbContext.Schema))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddScoped<ILearningRepository, LearningRepository>();
        services.AddScoped<ILearningUnitOfWork, LearningUnitOfWork>();
        services.AddOutboxAndInbox<LearningDbContext>();
        return services;
    }
}
