using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Caching;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Redis-backed implementation of <see cref="ITokenRevocationStore"/> using <see cref="ICacheService"/>
/// with strict per-context key namespacing and automatic expiration matching access-token lifetimes.
/// </summary>
public sealed class RedisTokenRevocationStore(ICacheService cacheService) : ITokenRevocationStore
{
    private const string RevokedSessionMarker = "1";

    /// <inheritdoc />
    public Task RevokeSessionAsync(
        IdentityContext identityContext,
        Guid sessionId,
        TimeSpan accessTokenTtl,
        CancellationToken cancellationToken = default)
    {
        if (sessionId == Guid.Empty)
            return Task.CompletedTask;

        var key = BuildSessionKey(identityContext, sessionId);
        var options = new CacheEntryOptions(NormalizeTtl(accessTokenTtl));
        return cacheService.SetAsync(key, RevokedSessionMarker, options, cancellationToken);
    }

    /// <inheritdoc />
    public Task RevokeAllForActorAsync(
        IdentityContext identityContext,
        Guid actorId,
        DateTimeOffset revokedBeforeUtc,
        TimeSpan accessTokenTtl,
        CancellationToken cancellationToken = default)
    {
        if (actorId == Guid.Empty)
            return Task.CompletedTask;

        var key = BuildActorKey(identityContext, actorId);
        var options = new CacheEntryOptions(NormalizeTtl(accessTokenTtl));
        var payload = revokedBeforeUtc.ToUniversalTime().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        return cacheService.SetAsync(key, payload, options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsTokenRevokedAsync(
        IdentityContext identityContext,
        Guid sessionId,
        Guid actorId,
        DateTimeOffset issuedAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (sessionId != Guid.Empty)
        {
            var sessionMarker = await cacheService.GetAsync<string>(
                BuildSessionKey(identityContext, sessionId),
                cancellationToken);

            if (string.Equals(sessionMarker, RevokedSessionMarker, StringComparison.Ordinal))
                return true;
        }

        if (actorId != Guid.Empty)
        {
            var rawCutoff = await cacheService.GetAsync<string>(
                BuildActorKey(identityContext, actorId),
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(rawCutoff) &&
                long.TryParse(rawCutoff, NumberStyles.Integer, CultureInfo.InvariantCulture, out var revokedBeforeUnixSeconds) &&
                issuedAtUtc.ToUniversalTime().ToUnixTimeSeconds() <= revokedBeforeUnixSeconds)
            {
                return true;
            }
        }

        return false;
    }

    private static string BuildSessionKey(IdentityContext context, Guid sessionId) =>
        $"iam:revoked:session:{context.ToString().ToLowerInvariant()}:{sessionId:D}";

    private static string BuildActorKey(IdentityContext context, Guid actorId) =>
        $"iam:revoked:actor:{context.ToString().ToLowerInvariant()}:{actorId:D}";

    private static TimeSpan NormalizeTtl(TimeSpan ttl) =>
        ttl <= TimeSpan.Zero ? TimeSpan.FromMinutes(15) : ttl.Add(TimeSpan.FromMinutes(1));
}
