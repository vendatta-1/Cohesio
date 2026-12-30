using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// Long-running background worker that polls <typeparamref name="TContext"/>'s Outbox table and delegates
/// batch execution to <see cref="OutboxProcessorService{TContext}"/>.
/// </summary>
public sealed class OutboxBackgroundWorker<TContext>(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxDispatchOptions> options,
    ILogger<OutboxBackgroundWorker<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollDelay = TimeSpan.FromSeconds(Math.Max(1, options.Value.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessorService<TContext>>();
                var processedCount = await processor.ProcessBatchAsync(stoppingToken);

                if (processedCount > 0)
                    continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Outbox worker for {DbContext} encountered an error while polling; retrying after delay.",
                    typeof(TContext).Name);
            }

            try
            {
                await Task.Delay(pollDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
