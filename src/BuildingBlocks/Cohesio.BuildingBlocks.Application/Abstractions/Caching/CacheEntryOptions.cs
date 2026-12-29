using System;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Caching;

/// <summary>
/// Configures expiration policies for entries stored through <see cref="ICacheService"/>.
/// </summary>
/// <param name="AbsoluteExpirationRelativeToNow">Maximum lifetime of the cached entry relative to creation time.</param>
/// <param name="SlidingExpiration">Optional inactivity window after which an unaccessed entry is evicted.</param>
public sealed record CacheEntryOptions(
    TimeSpan? AbsoluteExpirationRelativeToNow = null,
    TimeSpan? SlidingExpiration = null)
{
    /// <summary>Default short-lived cache policy (5 minutes absolute expiration).</summary>
    public static CacheEntryOptions Default { get; } = new(TimeSpan.FromMinutes(5));
}
