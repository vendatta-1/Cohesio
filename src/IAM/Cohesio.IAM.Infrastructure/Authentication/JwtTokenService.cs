using System;
using System.Collections.Generic;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.IAM.Application.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Default implementation of <see cref="IJwtTokenService"/> enforcing per-context signing keys,
/// issuers, audiences, clock-driven expiration via <see cref="IClock"/>, and minimal Cohesio actor claims.
/// </summary>
public sealed class JwtTokenService(
    IOptions<IamJwtOptions> options,
    IClock clock) : IJwtTokenService
{
    private const string AuthenticatorUriFormat = "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6";

    /// <inheritdoc />
    public (string Token, DateTimeOffset ExpiresAtUtc) IssueAccessToken(
        IdentityContext identityContext,
        ActorType actorType,
        Guid identityUserId,
        Guid actorId,
        Guid sessionId,
        AuthAssuranceLevel assurance,
        Guid? contextId = null)
    {
        var contextOptions = GetContextOptions(identityContext);
        ValidateSigningKey(contextOptions, identityContext);

        var nowUtc = clock.UtcNow;
        var expiresAtUtc = nowUtc.AddMinutes(contextOptions.AccessTokenLifetimeMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, identityUserId.ToString("D")),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
            new(JwtRegisteredClaimNames.Iat, nowUtc.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
            new("sid", sessionId.ToString("D")),
            new("amr", assurance == AuthAssuranceLevel.Aal2 ? "mfa" : "pwd"),
            new(ActorClaimTypes.ActorId, actorId.ToString("D")),
            new(ActorClaimTypes.ActorType, actorType.ToString()),
            new(ActorClaimTypes.IdentityContext, identityContext.ToString())
        };

        if (contextId.HasValue && contextId.Value != Guid.Empty)
            claims.Add(new Claim(ActorClaimTypes.ContextId, contextId.Value.ToString("D")));

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(contextOptions.SigningKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: contextOptions.Issuer,
            audience: contextOptions.Audience,
            claims: claims,
            notBefore: nowUtc.UtcDateTime,
            expires: expiresAtUtc.UtcDateTime,
            signingCredentials: credentials);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.WriteToken(tokenDescriptor);
        return (token, expiresAtUtc);
    }

    /// <inheritdoc />
    public string GenerateOpaqueToken(int byteLength = 48)
    {
        if (byteLength < 32)
            throw new ArgumentOutOfRangeException(nameof(byteLength), "Opaque security tokens must use at least 32 random bytes.");

        var bytes = RandomNumberGenerator.GetBytes(byteLength);
        return Base64UrlEncoder.Encode(bytes);
    }

    /// <inheritdoc />
    public string HashToken(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }

    /// <inheritdoc />
    public MfaEnrollmentDto FormatTotpEnrollment(
        IdentityContext identityContext,
        string email,
        string unformattedKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(unformattedKey);

        var contextOptions = GetContextOptions(identityContext);
        var formattedKey = FormatKey(unformattedKey);
        var uri = string.Format(
            CultureInfo.InvariantCulture,
            AuthenticatorUriFormat,
            UrlEncoder.Default.Encode(contextOptions.TotpIssuer),
            UrlEncoder.Default.Encode(email),
            unformattedKey);

        return new MfaEnrollmentDto(formattedKey, uri);
    }

    /// <inheritdoc />
    public IamContextJwtOptions GetContextOptions(IdentityContext identityContext) =>
        identityContext switch
        {
            IdentityContext.Platform => options.Value.Platform,
            IdentityContext.Tenant => options.Value.Tenant,
            IdentityContext.Academy => options.Value.Academy,
            _ => throw new ArgumentOutOfRangeException(nameof(identityContext), identityContext, "Unsupported identity context.")
        };

    /// <inheritdoc />
    public TokenValidationParameters BuildValidationParameters(IdentityContext identityContext)
    {
        var contextOptions = GetContextOptions(identityContext);
        ValidateSigningKey(contextOptions, identityContext);

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = contextOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = contextOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(contextOptions.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.Sub
        };
    }

    private static void ValidateSigningKey(IamContextJwtOptions contextOptions, IdentityContext context)
    {
        if (string.IsNullOrWhiteSpace(contextOptions.SigningKey) ||
            Encoding.UTF8.GetByteCount(contextOptions.SigningKey) < 32)
        {
            throw new InvalidOperationException(
                $"JWT signing key for {context} IAM must be configured and at least 32 UTF-8 bytes long.");
        }
    }

    private static string FormatKey(string unformattedKey)
    {
        var result = new StringBuilder();
        var currentPosition = 0;

        while (currentPosition + 4 < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
            currentPosition += 4;
        }

        if (currentPosition < unformattedKey.Length)
            result.Append(unformattedKey.AsSpan(currentPosition));

        return result.ToString().ToLowerInvariant();
    }
}
