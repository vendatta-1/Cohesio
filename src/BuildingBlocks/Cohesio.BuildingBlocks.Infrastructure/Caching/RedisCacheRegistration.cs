 
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// Provides dependency-injection registration for the Redis distributed cache.
/// </summary>
public static class RedisCacheRegistration
{
    /// <summary>Registers a Redis-backed distributed cache.</summary>
    /// <param name="services">The service collection to add the cache to.</param>
    /// <param name="connectionString">The connection string used to connect to Redis.</param>
    /// <param name="instanceName">The prefix applied to keys stored by this cache.</param>
    /// <returns>The same service collection so additional registrations can be chained.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="connectionString"/> or <paramref name="instanceName"/> is empty or consists only of whitespace.</exception>
    public static IServiceCollection AddRedisCache(this IServiceCollection services,   
        string connectionString,
        string instanceName = "Cohesio:")
    {
        ArgumentNullException.ThrowIfNull(services); 
        
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connectionString;
            options.InstanceName = instanceName;
        });
        return services;
    }
}