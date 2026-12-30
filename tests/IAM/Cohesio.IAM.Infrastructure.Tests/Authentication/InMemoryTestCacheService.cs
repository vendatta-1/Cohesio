using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// Thread-safe in-memory <see cref="ICacheService"/> test double used to verify
/// <c>RedisTokenRevocationStore</c> behavior deterministically without requiring a live Redis container.
/// </summary>
internal sealed class InMemoryTestCacheService : ICacheService
{
    private readonly ConcurrentDictionary<string, string> _store = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (!_store.TryGetValue(key, out var json))
            return Task.FromResult(default(T));

        return Task.FromResult(JsonSerializer.Deserialize<T>(json));
    }

    /// <inheritdoc />
    public Task SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        _store[key] = JsonSerializer.Serialize(value);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _store.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<T?> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T?>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetAsync<T>(key, cancellationToken);
        if (existing is not null)
            return existing;

        var created = await factory(cancellationToken);
        if (created is not null)
            await SetAsync(key, created, options, cancellationToken);

        return created;
    }
}
