using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// Redis-backed implementation of <see cref="ICacheService"/> wrapping <see cref="IDistributedCache"/>
/// with <see cref="JsonSerializer"/> and resilient fail-open error handling so transient cache outages
/// never disrupt authoritative database workflows.
/// </summary>
public sealed class RedisCacheService(
    IDistributedCache distributedCache,
    ILogger<RedisCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            var payload = await distributedCache.GetStringAsync(key, cancellationToken);
            if (string.IsNullOrEmpty(payload))
                return default;

            return JsonSerializer.Deserialize<T>(payload, SerializerOptions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache read failed for key {CacheKey}. Continuing without cache.", key);
            return default;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (value is null)
            return;

        try
        {
            var effectiveOptions = options ?? CacheEntryOptions.Default;
            var entryOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = effectiveOptions.AbsoluteExpirationRelativeToNow,
                SlidingExpiration = effectiveOptions.SlidingExpiration
            };

            var payload = JsonSerializer.Serialize(value, SerializerOptions);
            await distributedCache.SetStringAsync(key, payload, entryOptions, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache write failed for key {CacheKey}.", key);
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        try
        {
            await distributedCache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache removal failed for key {CacheKey}.", key);
        }
    }

    /// <inheritdoc />
    public async Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(factory);

        var cached = await GetAsync<T>(key, cancellationToken);
        if (cached is not null)
            return cached;

        var computed = await factory(cancellationToken);
        if (computed is not null)
            await SetAsync(key, computed, options, cancellationToken);

        return computed;
    }
}
