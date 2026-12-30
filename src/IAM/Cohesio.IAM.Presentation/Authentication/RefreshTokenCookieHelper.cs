using System;
using Cohesio.IAM.Application.Authentication;
using Microsoft.AspNetCore.Http;

namespace Cohesio.IAM.Presentation.Authentication;

/// <summary>
/// Manages XSS-safe <c>HttpOnly; SameSite=Strict</c> refresh-token cookie transport for browser clients
/// (activated when the client sends <c>X-Auth-Transport: cookie</c>), while preserving JSON token delivery
/// for native mobile, Scalar, and server-to-server clients.
/// </summary>
public static class RefreshTokenCookieHelper
{
    /// <summary>Request header requesting cookie-based refresh-token delivery (<c>cookie</c>).</summary>
    public const string TransportHeader = "X-Auth-Transport";

    /// <summary>Returns true when the caller explicitly requested cookie transport for refresh tokens.</summary>
    public static bool IsCookieTransportRequested(HttpContext httpContext) =>
        httpContext.Request.Headers.TryGetValue(TransportHeader, out var value) &&
        string.Equals(value.ToString().Trim(), "cookie", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Writes the refresh token into an <c>HttpOnly; SameSite=Strict</c> cookie scoped strictly to <paramref name="refreshPath"/>
    /// and redacts the raw refresh token from the JSON response body.
    /// </summary>
    public static AuthSignInOutcomeDto ApplyIfCookieRequested(
        HttpContext httpContext,
        AuthSignInOutcomeDto outcome,
        string cookieName,
        string refreshPath)
    {
        if (outcome.Tokens is null || !IsCookieTransportRequested(httpContext))
            return outcome;

        WriteRefreshCookie(httpContext, cookieName, refreshPath, outcome.Tokens.RefreshToken, outcome.Tokens.RefreshTokenExpiresAtUtc);
        return outcome with
        {
            Tokens = outcome.Tokens with { RefreshToken = string.Empty }
        };
    }

    /// <summary>
    /// Writes a rotated refresh token into the cookie when cookie transport is active and omits it from JSON.
    /// </summary>
    public static AuthTokenPairDto ApplyIfCookieRequested(
        HttpContext httpContext,
        AuthTokenPairDto tokens,
        string cookieName,
        string refreshPath)
    {
        if (!IsCookieTransportRequested(httpContext) && !httpContext.Request.Cookies.ContainsKey(cookieName))
            return tokens;

        WriteRefreshCookie(httpContext, cookieName, refreshPath, tokens.RefreshToken, tokens.RefreshTokenExpiresAtUtc);
        return tokens with { RefreshToken = string.Empty };
    }

    /// <summary>Resolves the refresh token from the request body first, falling back to the HttpOnly cookie.</summary>
    public static string ResolveRefreshToken(HttpContext httpContext, string? bodyRefreshToken, string cookieName)
    {
        if (!string.IsNullOrWhiteSpace(bodyRefreshToken))
            return bodyRefreshToken;

        return httpContext.Request.Cookies.TryGetValue(cookieName, out var cookieToken)
            ? cookieToken
            : string.Empty;
    }

    /// <summary>Expires and clears the refresh token cookie upon sign-out.</summary>
    public static void ClearRefreshCookie(HttpContext httpContext, string cookieName, string refreshPath)
    {
        httpContext.Response.Cookies.Delete(cookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = httpContext.Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = refreshPath,
            IsEssential = true
        });
    }

    private static void WriteRefreshCookie(
        HttpContext httpContext,
        string cookieName,
        string refreshPath,
        string rawRefreshToken,
        DateTimeOffset expiresAtUtc)
    {
        httpContext.Response.Cookies.Append(cookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = httpContext.Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = refreshPath,
            Expires = expiresAtUtc,
            IsEssential = true
        });
    }
}
