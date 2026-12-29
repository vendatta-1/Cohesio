using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Cohesio.Api.Health;

/// <summary>
/// Health check verifying live read/write connectivity against the configured Redis distributed cache.
/// </summary>
public sealed class RedisHealthCheck(IDistributedCache distributedCache) : IHealthCheck
{
    private const string ProbeKey = "health:probe";

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await distributedCache.SetStringAsync(
                ProbeKey,
                "ok",
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(10) },
                cancellationToken);

            var value = await distributedCache.GetStringAsync(ProbeKey, cancellationToken);
            return value == "ok"
                ? HealthCheckResult.Healthy("Redis distributed cache is reachable.")
                : HealthCheckResult.Degraded("Redis probe returned unexpected value.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Redis distributed cache check failed.", ex);
        }
    }
}
