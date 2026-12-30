using System;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Server-issued, single-use CSRF state token returned prior to initiating an external OAuth 2.0 redirect.
/// </summary>
/// <param name="State">Opaque cryptographic state nonce stored server-side with a short TTL.</param>
/// <param name="ExpiresAtUtc">UTC timestamp when this state nonce expires.</param>
public sealed record OAuthStateDto(
    string State,
    DateTimeOffset ExpiresAtUtc);
