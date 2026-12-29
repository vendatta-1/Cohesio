using System;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Safe, credential-free metadata projection of an active or historical authentication session.
/// </summary>
/// <param name="SessionId">Unique identifier of the authentication session.</param>
/// <param name="IssuedAtUtc">UTC timestamp when the session was created.</param>
/// <param name="ExpiresAtUtc">UTC timestamp when the session expires.</param>
/// <param name="RevokedAtUtc">UTC timestamp when the session was revoked, or <c>null</c> if not revoked.</param>
/// <param name="IsActive">Indicates whether the session is currently unrevoked and unexpired.</param>
/// <param name="UserAgent">Optional client User-Agent captured when the session was issued.</param>
/// <param name="IpAddress">Optional client IP address captured when the session was issued.</param>
/// <param name="Assurance">Authentication assurance level achieved for this session.</param>
public sealed record AuthSessionDto(
    Guid SessionId,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc,
    bool IsActive,
    string? UserAgent,
    string? IpAddress,
    AuthAssuranceLevel Assurance);
