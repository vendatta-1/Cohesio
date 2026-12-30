using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Server-side cryptographic verifier for third-party authentication assertions:
/// validates Google OIDC ID tokens against Google's official JWKS keys and exchanges GitHub OAuth 2.0
/// authorization codes (with PKCE and server-side CSRF state) directly with GitHub's APIs.
/// </summary>
public interface IExternalIdentityVerifier
{
    /// <summary>
    /// Issues and persists a short-lived, single-use CSRF <c>state</c> token bound to the originating
    /// identity context, provider, and optional context identifier.
    /// </summary>
    Task<OAuthStateDto> CreateOAuthStateAsync(
        IdentityContext identityContext,
        ExternalAuthProvider provider,
        Guid? contextId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates and atomically consumes a previously issued CSRF <c>state</c> token.
    /// </summary>
    Task<bool> ValidateAndConsumeOAuthStateAsync(
        string state,
        IdentityContext expectedContext,
        ExternalAuthProvider expectedProvider,
        Guid? expectedContextId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cryptographically validates a Google OIDC ID token against Google's JWKS, issuer, audience,
    /// expiration, and <c>RS256</c> algorithm pinning, returning verified provider claims.
    /// </summary>
    Task<Result<ExternalIdentityClaimsDto>> VerifyGoogleIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exchanges a GitHub OAuth 2.0 authorization code (and optional PKCE <paramref name="codeVerifier"/>)
    /// server-side with GitHub, validates <paramref name="redirectUri"/> against the configured allow-list,
    /// fetches the immutable GitHub user ID and verified email, and returns verified provider claims.
    /// </summary>
    Task<Result<ExternalIdentityClaimsDto>> ExchangeGitHubCodeAsync(
        string authorizationCode,
        string redirectUri,
        string? codeVerifier,
        CancellationToken cancellationToken = default);
}
