using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Cohesio.BuildingBlocks.Infrastructure.Tests.Caching;

/// <summary>
/// Verifies <see cref="RedisCacheService"/> serialization, <c>GetOrCreateAsync</c> hit/miss behavior,
/// removal, and resilient fail-open behavior when the underlying cache throws.
/// </summary>
public sealed class RedisCacheServiceTests
{
    private sealed record SamplePayload(Guid Id, string Name);

    private sealed class InMemoryDistributedCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _store = [];
        public bool ThrowOnAccess { get; set; }

        public byte[]? Get(string key) => ThrowOnAccess ? throw new InvalidOperationException("Redis down") : _store.GetValueOrDefault(key);
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) { if (ThrowOnAccess) throw new InvalidOperationException("Redis down"); _store.Remove(key); }
        public Task RemoveAsync(string key, CancellationToken token = default) { Remove(key); return Task.CompletedTask; }
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) { if (ThrowOnAccess) throw new InvalidOperationException("Redis down"); _store[key] = value; }
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) { Set(key, value, options); return Task.CompletedTask; }
    }

    [Fact]
    public async Task GetOrCreateAsync_caches_value_and_remove_evicts_it()
    {
        var backing = new InMemoryDistributedCache();
        var cache = new RedisCacheService(backing, NullLogger<RedisCacheService>.Instance);
        var key = "platform:roles:list";
        var factoryCalls = 0;

        var first = await cache.GetOrCreateAsync(key, _ =>
        {
            factoryCalls++;
            return Task.FromResult<SamplePayload?>(new SamplePayload(Guid.NewGuid(), "SuperAdmin"));
        });

        var second = await cache.GetOrCreateAsync(key, _ =>
        {
            factoryCalls++;
            return Task.FromResult<SamplePayload?>(new SamplePayload(Guid.NewGuid(), "ShouldNotRun"));
        });

        Assert.NotNull(first);
        Assert.Equal(first, second);
        Assert.Equal(1, factoryCalls);

        await cache.RemoveAsync(key);
        Assert.Null(await cache.GetAsync<SamplePayload>(key));
    }

    [Fact]
    public async Task Cache_fails_open_without_throwing_when_redis_is_unavailable()
    {
        var backing = new InMemoryDistributedCache { ThrowOnAccess = true };
        var cache = new RedisCacheService(backing, NullLogger<RedisCacheService>.Instance);

        var result = await cache.GetOrCreateAsync(
            "tenant:123:permissions",
            _ => Task.FromResult<SamplePayload?>(new SamplePayload(Guid.NewGuid(), "FallbackFromDb")));

        Assert.NotNull(result);
        Assert.Equal("FallbackFromDb", result!.Name);
    }
}
