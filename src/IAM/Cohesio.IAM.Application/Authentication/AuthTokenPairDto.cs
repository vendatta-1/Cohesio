using System;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Represents a short-lived signed JWT access token paired with an opaque, server-tracked, rotatable refresh token.
/// </summary>
/// <param name="AccessToken">The signed JWT access token carrying minimal Cohesio actor and identity-context claims.</param>
/// <param name="AccessTokenExpiresAtUtc">UTC timestamp when the access token expires.</param>
/// <param name="RefreshToken">The single-use opaque refresh token returned once to the client; only its SHA-256 hash is stored server-side.</param>
/// <param name="RefreshTokenExpiresAtUtc">UTC timestamp when the refresh session expires.</param>
/// <param name="SessionId">Server-assigned identifier of the persisted authentication session.</param>
/// <param name="TokenType">HTTP authentication scheme prefix for the access token (always <c>Bearer</c>).</param>
public sealed record AuthTokenPairDto(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    Guid SessionId,
    string TokenType = "Bearer");
