using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;
using Microsoft.IdentityModel.Tokens;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Generates context-isolated signed JWT access tokens, cryptographically secure opaque refresh and challenge tokens,
/// SHA-256 token hashes, TOTP provisioning URIs, and JWT bearer <see cref="TokenValidationParameters"/>.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Creates a signed short-lived JWT access token carrying minimal Cohesio actor and identity-context claims.
    /// </summary>
    (string Token, DateTimeOffset ExpiresAtUtc) IssueAccessToken(
        IdentityContext identityContext,
        ActorType actorType,
        Guid identityUserId,
        Guid actorId,
        Guid sessionId,
        AuthAssuranceLevel assurance,
        Guid? contextId = null);

    /// <summary>
    /// Generates a cryptographically secure URL-safe opaque token suitable for refresh tokens or MFA challenges.
    /// </summary>
    string GenerateOpaqueToken(int byteLength = 48);

    /// <summary>
    /// Computes the uppercase hexadecimal SHA-256 hash of a raw token for safe database storage.
    /// </summary>
    string HashToken(string rawToken);

    /// <summary>
    /// Formats a Base32 authenticator secret into readable 4-character groups and builds a standard <c>otpauth://totp</c> URI.
    /// </summary>
    MfaEnrollmentDto FormatTotpEnrollment(
        IdentityContext identityContext,
        string email,
        string unformattedKey);

    /// <summary>
    /// Returns the <see cref="IamContextJwtOptions"/> configured for the specified <paramref name="identityContext"/>.
    /// </summary>
    IamContextJwtOptions GetContextOptions(IdentityContext identityContext);

    /// <summary>
    /// Builds strict <see cref="TokenValidationParameters"/> bound exclusively to <paramref name="identityContext"/>.
    /// </summary>
    TokenValidationParameters BuildValidationParameters(IdentityContext identityContext);
}
