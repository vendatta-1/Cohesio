using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Distributed short-TTL access-token revocation store (backed by Redis) enabling instant invalidation
/// of unexpired JWT access tokens upon sign-out, session revocation, password change/reset,
/// refresh replay detection, or administrative suspension/deactivation.
/// </summary>
public interface ITokenRevocationStore
{
    /// <summary>
    /// Marks a specific authentication session (<c>sid</c> claim) as revoked for the remainder of the access token TTL.
    /// </summary>
    Task RevokeSessionAsync(
        IdentityContext identityContext,
        Guid sessionId,
        TimeSpan accessTokenTtl,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a UTC revocation cutoff for all access tokens belonging to <paramref name="actorId"/>
    /// issued on or before <paramref name="revokedBeforeUtc"/>.
    /// </summary>
    Task RevokeAllForActorAsync(
        IdentityContext identityContext,
        Guid actorId,
        DateTimeOffset revokedBeforeUtc,
        TimeSpan accessTokenTtl,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns <c>true</c> if either <paramref name="sessionId"/> is explicitly revoked or
    /// <paramref name="issuedAtUtc"/> falls on or before the actor's revocation cutoff.
    /// </summary>
    Task<bool> IsTokenRevokedAsync(
        IdentityContext identityContext,
        Guid sessionId,
        Guid actorId,
        DateTimeOffset issuedAtUtc,
        CancellationToken cancellationToken = default);
}
