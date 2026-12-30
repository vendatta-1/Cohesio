using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// No-op fallback <see cref="ITokenRevocationStore"/> used only when no distributed cache is registered
/// (such as isolated unit tests). Production hosts always register <see cref="RedisTokenRevocationStore"/>.
/// </summary>
public sealed class NullTokenRevocationStore : ITokenRevocationStore
{
    /// <inheritdoc />
    public Task RevokeSessionAsync(IdentityContext identityContext, Guid sessionId, TimeSpan accessTokenTtl, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <inheritdoc />
    public Task RevokeAllForActorAsync(IdentityContext identityContext, Guid actorId, DateTimeOffset revokedBeforeUtc, TimeSpan accessTokenTtl, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <inheritdoc />
    public Task<bool> IsTokenRevokedAsync(IdentityContext identityContext, Guid sessionId, Guid actorId, DateTimeOffset issuedAtUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
