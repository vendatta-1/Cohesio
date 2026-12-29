using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Caching;

/// <summary>
/// Distributed caching abstraction backed by Redis in production/development environments.
/// Dedicated strictly to transient read-caching; never used as durable persistence for sessions,
/// reset tokens, idempotency records, or messaging.
/// </summary>
public interface ICacheService
{
    /// <summary>Retrieves a cached value by its namespaced key, or <c>default</c> on cache miss.</summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>Stores a serializable value under <paramref name="key"/> with optional expiration settings.</summary>
    Task SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>Removes an entry from the distributed cache.</summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the cached value for <paramref name="key"/> if present; otherwise invokes <paramref name="factory"/>,
    /// caches non-null results, and returns the produced value.
    /// </summary>
    Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default);
}
