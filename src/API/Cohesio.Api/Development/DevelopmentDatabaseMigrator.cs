using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.Catalog.Infrastructure.Persistence;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Cohesio.Learning.Infrastructure.Persistence;
using Cohesio.Offerings.Infrastructure.Persistence;
using Cohesio.People.Infrastructure.Persistence;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.Api.Development;

/// <summary>
/// Development-only startup wrapper that automatically applies pending EF Core PostgreSQL migrations
/// across all 9 isolated module <see cref="DbContext"/>s (4 Control Plane + 5 Academy Data Plane)
/// before seeders run. Never invoked outside the <c>Development</c> environment.
/// </summary>
public sealed class DevelopmentDatabaseMigrator
{
    private const int MaxAttempts = 5;

    /// <summary>Applies all pending EF Core migrations when <see cref="DevelopmentSeedOptions.AutoMigrate"/> is enabled.</summary>
    public static async Task ApplyMigrationsAsync(
        IServiceProvider rootServices,
        CancellationToken cancellationToken = default)
    {
        using var scope = rootServices.CreateScope();
        var services = scope.ServiceProvider;
        var options = services.GetRequiredService<IOptions<DevelopmentSeedOptions>>().Value;
        var logger = services.GetRequiredService<ILogger<DevelopmentDatabaseMigrator>>();

        if (!options.AutoMigrate)
            return;

        // Control Plane DbContexts (cohesio_control_plane)
        await MigrateContextAsync<PlatformIamDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<TenantIamDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<TenancyDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<BillingDbContext>(services, logger, cancellationToken);

        // Academy Data Plane DbContexts (cohesio_academy_dev)
        await MigrateContextAsync<AcademyIamDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<PeopleDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<CatalogDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<OfferingsDbContext>(services, logger, cancellationToken);
        await MigrateContextAsync<LearningDbContext>(services, logger, cancellationToken);
    }

    private static async Task MigrateContextAsync<TContext>(
        IServiceProvider services,
        ILogger logger,
        CancellationToken cancellationToken)
        where TContext : DbContext
    {
        var contextName = typeof(TContext).Name;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var dbContext = services.GetRequiredService<TContext>();
                var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

                if (pending.Count == 0)
                {
                    logger.LogInformation("{DbContext} is up to date (0 pending migrations).", contextName);
                    return;
                }

                logger.LogInformation(
                    "Applying {Count} pending migration(s) for {DbContext}: {Migrations}",
                    pending.Count,
                    contextName,
                    string.Join(", ", pending));

                await dbContext.Database.MigrateAsync(cancellationToken);

                logger.LogInformation("Successfully applied migrations for {DbContext}.", contextName);
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && ex is not OperationCanceledException)
            {
                var delaySeconds = attempt * 2;
                logger.LogWarning(
                    ex,
                    "Migration attempt {Attempt}/{MaxAttempts} for {DbContext} failed; retrying in {DelaySeconds}s.",
                    attempt,
                    MaxAttempts,
                    contextName,
                    delaySeconds);

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(
                    ex,
                    "Failed to auto-apply migrations for {DbContext} after {MaxAttempts} attempts.",
                    contextName,
                    MaxAttempts);
                return;
            }
        }
    }
}
